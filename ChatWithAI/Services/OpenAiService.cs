using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ChatWithAI.Services
{
    public class OpenAiService : IAIService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly string _apiKey;
        private readonly ILogger<OpenAiService> _logger;

        public OpenAiService(IHttpClientFactory httpFactory, IConfiguration configuration, ILogger<OpenAiService> logger)
        {
            _httpFactory = httpFactory;
            _logger = logger;
            _apiKey = configuration["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
                      ?? throw new InvalidOperationException("OpenAI API key not configured. Set OpenAI:ApiKey in configuration or environment variable OPENAI_API_KEY.");
        }

        public async Task<string> GetResponseAsync(string userMessage, IEnumerable<(string role, string content)>? context = null, CancellationToken ct = default)
        {
            var client = _httpFactory.CreateClient();
            client.BaseAddress = new Uri("https://api.openai.com/");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            // Build a single prompt combining context and user input.
            var promptBuilder = new StringBuilder();
            if (context != null)
            {
                foreach (var (role, content) in context)
                {
                    promptBuilder.AppendLine($"[{role}] {content}");
                }
            }
            promptBuilder.AppendLine($"[user] {userMessage}");

            var requestBody = new
            {
                model = "gpt-4o-mini",
                input = promptBuilder.ToString()
            };

            var json = JsonSerializer.Serialize(requestBody);
            using var req = new HttpRequestMessage(HttpMethod.Post, "v1/responses")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

            using var resp = await client.SendAsync(req, ct);
            var respText = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                // Try to parse structured error details from OpenAI and include them in the exception message.
                string details = respText;
                try
                {
                    using var doc = JsonDocument.Parse(respText);
                    if (doc.RootElement.TryGetProperty("error", out var error))
                    {
                        var type = error.GetPropertyOrNull("type") ?? "";
                        var code = error.GetPropertyOrNull("code") ?? "";
                        var message = error.GetPropertyOrNull("message") ?? "";
                        details = $"type={type}; code={code}; message={message}";
                    }
                }
                catch
                {
                    // ignore parse errors - fall back to raw body
                }

                _logger.LogError("OpenAI API error {StatusCode}: {Body}", resp.StatusCode, respText);
                throw new HttpRequestException($"OpenAI request failed: {resp.StatusCode}. {details}");
            }

            try
            {
                using var doc = JsonDocument.Parse(respText);
                var extracted = ExtractTextFromResponse(doc.RootElement);
                return extracted ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse OpenAI response: {Body}", respText);
                throw;
            }
        }

        // Try to find a human-readable text in common response shapes.
        private static string? ExtractTextFromResponse(JsonElement root)
        {
            // common top-level keys to inspect
            var candidates = new[] { "output", "responses", "choices", "result", "data" };

            // search by key
            foreach (var key in candidates)
            {
                if (root.TryGetProperty(key, out var node))
                {
                    var found = FindText(node);
                    if (!string.IsNullOrEmpty(found)) return found;
                }
            }

            // fallback: search whole document
            return FindText(root);
        }

        private static string? FindText(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.String:
                    return element.GetString();

                case JsonValueKind.Object:
                    if (element.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        return t.GetString();

                    if (element.TryGetProperty("content", out var content))
                    {
                        var fromContent = FindText(content);
                        if (!string.IsNullOrEmpty(fromContent)) return fromContent;
                    }

                    // Chat-like shapes
                    if (element.TryGetProperty("message", out var message))
                    {
                        var fromMessage = FindText(message);
                        if (!string.IsNullOrEmpty(fromMessage)) return fromMessage;
                    }

                    if (element.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in choices.EnumerateArray())
                        {
                            var fromChoice = FindText(item);
                            if (!string.IsNullOrEmpty(fromChoice)) return fromChoice;
                        }
                    }

                    // inspect all properties
                    foreach (var prop in element.EnumerateObject())
                    {
                        var r = FindText(prop.Value);
                        if (!string.IsNullOrEmpty(r)) return r;
                    }
                    break;

                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        var r = FindText(item);
                        if (!string.IsNullOrEmpty(r)) return r;
                    }
                    break;
            }

            return null;
        }
    }

    static class JsonExtensions
    {
        public static string? GetPropertyOrNull(this JsonElement el, string name)
        {
            if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String)
                return p.GetString();
            return null;
        }
    }
}