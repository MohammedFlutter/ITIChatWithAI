using Microsoft.Extensions.Logging;

namespace ChatWithAI.Services
{
    // Tries OpenAiService; on quota/rate errors falls back to SimpleEchoAiService.
    public class FallbackAiService : IAIService
    {
        private readonly OpenAiService _openAi;
        private readonly SimpleEchoAiService _fallback;
        private readonly ILogger<FallbackAiService> _logger;

        public FallbackAiService(OpenAiService openAi, SimpleEchoAiService fallback, ILogger<FallbackAiService> logger)
        {
            _openAi = openAi;
            _fallback = fallback;
            _logger = logger;
        }

        public async Task<string> GetResponseAsync(string userMessage, IEnumerable<(string role, string content)>? context = null, CancellationToken ct = default)
        {
            try
            {
                return await _openAi.GetResponseAsync(userMessage, context, ct);
            }
            catch (HttpRequestException hx)
            {
                // Detect common OpenAI quota/rate error hints
                var msg = hx.Message ?? string.Empty;
                _logger.LogWarning(hx, "OpenAI request failed; falling back to local service. Message: {Message}", msg);

                // For quota/rate problems return a helpful assistant message via fallback
                if (msg.Contains("insufficient_quota", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("TooManyRequests", StringComparison.OrdinalIgnoreCase) ||
                    msg.Contains("429"))
                {
                    var fallbackReply = await _fallback.GetResponseAsync(userMessage, context, ct);
                    return $"(Fallback due to OpenAI quota/rate) {fallbackReply}";
                }

                // For other HTTP errors, still fallback but include reason
                var genericFallback = await _fallback.GetResponseAsync(userMessage, context, ct);
                return $"(Fallback due to OpenAI error: {hx.Message}) {genericFallback}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error calling OpenAiService; falling back.");
                var fallbackReply = await _fallback.GetResponseAsync(userMessage, context, ct);
                return $"(Fallback due to internal error) {fallbackReply}";
            }
        }
    }
}