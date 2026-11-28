using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Model.ViewModels;

namespace DealerManagement.Service.Interfaces
{
    public interface IUserMonitoringService
    {
        Task EnsureTablesExistAsync();
        Task RecordLoginAsync(int userId, string userName, Guid sessionToken, string? ipAddress, string? userAgent);
        Task RecordLogoutAsync(Guid sessionToken, string logoutReason = "Logout");
        Task UpdateHeartbeatAsync(Guid sessionToken);
        Task<int> CloseExpiredSessionsAsync(int inactivityTimeoutMinutes = 3);

        Task<(List<UserLoginHistory> Items, int TotalCount)> GetLoginHistoryGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId);

        Task<List<UserLoginHistory>> GetLiveActiveUsersAsync();

        Task<(List<UserStayTimeVM> Items, int TotalCount)> GetUserStayTimeGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId);

        Task<List<UserLoginHistory>> GetUserSessionsByDateAsync(int userId, DateTime usageDate);

        Task LogActivityAsync(
            int userId,
            string userName,
            string actionType,
            string moduleName,
            string? recordId,
            string description,
            object? oldValues = null,
            object? newValues = null,
            string? ipAddress = null);

        Task<(List<UserActivityLog> Items, int TotalCount)> GetActivityLogGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId, string? moduleName, string? actionType);

        Task<List<string>> GetDistinctActivityModulesAsync();
    }
}
