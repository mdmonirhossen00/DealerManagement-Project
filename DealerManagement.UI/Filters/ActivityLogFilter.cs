using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using DealerManagement.Service.Interfaces;

namespace DealerManagement.UI.Filters
{
    public class ActivityLogFilter : IAsyncActionFilter
    {
        private static readonly HashSet<string> ExcludedControllers = new(StringComparer.OrdinalIgnoreCase)
        {
            "Login", "UserMonitoring", "Common"
        };

        private readonly IUserMonitoringService _monitoringService;

        public ActivityLogFilter(IUserMonitoringService monitoringService)
        {
            _monitoringService = monitoringService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executedContext = await next();

            if (executedContext.Exception != null && !executedContext.ExceptionHandled)
                return;

            var httpContext = context.HttpContext;
            if (!string.Equals(httpContext.Request.Method, "POST", StringComparison.OrdinalIgnoreCase))
                return;

            if (httpContext.Items.ContainsKey("ActivityLogged"))
                return;

            var user = httpContext.User;
            if (user?.Identity == null || !user.Identity.IsAuthenticated)
                return;

            if (context.ActionDescriptor is not ControllerActionDescriptor descriptor)
                return;

            string controller = descriptor.ControllerName;
            string action = descriptor.ActionName;

            if (ExcludedControllers.Contains(controller))
                return;

            // Skip grid/read endpoints
            if (action.StartsWith("Get", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Grid", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Dropdown", StringComparison.OrdinalIgnoreCase))
                return;

            // Determine ActionType (Insert, Update, Delete)
            string? actionType = DetermineActionType(action, context.ActionArguments);
            if (actionType == null)
                return;

            // Only log if result succeeded (for JsonResult with ResultModel or { success = true })
            if (!IsSuccessfulResult(executedContext.Result))
                return;

            int userId = 0;
            var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(idClaim))
                int.TryParse(idClaim, out userId);

            string userName = user.Identity.Name ?? "System";
            string? ip = httpContext.Connection.RemoteIpAddress?.ToString();

            string? recordId = ExtractRecordId(context.ActionArguments);
            object? newValues = actionType == "Delete" ? null : context.ActionArguments.Values.FirstOrDefault(v => v != null);
            string description = $"{actionType} operation on {controller} ({action})";

            await _monitoringService.LogActivityAsync(
                userId, userName, actionType, controller, recordId, description, null, newValues, ip);
        }

        private static string? DetermineActionType(string action, IDictionary<string, object?> args)
        {
            if (action.Contains("Delete", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Remove", StringComparison.OrdinalIgnoreCase))
                return "Delete";

            if (action.Contains("Update", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Edit", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Toggle", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Assign", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Save", StringComparison.OrdinalIgnoreCase))
            {
                var model = args.Values.FirstOrDefault(v => v != null);
                var opProp = model?.GetType().GetProperty("Operation")?.GetValue(model)?.ToString();
                if (string.Equals(opProp, "add", StringComparison.OrdinalIgnoreCase))
                    return "Insert";
                if (string.Equals(opProp, "update", StringComparison.OrdinalIgnoreCase))
                    return "Update";

                return action.Equals("CreateEdit", StringComparison.OrdinalIgnoreCase) ? "Insert" : "Update";
            }

            if (action.Contains("Create", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Insert", StringComparison.OrdinalIgnoreCase) ||
                action.Contains("Add", StringComparison.OrdinalIgnoreCase))
                return "Insert";

            return null;
        }

        private static string? ExtractRecordId(IDictionary<string, object?> args)
        {
            if (args.TryGetValue("id", out var idVal) && idVal != null)
                return idVal.ToString();

            var model = args.Values.FirstOrDefault(v => v != null);
            if (model == null) return null;

            var idProp = model.GetType().GetProperties()
                .FirstOrDefault(p => p.Name.EndsWith("ID", StringComparison.OrdinalIgnoreCase) ||
                                     p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase));
            return idProp?.GetValue(model)?.ToString();
        }

        private static bool IsSuccessfulResult(IActionResult? result)
        {
            if (result is JsonResult jsonResult && jsonResult.Value != null)
            {
                var type = jsonResult.Value.GetType();
                var successProp = type.GetProperty("Success") ?? type.GetProperty("success");
                if (successProp != null && successProp.PropertyType == typeof(bool))
                {
                    return (bool)(successProp.GetValue(jsonResult.Value) ?? false);
                }
            }
            return result is RedirectToActionResult || result is RedirectResult || result is OkResult || result is OkObjectResult;
        }
    }
}
