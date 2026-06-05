using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Message (List of conversations)
        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);
            var conversations = await _context.Conversations
                .Include(c => c.Initiator)
                .Include(c => c.Receiver)
                .Include(c => c.Messages) // <-- هذا هو السطر الذي يصلح الخطأ
                .Where(c => c.InitiatorId == currentUserId || c.ReceiverId == currentUserId)
                .OrderByDescending(c => c.Messages.Any() ? c.Messages.Max(m => m.Timestamp) : DateTime.MinValue)
                .ToListAsync();

            return View(conversations);
        }

        // GET: Message/Chat/5 (Conversation ID)
        public async Task<IActionResult> Chat(int id)
        {
            var currentUserId = _userManager.GetUserId(User);
            var conversation = await _context.Conversations
                .Include(c => c.Initiator)
                .Include(c => c.Receiver)
                .Include(c => c.Messages.OrderBy(m => m.Timestamp))
                    .ThenInclude(m => m.Sender)
                .FirstOrDefaultAsync(c => c.Id == id && (c.InitiatorId == currentUserId || c.ReceiverId == currentUserId));

            if (conversation == null)
            {
                return NotFound();
            }

            return View(conversation);
        }

        // POST: Message/SendMessage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage(int conversationId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["ErrorMessage"] = "لا يمكن إرسال رسالة فارغة.";
                return RedirectToAction("Chat", new { id = conversationId });
            }

            var currentUserId = _userManager.GetUserId(User);
            var conversation = await _context.Conversations.FindAsync(conversationId);

            if (conversation == null || (conversation.InitiatorId != currentUserId && conversation.ReceiverId != currentUserId))
            {
                return Forbid();
            }

            var message = new Message
            {
                ConversationId = conversationId,
                SenderId = currentUserId,
                Content = content,
                Timestamp = DateTime.UtcNow,
                IsRead = false
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            return RedirectToAction("Chat", new { id = conversationId });
        }

        // POST: Message/StartConversation
        [HttpPost]
        [Authorize(Roles = "Importer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartConversation(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            var importerId = _userManager.GetUserId(User);
            var exporterId = product.ExporterId;

            if (importerId == exporterId)
            {
                TempData["ErrorMessage"] = "لا يمكنك بدء محادثة مع نفسك.";
                return RedirectToAction("Details", "Marketplace", new { id = productId });
            }

            string conversationSubject = $"بخصوص المنتج: {product.Name}";

            var existingConversation = await _context.Conversations
                .FirstOrDefaultAsync(c =>
                    ((c.InitiatorId == importerId && c.ReceiverId == exporterId) || (c.InitiatorId == exporterId && c.ReceiverId == importerId))
                    && c.Subject == conversationSubject);

            if (existingConversation != null)
            {
                return RedirectToAction("Chat", new { id = existingConversation.Id });
            }

            var newConversation = new Conversation
            {
                InitiatorId = importerId,
                ReceiverId = exporterId,
                Subject = conversationSubject
            };

            _context.Conversations.Add(newConversation);
            await _context.SaveChangesAsync();

            return RedirectToAction("Chat", new { id = newConversation.Id });
        }
    }
}
