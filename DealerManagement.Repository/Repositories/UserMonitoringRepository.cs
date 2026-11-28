using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Model.ViewModels;
using DealerManagement.Repository.Base;
using DealerManagement.Repository.Interfaces;

namespace DealerManagement.Repository.Repositories
{
    public class UserMonitoringRepository : BaseRepository, IUserMonitoringRepository
    {
        public UserMonitoringRepository(IConfiguration configuration) : base(configuration)
        {
        }

        public async Task EnsureTablesExistAsync()
        {
            const string sql = @"
                IF OBJECT_ID('dbo.UserLoginHistory', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.UserLoginHistory (
                        LoginHistoryID      BIGINT IDENTITY(1,1) PRIMARY KEY,
                        UserID              INT NOT NULL,
                        UserName            NVARCHAR(50) NOT NULL,
                        SessionToken        UNIQUEIDENTIFIER NOT NULL,
                        LoginTime           DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
                        LogoutTime          DATETIME2 NULL,
                        LastActivityTime    DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
                        StayDurationSeconds INT NOT NULL DEFAULT 0,
                        IsOnline            BIT NOT NULL DEFAULT 1,
                        LogoutReason        NVARCHAR(50) NULL,
                        IpAddress           NVARCHAR(50) NULL,
                        Browser             NVARCHAR(100) NULL,
                        Device              NVARCHAR(100) NULL,
                        UserAgent           NVARCHAR(500) NULL
                    );
                    CREATE INDEX IX_UserLoginHistory_UserID_LoginTime ON dbo.UserLoginHistory(UserID, LoginTime DESC);
                    CREATE INDEX IX_UserLoginHistory_IsOnline_LastActivity ON dbo.UserLoginHistory(IsOnline, LastActivityTime);
                    CREATE UNIQUE INDEX IX_UserLoginHistory_SessionToken ON dbo.UserLoginHistory(SessionToken);
                END

                IF OBJECT_ID('dbo.UserActivityLog', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.UserActivityLog (
                        ActivityLogID   BIGINT IDENTITY(1,1) PRIMARY KEY,
                        UserID          INT NOT NULL,
                        UserName        NVARCHAR(50) NOT NULL,
                        ActionType      NVARCHAR(20) NOT NULL,
                        ModuleName      NVARCHAR(100) NOT NULL,
                        RecordId        NVARCHAR(100) NULL,
                        Description     NVARCHAR(500) NOT NULL,
                        OldValues       NVARCHAR(MAX) NULL,
                        NewValues       NVARCHAR(MAX) NULL,
                        IpAddress       NVARCHAR(50) NULL,
                        ActionDateTime  DATETIME2 NOT NULL DEFAULT SYSDATETIME()
                    );
                    CREATE INDEX IX_UserActivityLog_ActionDateTime ON dbo.UserActivityLog(ActionDateTime DESC);
                    CREATE INDEX IX_UserActivityLog_UserID_Module ON dbo.UserActivityLog(UserID, ModuleName);
                END";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<long> RecordLoginAsync(UserLoginHistory loginHistory)
        {
            const string sql = @"
                INSERT INTO dbo.UserLoginHistory
                    (UserID, UserName, SessionToken, LoginTime, LastActivityTime, StayDurationSeconds, IsOnline, IpAddress, Browser, Device, UserAgent)
                OUTPUT INSERTED.LoginHistoryID
                VALUES
                    (@UserID, @UserName, @SessionToken, SYSDATETIME(), SYSDATETIME(), 0, 1, @IpAddress, @Browser, @Device, @UserAgent)";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = loginHistory.UserID;
            cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = loginHistory.UserName;
            cmd.Parameters.Add("@SessionToken", SqlDbType.UniqueIdentifier).Value = loginHistory.SessionToken;
            cmd.Parameters.Add("@IpAddress", SqlDbType.NVarChar, 50).Value = (object?)loginHistory.IpAddress ?? DBNull.Value;
            cmd.Parameters.Add("@Browser", SqlDbType.NVarChar, 100).Value = (object?)loginHistory.Browser ?? DBNull.Value;
            cmd.Parameters.Add("@Device", SqlDbType.NVarChar, 100).Value = (object?)loginHistory.Device ?? DBNull.Value;
            cmd.Parameters.Add("@UserAgent", SqlDbType.NVarChar, 500).Value = (object?)loginHistory.UserAgent ?? DBNull.Value;

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result ?? 0);
        }

        public async Task<bool> RecordLogoutAsync(Guid sessionToken, string logoutReason)
        {
            const string sql = @"
                UPDATE dbo.UserLoginHistory
                SET LogoutTime = SYSDATETIME(),
                    LastActivityTime = SYSDATETIME(),
                    StayDurationSeconds = CASE
                        WHEN DATEDIFF(SECOND, LoginTime, SYSDATETIME()) < 0 THEN 0
                        ELSE DATEDIFF(SECOND, LoginTime, SYSDATETIME())
                    END,
                    IsOnline = 0,
                    LogoutReason = @LogoutReason
                WHERE SessionToken = @SessionToken AND IsOnline = 1";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@SessionToken", SqlDbType.UniqueIdentifier).Value = sessionToken;
            cmd.Parameters.Add("@LogoutReason", SqlDbType.NVarChar, 50).Value = logoutReason;

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<bool> UpdateHeartbeatAsync(Guid sessionToken)
        {
            const string sql = @"
                UPDATE dbo.UserLoginHistory
                SET LastActivityTime = SYSDATETIME(),
                    StayDurationSeconds = CASE
                        WHEN DATEDIFF(SECOND, LoginTime, SYSDATETIME()) < 0 THEN 0
                        ELSE DATEDIFF(SECOND, LoginTime, SYSDATETIME())
                    END
                WHERE SessionToken = @SessionToken AND IsOnline = 1";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@SessionToken", SqlDbType.UniqueIdentifier).Value = sessionToken;

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<int> CloseExpiredSessionsAsync(int inactivityTimeoutMinutes)
        {
            const string sql = @"
                UPDATE dbo.UserLoginHistory
                SET IsOnline = 0,
                    LogoutTime = LastActivityTime,
                    LogoutReason = 'Disconnected / SessionExpired',
                    StayDurationSeconds = CASE
                        WHEN DATEDIFF(SECOND, LoginTime, LastActivityTime) < 0 THEN 0
                        ELSE DATEDIFF(SECOND, LoginTime, LastActivityTime)
                    END
                WHERE IsOnline = 1
                  AND LastActivityTime < DATEADD(MINUTE, -@TimeoutMinutes, SYSDATETIME())";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@TimeoutMinutes", SqlDbType.Int).Value = inactivityTimeoutMinutes;

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<(List<UserLoginHistory> Items, int TotalCount)> GetLoginHistoryGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId)
        {
            const string baseQuery = @"
                SELECT
                    H.LoginHistoryID,
                    H.UserID,
                    H.UserName,
                    ISNULL(U.FullName, H.UserName) AS FullName,
                    ISNULL(R.Name, ISNULL(UR_Role.Name, '')) AS RoleName,
                    H.SessionToken,
                    H.LoginTime,
                    H.LogoutTime,
                    H.LastActivityTime,
                    CASE
                        WHEN H.IsOnline = 1 THEN DATEDIFF(SECOND, H.LoginTime, SYSDATETIME())
                        ELSE H.StayDurationSeconds
                    END AS StayDurationSeconds,
                    H.IsOnline,
                    H.LogoutReason,
                    H.IpAddress,
                    H.Browser,
                    H.Device,
                    H.UserAgent
                FROM dbo.UserLoginHistory H
                LEFT JOIN dbo.Users U ON H.UserID = U.UserID
                LEFT JOIN dbo.Role R ON U.RoleID = R.Id
                OUTER APPLY (
                    SELECT TOP 1 R2.Name
                    FROM dbo.UserRole UR
                    INNER JOIN dbo.Role R2 ON UR.RoleID = R2.Id
                    WHERE UR.UserID = U.UserID
                ) UR_Role";

            var customConditions = new List<string>();
            if (fromDate.HasValue)
                customConditions.Add("LoginTime >= @FromDate");
            if (toDate.HasValue)
                customConditions.Add("LoginTime < @ToDate");
            if (userId.HasValue && userId.Value > 0)
                customConditions.Add("UserID = @FilterUserId");

            string gridCondition = string.Join(" AND ", customConditions);
            string filterCondition = options?.filter != null ? GridQueryBuilder<UserLoginHistory>.FilterCondition(options.filter) : "";

            var allWhere = new List<string>();
            if (!string.IsNullOrEmpty(filterCondition)) allWhere.Add(filterCondition);
            if (!string.IsNullOrEmpty(gridCondition)) allWhere.Add(gridCondition);

            string countQuery = $"SELECT COUNT(1) FROM ({baseQuery}) T" +
                                (allWhere.Count > 0 ? " WHERE " + string.Join(" AND ", allWhere) : "");
            string pagedSql = GridQueryBuilder<UserLoginHistory>.Query(options ?? new GridOptions(), baseQuery, "LoginTime DESC", gridCondition);

            var list = new List<UserLoginHistory>();
            int totalCount = 0;

            using var conn = GetConnection();
            await conn.OpenAsync();

            using (var countCmd = CreateCommand(countQuery, conn))
            {
                AddFilterParameters(countCmd, fromDate, toDate, userId);
                totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync() ?? 0);
            }

            using (var dataCmd = CreateCommand(pagedSql, conn))
            {
                AddFilterParameters(dataCmd, fromDate, toDate, userId);
                using var reader = await dataCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(MapLoginHistory(reader));
                }
            }

