//////using ChatWithAI.Models;
////using ChatWithAI.Services;
////using OpenAI;
////using OpenAI.Chat;
////using System.Collections.Generic;
////using System.Linq;
////using System.Threading;
////using System.Threading.Tasks;

////public class OpenAIGptService : IAIService
////{
////    private readonly OpenAIClient _client;

////    public OpenAIGptService(string apiKey)
////    {
////        _client = new OpenAIClient(apiKey);
////    }

////    public async Task<string> GetResponseAsync(
////        string userMessage,
////        IEnumerable<(string role, string content)>? context = null,
////        CancellationToken ct = default)
////    {
////        // Prepare the messages for GPT
////        var messages = new List<ChatMessage>();

////        if (context != null)
////        {
////            messages.AddRange(context.Select(c => new ChatMessage(c.role, c.content)));
////        }

////        // Add user message
////        messages.Add(new ChatMessage("user", userMessage));

////        // Call GPT-4o-mini
////        var response = await _client.Chat.GetChatCompletionsAsync(
////            model: "gpt-4o-mini",
////            messages: messages,
////            cancellationToken: ct
////        );

////        return response.Choices.First().Message.Content.Trim();
////    }
////}

//using ChatWithAI.Services;
//using OpenAI;
//using OpenAI.Chat;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;

//public class OpenAIGptService : IAIService
//{
//    private readonly OpenAIClient _client;

//    public OpenAIGptService(string apiKey)
//    {
//        _client = new OpenAIClient(apiKey);
//    }

//    public async Task<string> GetResponseAsync(
//        string userMessage,
//        IEnumerable<(string role, string content)>? context = null,
//        CancellationToken ct = default)
//    {
//        var messages = new List<ChatMessage>();

//        // Add conversation context if provided
//        if (context != null)
//        {
//            foreach (var (role, content) in context)
//            {
//                messages.Add(role switch
//                {
//                    "system" => ChatMessage.CreateSystemMessage(content),
//                    "assistant" => ChatMessage.CreateAssistantMessage(content),
//                    "user" => ChatMessage.CreateUserMessage(content),
//                    _ => ChatMessage.CreateUserMessage(content)
//                });
//            }
//        }

//        // Add the new user message
//        messages.Add(ChatMessage.CreateUserMessage(userMessage));

//        // Call GPT-4o-mini
//        var response = await _client .get  .GetChatCompletionsAsync(
//            model: "gpt-4o-mini",
//            messages: messages,
//            cancellationToken: ct
//        );

//        return response.Choices.First().Message.Content.Trim();
//    }
//}
//using ChatWithAI.Services;
//using OpenAI;
//using OpenAI.Chat;
//using System.Collections.Generic;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;

//public class OpenAIGptService : IAIService
//{
//    private readonly ChatClient _chatClient;

//    public OpenAIGptService(string apiKey)
//    {
//        var client = new OpenAIClient(apiKey);
//        _chatClient = client.GetChatClient("gpt-4o-mini");
//    }

//    public async Task<string> GetResponseAsync(
//        string userMessage,
//        IEnumerable<(string role, string content)>? context = null,
//        CancellationToken ct = default)
//    {
//        var messages = new List<ChatMessage>();

//        // Add context messages
//        if (context != null)
//        {
//            foreach (var (role, content) in context)
//            {
//                messages.Add(role switch
//                {
//                    "system" => ChatMessage.CreateSystemMessage(content),
//                    "assistant" => ChatMessage.CreateAssistantMessage(content),
//                    _ => ChatMessage.CreateUserMessage(content)
//                });
//            }
//        }

//        // Add the user message
//        messages.Add(ChatMessage.CreateUserMessage(userMessage));

//        // Request a completion
//        var response = await _chatClient.GetCompletionAsync(messages, cancellationToken: ct);

//        return response.Content.FirstOrDefault()?.Text?.Trim() ?? string.Empty;
//    }
//}
using ChatWithAI.Services;
using OpenAI.Chat;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public class OpenAIGptService : IAIService
{
    private readonly ChatClient _chatClient;

    public OpenAIGptService(string apiKey, string model = "gpt-4o-mini")
    {
        _chatClient = new ChatClient(model: model, apiKey: apiKey);
    }

    public async Task<string> GetResponseAsync(
        string userMessage,
        IEnumerable<(string role, string content)>? context = null,
        CancellationToken ct = default)
    {
        var messages = new List<ChatMessage>();

        if (context != null)
        {
            foreach (var (role, content) in context)
            {
                messages.Add(role switch
                {
                    "system" => new SystemChatMessage(content),
                    "assistant" => new AssistantChatMessage(content),
                    "user" => new UserChatMessage(content),
                    _ => new UserChatMessage(content)
                });
            }
        }

        messages.Add(new UserChatMessage(userMessage));

        // Use CompleteChatAsync on ChatClient
        ChatCompletion completion = await _chatClient.CompleteChatAsync(messages, cancellationToken: ct);
        var text = completion.Content[0].Text.Trim();
        return text;
    }
}
