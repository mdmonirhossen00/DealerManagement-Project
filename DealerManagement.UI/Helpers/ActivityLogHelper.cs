using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace DealerManagement.UI.Helpers
{
    public static class ActivityLogHelper
    {
        public static (int UserId, string UserName, string? IpAddress) GetUserContext(HttpContext? httpContext)
        {
            if (httpContext == null)
                return (0, "System", null);

            var user = httpContext.User;
            int userId = 0;
            var idClaim = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(idClaim))
            {
                int.TryParse(idClaim, out userId);
            }

            string userName = user?.Identity?.Name ?? "System";
            string? ip = httpContext.Connection.RemoteIpAddress?.ToString();
            httpContext.Items["ActivityLogged"] = true;

            return (userId, userName, ip);
        }
    }
}