            return (list, totalCount);
        }

        public async Task<List<UserLoginHistory>> GetLiveActiveUsersAsync()
        {
            const string sql = @"
                SELECT
                    H.LoginHistoryID,
                    H.UserID,
                    H.UserName,
                    ISNULL(U.FullName, H.UserName) AS FullName,
                    ISNULL(R.Name, ISNULL(UR_Role.Name, '')) AS RoleName,
                    H.SessionToken,
                    H.LoginTime,
                    H.LogoutTime,
                    H.LastActivityTime,
                    DATEDIFF(SECOND, H.LoginTime, SYSDATETIME()) AS StayDurationSeconds,
                    H.IsOnline,
                    H.LogoutReason,
                    H.IpAddress,
                    H.Browser,
                    H.Device,
                    H.UserAgent
                FROM dbo.UserLoginHistory H
                LEFT JOIN dbo.Users U ON H.UserID = U.UserID
                LEFT JOIN dbo.Role R ON U.RoleID = R.Id
                OUTER APPLY (
                    SELECT TOP 1 R2.Name
                    FROM dbo.UserRole UR
                    INNER JOIN dbo.Role R2 ON UR.RoleID = R2.Id
                    WHERE UR.UserID = U.UserID
                ) UR_Role
                WHERE H.IsOnline = 1
                ORDER BY H.LastActivityTime DESC";

            var list = new List<UserLoginHistory>();
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapLoginHistory(reader));
            }
            return list;
        }

        public async Task<(List<UserStayTimeVM> Items, int TotalCount)> GetUserStayTimeGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId)
        {
            const string baseQuery = @"
                SELECT
                    H.UserID,
                    H.UserName,
                    ISNULL(U.FullName, H.UserName) AS FullName,
                    MAX(ISNULL(R.Name, ISNULL(UR_Role.Name, ''))) AS RoleName,
                    CAST(H.LoginTime AS DATE) AS UsageDate,
                    COUNT(1) AS SessionCount,
                    SUM(
                        CASE
                            WHEN H.IsOnline = 1 THEN DATEDIFF(SECOND, H.LoginTime, SYSDATETIME())
                            ELSE H.StayDurationSeconds
                        END
                    ) AS TotalStaySeconds,
                    MIN(H.LoginTime) AS FirstLoginTime,
                    MAX(H.LastActivityTime) AS LastActivityTime,
                    CAST(MAX(CAST(H.IsOnline AS INT)) AS BIT) AS HasActiveSession
                FROM dbo.UserLoginHistory H
                LEFT JOIN dbo.Users U ON H.UserID = U.UserID
                LEFT JOIN dbo.Role R ON U.RoleID = R.Id
                OUTER APPLY (
                    SELECT TOP 1 R2.Name
                    FROM dbo.UserRole UR
                    INNER JOIN dbo.Role R2 ON UR.RoleID = R2.Id
                    WHERE UR.UserID = U.UserID
                ) UR_Role
                GROUP BY H.UserID, H.UserName, U.FullName, CAST(H.LoginTime AS DATE)";

            var customConditions = new List<string>();
            if (fromDate.HasValue)
                customConditions.Add("UsageDate >= @FromDate");
            if (toDate.HasValue)
                customConditions.Add("UsageDate < @ToDate");
            if (userId.HasValue && userId.Value > 0)
                customConditions.Add("UserID = @FilterUserId");

            string gridCondition = string.Join(" AND ", customConditions);
            string filterCondition = options?.filter != null ? GridQueryBuilder<UserStayTimeVM>.FilterCondition(options.filter) : "";

            var allWhere = new List<string>();
            if (!string.IsNullOrEmpty(filterCondition)) allWhere.Add(filterCondition);
            if (!string.IsNullOrEmpty(gridCondition)) allWhere.Add(gridCondition);

            string countQuery = $"SELECT COUNT(1) FROM ({baseQuery}) T" +
                                (allWhere.Count > 0 ? " WHERE " + string.Join(" AND ", allWhere) : "");
            string pagedSql = GridQueryBuilder<UserStayTimeVM>.Query(options ?? new GridOptions(), baseQuery, "UsageDate DESC, TotalStaySeconds DESC", gridCondition);

            var list = new List<UserStayTimeVM>();
            int totalCount = 0;

            using var conn = GetConnection();
            await conn.OpenAsync();

            using (var countCmd = CreateCommand(countQuery, conn))
            {
                AddFilterParameters(countCmd, fromDate, toDate, userId);
                totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync() ?? 0);
            }

            using (var dataCmd = CreateCommand(pagedSql, conn))
            {
                AddFilterParameters(dataCmd, fromDate, toDate, userId);
                using var reader = await dataCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new UserStayTimeVM
                    {
                        UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                        UserName = reader.GetString(reader.GetOrdinal("UserName")),
                        FullName = reader.IsDBNull(reader.GetOrdinal("FullName")) ? null : reader.GetString(reader.GetOrdinal("FullName")),
                        RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName")) ? null : reader.GetString(reader.GetOrdinal("RoleName")),
                        UsageDate = reader.GetDateTime(reader.GetOrdinal("UsageDate")),
                        SessionCount = reader.GetInt32(reader.GetOrdinal("SessionCount")),
                        TotalStaySeconds = reader.GetInt32(reader.GetOrdinal("TotalStaySeconds")),
                        FirstLoginTime = reader.GetDateTime(reader.GetOrdinal("FirstLoginTime")),
                        LastActivityTime = reader.GetDateTime(reader.GetOrdinal("LastActivityTime")),
                        HasActiveSession = reader.GetBoolean(reader.GetOrdinal("HasActiveSession"))
                    });
                }
            }

            return (list, totalCount);
        }

        public async Task<List<UserLoginHistory>> GetUserSessionsByDateAsync(int userId, DateTime usageDate)
        {
            const string sql = @"
                SELECT
                    H.LoginHistoryID,
                    H.UserID,
                    H.UserName,
                    ISNULL(U.FullName, H.UserName) AS FullName,
                    ISNULL(R.Name, ISNULL(UR_Role.Name, '')) AS RoleName,
                    H.SessionToken,
                    H.LoginTime,
                    H.LogoutTime,
                    H.LastActivityTime,
                    CASE
                        WHEN H.IsOnline = 1 THEN DATEDIFF(SECOND, H.LoginTime, SYSDATETIME())
                        ELSE H.StayDurationSeconds
                    END AS StayDurationSeconds,
                    H.IsOnline,
                    H.LogoutReason,
                    H.IpAddress,
                    H.Browser,
                    H.Device,
                    H.UserAgent
                FROM dbo.UserLoginHistory H
                LEFT JOIN dbo.Users U ON H.UserID = U.UserID
                LEFT JOIN dbo.Role R ON U.RoleID = R.Id
                OUTER APPLY (
                    SELECT TOP 1 R2.Name
                    FROM dbo.UserRole UR
                    INNER JOIN dbo.Role R2 ON UR.RoleID = R2.Id
                    WHERE UR.UserID = U.UserID
                ) UR_Role
                WHERE H.UserID = @UserID AND CAST(H.LoginTime AS DATE) = @UsageDate
                ORDER BY H.LoginTime DESC";

            var list = new List<UserLoginHistory>();
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@UsageDate", SqlDbType.Date).Value = usageDate.Date;

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapLoginHistory(reader));
            }
            return list;
        }

        public async Task<long> InsertActivityLogAsync(UserActivityLog log)
        {
            const string sql = @"
                INSERT INTO dbo.UserActivityLog
                    (UserID, UserName, ActionType, ModuleName, RecordId, Description, OldValues, NewValues, IpAddress, ActionDateTime)
                OUTPUT INSERTED.ActivityLogID
                VALUES
                    (@UserID, @UserName, @ActionType, @ModuleName, @RecordId, @Description, @OldValues, @NewValues, @IpAddress, SYSDATETIME())";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = log.UserID;
            cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = log.UserName;
            cmd.Parameters.Add("@ActionType", SqlDbType.NVarChar, 20).Value = log.ActionType;
            cmd.Parameters.Add("@ModuleName", SqlDbType.NVarChar, 100).Value = log.ModuleName;
            cmd.Parameters.Add("@RecordId", SqlDbType.NVarChar, 100).Value = (object?)log.RecordId ?? DBNull.Value;
            cmd.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = log.Description;
            cmd.Parameters.Add("@OldValues", SqlDbType.NVarChar, -1).Value = (object?)log.OldValues ?? DBNull.Value;
            cmd.Parameters.Add("@NewValues", SqlDbType.NVarChar, -1).Value = (object?)log.NewValues ?? DBNull.Value;
            cmd.Parameters.Add("@IpAddress", SqlDbType.NVarChar, 50).Value = (object?)log.IpAddress ?? DBNull.Value;

            await conn.OpenAsync();
            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(result ?? 0);
        }

        public async Task<(List<UserActivityLog> Items, int TotalCount)> GetActivityLogGridAsync(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId, string? moduleName, string? actionType)
        {
            const string baseQuery = @"
                SELECT
                    A.ActivityLogID,
                    A.UserID,
                    A.UserName,
                    ISNULL(U.FullName, A.UserName) AS FullName,
                    A.ActionType,
                    A.ModuleName,
                    A.RecordId,
                    A.Description,
                    A.OldValues,
                    A.NewValues,
                    A.IpAddress,
                    A.ActionDateTime
                FROM dbo.UserActivityLog A
                LEFT JOIN dbo.Users U ON A.UserID = U.UserID";

            var customConditions = new List<string>();
            if (fromDate.HasValue)
                customConditions.Add("ActionDateTime >= @FromDate");
            if (toDate.HasValue)
                customConditions.Add("ActionDateTime < @ToDate");
            if (userId.HasValue && userId.Value > 0)
                customConditions.Add("UserID = @FilterUserId");
            if (!string.IsNullOrWhiteSpace(moduleName))
                customConditions.Add("ModuleName = @ModuleName");
            if (!string.IsNullOrWhiteSpace(actionType))
                customConditions.Add("ActionType = @ActionType");

            string gridCondition = string.Join(" AND ", customConditions);
            string filterCondition = options?.filter != null ? GridQueryBuilder<UserActivityLog>.FilterCondition(options.filter) : "";

            var allWhere = new List<string>();
            if (!string.IsNullOrEmpty(filterCondition)) allWhere.Add(filterCondition);
            if (!string.IsNullOrEmpty(gridCondition)) allWhere.Add(gridCondition);

            string countQuery = $"SELECT COUNT(1) FROM ({baseQuery}) T" +
                                (allWhere.Count > 0 ? " WHERE " + string.Join(" AND ", allWhere) : "");
            string pagedSql = GridQueryBuilder<UserActivityLog>.Query(options ?? new GridOptions(), baseQuery, "ActionDateTime DESC", gridCondition);

            var list = new List<UserActivityLog>();
            int totalCount = 0;

            using var conn = GetConnection();
            await conn.OpenAsync();

            using (var countCmd = CreateCommand(countQuery, conn))
            {
                AddFilterParameters(countCmd, fromDate, toDate, userId, moduleName, actionType);
                totalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync() ?? 0);
            }

            using (var dataCmd = CreateCommand(pagedSql, conn))
            {
                AddFilterParameters(dataCmd, fromDate, toDate, userId, moduleName, actionType);
                using var reader = await dataCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(new UserActivityLog
                    {
                        ActivityLogID = reader.GetInt64(reader.GetOrdinal("ActivityLogID")),
                        UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                        UserName = reader.GetString(reader.GetOrdinal("UserName")),
                        FullName = reader.IsDBNull(reader.GetOrdinal("FullName")) ? null : reader.GetString(reader.GetOrdinal("FullName")),
                        ActionType = reader.GetString(reader.GetOrdinal("ActionType")),
                        ModuleName = reader.GetString(reader.GetOrdinal("ModuleName")),
                        RecordId = reader.IsDBNull(reader.GetOrdinal("RecordId")) ? null : reader.GetString(reader.GetOrdinal("RecordId")),
                        Description = reader.GetString(reader.GetOrdinal("Description")),
                        OldValues = reader.IsDBNull(reader.GetOrdinal("OldValues")) ? null : reader.GetString(reader.GetOrdinal("OldValues")),
                        NewValues = reader.IsDBNull(reader.GetOrdinal("NewValues")) ? null : reader.GetString(reader.GetOrdinal("NewValues")),
                        IpAddress = reader.IsDBNull(reader.GetOrdinal("IpAddress")) ? null : reader.GetString(reader.GetOrdinal("IpAddress")),
                        ActionDateTime = reader.GetDateTime(reader.GetOrdinal("ActionDateTime"))
                    });
                }
            }

            return (list, totalCount);
        }

        public async Task<List<string>> GetDistinctActivityModulesAsync()
        {
            const string sql = "SELECT DISTINCT ModuleName FROM dbo.UserActivityLog ORDER BY ModuleName";
            var list = new List<string>();
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(reader.GetString(0));
            }
            return list;
        }

        private static void AddFilterParameters(
            SqlCommand cmd,
            DateTime? fromDate,
            DateTime? toDate,
            int? userId,
            string? moduleName = null,
            string? actionType = null)
        {
            if (fromDate.HasValue)
                cmd.Parameters.Add("@FromDate", SqlDbType.DateTime2).Value = fromDate.Value.Date;
            if (toDate.HasValue)
                cmd.Parameters.Add("@ToDate", SqlDbType.DateTime2).Value = toDate.Value.Date.AddDays(1);
            if (userId.HasValue && userId.Value > 0)
                cmd.Parameters.Add("@FilterUserId", SqlDbType.Int).Value = userId.Value;
            if (!string.IsNullOrWhiteSpace(moduleName))
                cmd.Parameters.Add("@ModuleName", SqlDbType.NVarChar, 100).Value = moduleName.Trim();
            if (!string.IsNullOrWhiteSpace(actionType))
                cmd.Parameters.Add("@ActionType", SqlDbType.NVarChar, 20).Value = actionType.Trim();
        }

        private static UserLoginHistory MapLoginHistory(SqlDataReader reader)
        {
            return new UserLoginHistory
            {
                LoginHistoryID = reader.GetInt64(reader.GetOrdinal("LoginHistoryID")),
                UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                UserName = reader.GetString(reader.GetOrdinal("UserName")),
                FullName = reader.IsDBNull(reader.GetOrdinal("FullName")) ? null : reader.GetString(reader.GetOrdinal("FullName")),
                RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName")) ? null : reader.GetString(reader.GetOrdinal("RoleName")),
                SessionToken = reader.GetGuid(reader.GetOrdinal("SessionToken")),
                LoginTime = reader.GetDateTime(reader.GetOrdinal("LoginTime")),
                LogoutTime = reader.IsDBNull(reader.GetOrdinal("LogoutTime")) ? null : reader.GetDateTime(reader.GetOrdinal("LogoutTime")),
                LastActivityTime = reader.GetDateTime(reader.GetOrdinal("LastActivityTime")),
                StayDurationSeconds = reader.GetInt32(reader.GetOrdinal("StayDurationSeconds")),
                IsOnline = reader.GetBoolean(reader.GetOrdinal("IsOnline")),
                LogoutReason = reader.IsDBNull(reader.GetOrdinal("LogoutReason")) ? null : reader.GetString(reader.GetOrdinal("LogoutReason")),
                IpAddress = reader.IsDBNull(reader.GetOrdinal("IpAddress")) ? null : reader.GetString(reader.GetOrdinal("IpAddress")),
                Browser = reader.IsDBNull(reader.GetOrdinal("Browser")) ? null : reader.GetString(reader.GetOrdinal("Browser")),
                Device = reader.IsDBNull(reader.GetOrdinal("Device")) ? null : reader.GetString(reader.GetOrdinal("Device")),
                UserAgent = reader.IsDBNull(reader.GetOrdinal("UserAgent")) ? null : reader.GetString(reader.GetOrdinal("UserAgent"))
            };
        }
    }
}
