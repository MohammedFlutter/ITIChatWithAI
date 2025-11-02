using ChatWithAI.Data;
using ChatWithAI.Models;
using ChatWithAI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatWithAI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IAIService _ai;
        private readonly ILogger<ChatController> _logger;

        public ChatController(ApplicationDbContext db, IAIService ai, ILogger<ChatController> logger)
        {
            _db = db;
            _ai = ai;
            _logger = logger;
        }

        [HttpGet("sessions")]
        public async Task<IActionResult> GetSessions()
        {
            var sessions = await _db.ChatSessions
                .OrderByDescending(s => s.CreatedAt)
                .Select(s => new
                {
                    s.Id,
                    s.Title,
                    s.CreatedAt,
                    LastMessage = s.Messages.OrderByDescending(m => m.Timestamp).Select(m => m.Content).FirstOrDefault()
                })
                .ToListAsync();

            return Ok(sessions);
        }

        [HttpPost("session")]
        public async Task<IActionResult> CreateSession([FromBody] CreateSessionRequest req)
        {
            var session = new ChatSession { Title = string.IsNullOrWhiteSpace(req?.Title) ? "New Chat" : req.Title.Trim() };
            _db.ChatSessions.Add(session);
            await _db.SaveChangesAsync();
            return Ok(new { session.Id, session.Title });
        }

        [HttpGet("messages/{sessionId:guid}")]
        public async Task<IActionResult> GetMessages(Guid sessionId)
        {
            var messages = await _db.ChatMessages
                .Where(m => m.SessionId == sessionId)
                .OrderBy(m => m.Timestamp)
                .Select(m => new { m.Id, m.Role, m.Content, m.Timestamp })
                .ToListAsync();

            return Ok(messages);
        }

        [HttpPost("message")]
        public async Task<IActionResult> PostMessage([FromBody] PostMessageRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Content))
                return BadRequest("content required");

            // ensure session exists
            var session = await _db.ChatSessions.Include(s => s.Messages).FirstOrDefaultAsync(s => s.Id == req.SessionId);
            if (session == null)
                return NotFound("session not found");

            // store user message
            var userMsg = new ChatMessage
            {
                SessionId = session.Id,
                Role = "user",
                Content = req.Content,
                Timestamp = DateTime.UtcNow
            };
            _db.ChatMessages.Add(userMsg);
            await _db.SaveChangesAsync();

            // build simple context if needed
            var context = session.Messages.OrderBy(m => m.Timestamp).Select(m => (m.Role, m.Content)).ToList();

            string aiReply;
            try
            {
                aiReply = await _ai.GetResponseAsync(req.Content, context);
            }
            catch (Exception ex)
            {
                // Log the error and create an assistant message explaining the failure instead of letting the error bubble unhandled.
                _logger.LogError(ex, "AI call failed for session {SessionId}", session.Id);

                var shortMsg = ex.Message.Length > 400 ? ex.Message.Substring(0, 400) + "…" : ex.Message;
                aiReply = $"AI service error: {shortMsg}. Please check OpenAI billing/quota or contact your administrator.";

                // store assistant error message so the UI shows a response
                var assistantErrorMsg = new ChatMessage
                {
                    SessionId = session.Id,
                    Role = "assistant",
                    Content = aiReply,
                    Timestamp = DateTime.UtcNow
                };
                _db.ChatMessages.Add(assistantErrorMsg);
                await _db.SaveChangesAsync();

                // return structured info to caller (UI can use assistant content)
                return Ok(new
                {
                    user = new { userMsg.Id, userMsg.Role, userMsg.Content, userMsg.Timestamp },
                    assistant = new { assistantErrorMsg.Id, assistantErrorMsg.Role, assistantErrorMsg.Content, assistantErrorMsg.Timestamp },
                    error = true
                });
            }

            var assistantMsg = new ChatMessage
            {
                SessionId = session.Id,
                Role = "assistant",
                Content = aiReply,
                Timestamp = DateTime.UtcNow
            };
            _db.ChatMessages.Add(assistantMsg);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                user = new { userMsg.Id, userMsg.Role, userMsg.Content, userMsg.Timestamp },
                assistant = new { assistantMsg.Id, assistantMsg.Role, assistantMsg.Content, assistantMsg.Timestamp }
            });
        }

        public record CreateSessionRequest(string? Title);
        public record PostMessageRequest(Guid SessionId, string Content);
    }
}
