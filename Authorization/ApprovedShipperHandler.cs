// File: Authorization/ApprovedShipperHandler.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Authorization
{
    public class ApprovedShipperHandler : AuthorizationHandler<ApprovedShipperRequirement>
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ApprovedShipperHandler(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ApprovedShipperRequirement requirement)
        {
            // أولاً، تحقق من أن المستخدم لديه دور "Shipper"
            if (!context.User.HasClaim(c => c.Type == "UserType" && c.Value == "Shipper"))
            {
                return Task.CompletedTask; // لم ينجح، لا تفعل شيئاً
            }

            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Task.CompletedTask; // لم ينجح
            }

            // ثانياً، تحقق من قاعدة البيانات إذا كان الشاحن موافق عليه
            var isApproved = _context.ShippingCompanies.Any(s => s.UserId == userId && s.IsApproved);

            if (isApproved)
            {
                context.Succeed(requirement); // نجح التحقق
            }

            return Task.CompletedTask;
        }
    }
}
