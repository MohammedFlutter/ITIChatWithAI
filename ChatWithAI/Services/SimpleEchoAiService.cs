

namespace ChatWithAI.Services
{
    // Simple placeholder AI service: echo + prefix. Replace with real provider integration.
    public class SimpleEchoAiService : IAIService
    {
        public Task<string> GetResponseAsync(string userMessage, IEnumerable<(string role, string content)>? context = null, CancellationToken ct = default)
        {
            var reply = $"AI: I received -> {userMessage}";
            return Task.FromResult(reply);
        }
    }
}
