
namespace ChatWithAI.Services
{
    public interface IAIService
    {
        // Given the user message and optionally conversation context, return assistant response.
        Task<string> GetResponseAsync(string userMessage, IEnumerable<(string role, string content)>? context = null, CancellationToken ct = default);
    }
}
