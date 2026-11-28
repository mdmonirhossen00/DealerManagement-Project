using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Model.ViewModels;

namespace DealerManagement.Repository.Interfaces
{
    public interface IUserMonitoringRepository
    {
        Task EnsureTablesExistAsync();
        Task<long> RecordLoginAsync(UserLoginHistory loginHistory);
        Task<bool> RecordLogoutAsync(Guid sessionToken, string logoutReason);
        Task<bool> UpdateHeartbeatAsync(Guid sessionToken);
        Task<int> CloseExpiredSessionsAsync(int inactivityTimeoutMinutes);

        Task<(List<UserLoginHistory> Items, int TotalCount)> GetLoginHistoryGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId);

        Task<List<UserLoginHistory>> GetLiveActiveUsersAsync();

        Task<(List<UserStayTimeVM> Items, int TotalCount)> GetUserStayTimeGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId);

        Task<List<UserLoginHistory>> GetUserSessionsByDateAsync(int userId, DateTime usageDate);

        Task<long> InsertActivityLogAsync(UserActivityLog log);

        Task<(List<UserActivityLog> Items, int TotalCount)> GetActivityLogGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId, string? moduleName, string? actionType);

        Task<List<string>> GetDistinctActivityModulesAsync();
    }
}
