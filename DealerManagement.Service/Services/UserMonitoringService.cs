using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Model.ViewModels;
using DealerManagement.Repository.Interfaces;
using DealerManagement.Service.Interfaces;

namespace DealerManagement.Service.Services
{
    public class UserMonitoringService : IUserMonitoringService
    {
        private readonly IUserMonitoringRepository _repo;
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = false,
            PropertyNamingPolicy = null
        };

        public UserMonitoringService(IUserMonitoringRepository repo)
        {
            _repo = repo;
        }

        public async Task EnsureTablesExistAsync()
        {
            await _repo.EnsureTablesExistAsync();
        }

        public async Task RecordLoginAsync(int userId, string userName, Guid sessionToken, string? ipAddress, string? userAgent)
        {
            try
            {
                var (browser, device) = ParseUserAgent(userAgent);
                var entry = new UserLoginHistory
                {
                    UserID = userId,
                    UserName = userName,
                    SessionToken = sessionToken,
                    IpAddress = ipAddress,
                    Browser = browser,
                    Device = device,
                    UserAgent = userAgent?.Length > 500 ? userAgent[..500] : userAgent
                };
                await _repo.RecordLoginAsync(entry);
            }
            catch
            {
                // Non-blocking: monitoring must never prevent login
            }
        }

        public async Task RecordLogoutAsync(Guid sessionToken, string logoutReason = "Logout")
        {
            try
            {
                await _repo.RecordLogoutAsync(sessionToken, logoutReason);
            }
            catch
            {
                // Non-blocking
            }
        }

        public async Task UpdateHeartbeatAsync(Guid sessionToken)
        {
            try
            {
                await _repo.UpdateHeartbeatAsync(sessionToken);
            }
            catch
            {
                // Non-blocking
            }
        }

        public async Task<int> CloseExpiredSessionsAsync(int inactivityTimeoutMinutes = 3)
        {
            return await _repo.CloseExpiredSessionsAsync(inactivityTimeoutMinutes);
        }

        public async Task<(List<UserLoginHistory> Items, int TotalCount)> GetLoginHistoryGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId)
        {
            return await _repo.GetLoginHistoryGridAsync(options, fromDate, toDate, userId);
        }

        public async Task<List<UserLoginHistory>> GetLiveActiveUsersAsync()
        {
            return await _repo.GetLiveActiveUsersAsync();
        }

        public async Task<(List<UserStayTimeVM> Items, int TotalCount)> GetUserStayTimeGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId)
        {
            return await _repo.GetUserStayTimeGridAsync(options, fromDate, toDate, userId);
        }

        public async Task<List<UserLoginHistory>> GetUserSessionsByDateAsync(int userId, DateTime usageDate)
        {
            return await _repo.GetUserSessionsByDateAsync(userId, usageDate);
        }

        public async Task LogActivityAsync(
            int userId,
            string userName,
            string actionType,
            string moduleName,
            string? recordId,
            string description,
            object? oldValues = null,
            object? newValues = null,
            string? ipAddress = null)
        {
            try
            {
                var log = new UserActivityLog
                {
                    UserID = userId,
                    UserName = string.IsNullOrWhiteSpace(userName) ? "System" : userName,
                    ActionType = actionType,
                    ModuleName = moduleName,
                    RecordId = recordId,
                    Description = description.Length > 500 ? description[..500] : description,
                    OldValues = SerializeSafe(oldValues),
                    NewValues = SerializeSafe(newValues),
                    IpAddress = ipAddress
                };
                await _repo.InsertActivityLogAsync(log);
            }
            catch
            {
                // Non-blocking: activity logging must never break business operations
            }
        }

        public async Task<(List<UserActivityLog> Items, int TotalCount)> GetActivityLogGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId, string? moduleName, string? actionType)
        {
            return await _repo.GetActivityLogGridAsync(options, fromDate, toDate, userId, moduleName, actionType);
        }

        public async Task<List<string>> GetDistinctActivityModulesAsync()
        {
            return await _repo.GetDistinctActivityModulesAsync();
        }

        private static string? SerializeSafe(object? value)
        {
            if (value == null) return null;
            if (value is string s) return s;
            try
            {
                return JsonSerializer.Serialize(value, JsonOpts);
            }
            catch
            {
                return value.ToString();
            }
        }

        private static (string Browser, string Device) ParseUserAgent(string? ua)
        {
            if (string.IsNullOrWhiteSpace(ua))
                return ("Unknown", "Unknown");

            string browser = "Other";
            if (ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase)) browser = "Microsoft Edge";
            else if (ua.Contains("OPR/", StringComparison.OrdinalIgnoreCase) || ua.Contains("Opera", StringComparison.OrdinalIgnoreCase)) browser = "Opera";
            else if (ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase)) browser = "Google Chrome";
            else if (ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase)) browser = "Mozilla Firefox";
            else if (ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase)) browser = "Safari";

            string device = "Desktop";
            if (ua.Contains("Android", StringComparison.OrdinalIgnoreCase)) device = "Android Mobile";
            else if (ua.Contains("iPhone", StringComparison.OrdinalIgnoreCase)) device = "iPhone";
            else if (ua.Contains("iPad", StringComparison.OrdinalIgnoreCase)) device = "iPad";
            else if (ua.Contains("Windows", StringComparison.OrdinalIgnoreCase)) device = "Windows PC";
            else if (ua.Contains("Macintosh", StringComparison.OrdinalIgnoreCase)) device = "Mac";
            else if (ua.Contains("Linux", StringComparison.OrdinalIgnoreCase)) device = "Linux PC";

            return (browser, device);
        }
    }
}
