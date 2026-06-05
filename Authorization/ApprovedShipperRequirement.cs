// File: Authorization/ApprovedShipperRequirement.cs
using Microsoft.AspNetCore.Authorization;

namespace TradeVerse.Authorization
{
    public class ApprovedShipperRequirement : IAuthorizationRequirement
    {
        // هذا الكلاس لا يحتاج إلى أي خصائص، هو مجرد علامة للسياسة
    }
}
