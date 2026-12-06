using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Repository.Base;
using DealerManagement.Repository.Interfaces;

namespace DealerManagement.Repository.Repositories
{
    public class UserRepository : BaseRepository, IUserRepository
    {
        public UserRepository(IConfiguration configuration) : base(configuration)
        {
        }

        public async Task<User?> GetByUserNameAsync(string userName)
        {
            const string sql = @"
                SELECT TOP 1 
                    u.UserID, u.UserName, u.FullName, u.Email, u.PhoneNumber, u.PasswordHash, u.IsActive, 
                    u.ProfilePicture,
                    ISNULL(u.RoleID, ur.RoleID) AS RoleID, 
                    ISNULL(r.Name, r2.Name) AS RoleName, 
                    u.CreatedAt, u.CreatedBy, u.UpdatedAt, u.UpdatedBy
                FROM dbo.Users u
                LEFT JOIN dbo.Role r ON u.RoleID = r.Id
                LEFT JOIN dbo.UserRole ur ON u.UserID = ur.UserID
                LEFT JOIN dbo.Role r2 ON ur.RoleID = r2.Id
                WHERE u.UserName = @UserName";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = userName.Trim();

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }
            return null;
        }

        public async Task<User?> GetByIdAsync(int userId)
        {
            const string sql = @"
                SELECT TOP 1 
                    u.UserID, u.UserName, u.FullName, u.Email, u.PhoneNumber, u.PasswordHash, u.IsActive, 
                    u.ProfilePicture,
                    ISNULL(u.RoleID, ur.RoleID) AS RoleID, 
                    ISNULL(r.Name, r2.Name) AS RoleName, 
                    u.CreatedAt, u.CreatedBy, u.UpdatedAt, u.UpdatedBy
                FROM dbo.Users u
                LEFT JOIN dbo.Role r ON u.RoleID = r.Id
                LEFT JOIN dbo.UserRole ur ON u.UserID = ur.UserID
                LEFT JOIN dbo.Role r2 ON ur.RoleID = r2.Id
                WHERE u.UserID = @UserID";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }
            return null;
        }

        public async Task<List<User>> GetAllAsync()
        {
            const string sql = @"
                SELECT 
                    u.UserID, u.UserName, u.FullName, u.Email, u.PhoneNumber, u.PasswordHash, u.IsActive, 
                    u.ProfilePicture,
                    ISNULL(u.RoleID, ur.RoleID) AS RoleID, 
                    ISNULL(r.Name, r2.Name) AS RoleName, 
                    u.CreatedAt, u.CreatedBy, u.UpdatedAt, u.UpdatedBy
                FROM dbo.Users u
                LEFT JOIN dbo.Role r ON u.RoleID = r.Id
                LEFT JOIN dbo.UserRole ur ON u.UserID = ur.UserID
                LEFT JOIN dbo.Role r2 ON ur.RoleID = r2.Id
                ORDER BY u.UserID DESC";

            var list = new List<User>();
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapUser(reader));
            }
            return list;
        }

        public async Task<(List<User> Items, int TotalCount)> GetGridDataAsync(GridOptions options)
        {
            const string baseQuery = @"
                SELECT 
                    u.UserID, u.UserName, u.FullName, u.Email, u.PhoneNumber, u.PasswordHash, u.IsActive, 
                    u.ProfilePicture,
                    u.RoleID, r.Name AS RoleName, u.CreatedAt, u.CreatedBy, u.UpdatedAt, u.UpdatedBy
                FROM dbo.Users u
                LEFT JOIN dbo.Role r ON u.RoleID = r.Id";

            string filterCondition = options.filter != null ? GridQueryBuilder<User>.FilterCondition(options.filter) : "";
            string countQuery = $"SELECT COUNT(1) FROM ({baseQuery}) T" +
                                (string.IsNullOrEmpty(filterCondition) ? "" : " WHERE " + filterCondition);

            string pagedSql = GridQueryBuilder<User>.Query(options, baseQuery, "UserID DESC");

            var list = new List<User>();
            int totalCount = 0;

            using var conn = GetConnection();
            await conn.OpenAsync();

            // Total count
            using (var countCmd = CreateCommand(countQuery, conn))
            {
                var result = await countCmd.ExecuteScalarAsync();
                totalCount = Convert.ToInt32(result ?? 0);
            }

            // Paged data
            using (var dataCmd = CreateCommand(pagedSql, conn))
            {
                using var reader = await dataCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(MapUser(reader));
                }
            }

            return (list, totalCount);
        }

        public async Task<int> InsertAsync(User user)
        {
            const string sql = @"
                INSERT INTO dbo.Users (UserName, FullName, Email, PhoneNumber, PasswordHash, IsActive, RoleID, ProfilePicture, CreatedAt, CreatedBy)
                VALUES (@UserName, @FullName, @Email, @PhoneNumber, @PasswordHash, @IsActive, @RoleID, @ProfilePicture, @CreatedAt, @CreatedBy);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = user.UserName.Trim();
            cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = user.FullName.Trim();
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)user.Email ?? DBNull.Value;
            cmd.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 30).Value = (object?)user.PhoneNumber ?? DBNull.Value;
            cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = user.PasswordHash;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = user.IsActive;
            cmd.Parameters.Add("@RoleID", SqlDbType.Int).Value = (object?)user.RoleID ?? DBNull.Value;
            cmd.Parameters.Add("@ProfilePicture", SqlDbType.NVarChar, 500).Value = (object?)user.ProfilePicture ?? DBNull.Value;
            cmd.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = user.CreatedAt;
            cmd.Parameters.Add("@CreatedBy", SqlDbType.NVarChar, 50).Value = (object?)user.CreatedBy ?? DBNull.Value;

            await conn.OpenAsync();
            var newId = await cmd.ExecuteScalarAsync();
            int userId = Convert.ToInt32(newId);

            // Sync UserRole table if role is specified
            if (user.RoleID.HasValue)
            {
                const string userRoleSql = @"
                    IF NOT EXISTS (SELECT 1 FROM dbo.UserRole WHERE UserID = @UserID AND RoleID = @RoleID)
                    BEGIN
                        INSERT INTO dbo.UserRole (UserID, RoleID, CreatedAt, CreatedBy)
                        VALUES (@UserID, @RoleID, GETDATE(), @CreatedBy)
                    END;";
                using var urCmd = CreateCommand(userRoleSql, conn);
                urCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                urCmd.Parameters.Add("@RoleID", SqlDbType.Int).Value = user.RoleID.Value;
                urCmd.Parameters.Add("@CreatedBy", SqlDbType.NVarChar, 50).Value = (object?)user.CreatedBy ?? DBNull.Value;
                await urCmd.ExecuteNonQueryAsync();
            }

            return userId;
        }

        public async Task<int> UpdateAsync(User user)
        {
            const string sql = @"
                UPDATE dbo.Users
                SET FullName = @FullName,
                    Email = @Email,
                    PhoneNumber = @PhoneNumber,
                    IsActive = @IsActive,
                    RoleID = @RoleID,
                    ProfilePicture = @ProfilePicture,
                    UpdatedAt = SYSDATETIME(),
                    UpdatedBy = @UpdatedBy
                WHERE UserID = @UserID";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = user.UserID;
            cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = user.FullName.Trim();
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)user.Email ?? DBNull.Value;
            cmd.Parameters.Add("@PhoneNumber", SqlDbType.NVarChar, 30).Value = (object?)user.PhoneNumber ?? DBNull.Value;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = user.IsActive;
            cmd.Parameters.Add("@RoleID", SqlDbType.Int).Value = (object?)user.RoleID ?? DBNull.Value;
            cmd.Parameters.Add("@ProfilePicture", SqlDbType.NVarChar, 500).Value = (object?)user.ProfilePicture ?? DBNull.Value;
            cmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value = (object?)user.UpdatedBy ?? DBNull.Value;

            await conn.OpenAsync();
            int rows = await cmd.ExecuteNonQueryAsync();

            // Sync UserRole table
            if (user.RoleID.HasValue)
            {
                const string syncSql = @"
                    DELETE FROM dbo.UserRole WHERE UserID = @UserID;
                    INSERT INTO dbo.UserRole (UserID, RoleID, CreatedAt, CreatedBy)
                    VALUES (@UserID, @RoleID, GETDATE(), @UpdatedBy);";
                using var syncCmd = CreateCommand(syncSql, conn);
                syncCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = user.UserID;
                syncCmd.Parameters.Add("@RoleID", SqlDbType.Int).Value = user.RoleID.Value;
                syncCmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value = (object?)user.UpdatedBy ?? DBNull.Value;
                await syncCmd.ExecuteNonQueryAsync();
            }
            else
            {
                const string clearSql = "DELETE FROM dbo.UserRole WHERE UserID = @UserID;";
                using var clearCmd = CreateCommand(clearSql, conn);
                clearCmd.Parameters.Add("@UserID", SqlDbType.Int).Value = user.UserID;
                await clearCmd.ExecuteNonQueryAsync();
            }

            return rows;
        }

        public async Task<int> UpdateStatusAsync(int userId, bool isActive, string updatedBy)
        {
            const string sql = @"
                UPDATE dbo.Users
                SET IsActive = @IsActive,
                    UpdatedAt = SYSDATETIME(),
                    UpdatedBy = @UpdatedBy
                WHERE UserID = @UserID";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;
            cmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value = updatedBy;

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> UpdatePasswordAsync(int userId, string passwordHash, string updatedBy)
        {
            const string sql = @"
                UPDATE dbo.Users
                SET PasswordHash = @PasswordHash,
                    UpdatedAt = SYSDATETIME(),
                    UpdatedBy = @UpdatedBy
                WHERE UserID = @UserID";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = passwordHash;
            cmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value = updatedBy;

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> IsUserNameExistsAsync(string userName, int excludeUserId = 0)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Users
                WHERE UserName = @UserName AND (@ExcludeUserId = 0 OR UserID != @ExcludeUserId)";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserName", SqlDbType.NVarChar, 50).Value = userName.Trim();
            cmd.Parameters.Add("@ExcludeUserId", SqlDbType.Int).Value = excludeUserId;

            await conn.OpenAsync();
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync() ?? 0);
            return count > 0;
        }

        public async Task<bool> AssignRoleToUserAsync(int userId, int roleId, string? updatedBy)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                const string sql = @"
                    UPDATE dbo.Users 
                    SET RoleID = @RoleID, UpdatedAt = GETDATE(), UpdatedBy = @UpdatedBy
                    WHERE UserID = @UserID;

                    DELETE FROM dbo.UserRole WHERE UserID = @UserID;

                    INSERT INTO dbo.UserRole (UserID, RoleID, CreatedAt, CreatedBy)
                    VALUES (@UserID, @RoleID, GETDATE(), @UpdatedBy);";

                using var cmd = conn.CreateCommand();
                cmd.Transaction = transaction;
                cmd.CommandText = sql;
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@RoleID", SqlDbType.Int).Value = roleId;
                cmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value = (object?)updatedBy ?? DBNull.Value;

                await cmd.ExecuteNonQueryAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<int> GetActiveAdminCountAsync()
        {
            const string sql = @"
                SELECT COUNT(DISTINCT u.UserID)
                FROM dbo.Users u
                LEFT JOIN dbo.Role r ON u.RoleID = r.Id
                LEFT JOIN dbo.UserRole ur ON u.UserID = ur.UserID
                LEFT JOIN dbo.Role r2 ON ur.RoleID = r2.Id
                WHERE u.IsActive = 1 
                  AND (r.Name = 'Admin' OR r2.Name = 'Admin')";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync() ?? 0);
        }

        public async Task<int> UpdateProfilePictureAsync(int userId, string? profilePicture, string updatedBy)
        {
            const string sql = @"
                UPDATE dbo.Users
                SET ProfilePicture = @ProfilePicture,
                    UpdatedAt = SYSDATETIME(),
                    UpdatedBy = @UpdatedBy
                WHERE UserID = @UserID";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
            cmd.Parameters.Add("@ProfilePicture", SqlDbType.NVarChar, 500).Value = (object?)profilePicture ?? DBNull.Value;
            cmd.Parameters.Add("@UpdatedBy", SqlDbType.NVarChar, 50).Value = updatedBy;

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task EnsureProfilePictureColumnExistsAsync()
        {
            const string sql = @"
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns 
                    WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'ProfilePicture'
                )
                BEGIN
                    ALTER TABLE dbo.Users ADD ProfilePicture NVARCHAR(500) NULL;
                END";

            try
            {
                using var conn = GetConnection();
                using var cmd = CreateCommand(sql, conn);
                await conn.OpenAsync();
                await cmd.ExecuteNonQueryAsync();
            }
            catch
            {
                // Silently ignore if already exists or permission issues
            }
        }

        private static User MapUser(SqlDataReader reader)
        {
            return new User
            {
                UserID = reader.GetInt32(reader.GetOrdinal("UserID")),
                UserName = reader.GetString(reader.GetOrdinal("UserName")),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                Email = reader.IsDBNull(reader.GetOrdinal("Email")) ? null : reader.GetString(reader.GetOrdinal("Email")),
                PhoneNumber = reader.IsDBNull(reader.GetOrdinal("PhoneNumber")) ? null : reader.GetString(reader.GetOrdinal("PhoneNumber")),
                PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                RoleID = reader.IsDBNull(reader.GetOrdinal("RoleID")) ? null : reader.GetInt32(reader.GetOrdinal("RoleID")),
                RoleName = reader.IsDBNull(reader.GetOrdinal("RoleName")) ? null : reader.GetString(reader.GetOrdinal("RoleName")),
                ProfilePicture = HasColumn(reader, "ProfilePicture") && !reader.IsDBNull(reader.GetOrdinal("ProfilePicture"))
                    ? reader.GetString(reader.GetOrdinal("ProfilePicture"))
                    : null,
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                CreatedBy = reader.IsDBNull(reader.GetOrdinal("CreatedBy")) ? null : reader.GetString(reader.GetOrdinal("CreatedBy")),
                UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedAt")),
                UpdatedBy = reader.IsDBNull(reader.GetOrdinal("UpdatedBy")) ? null : reader.GetString(reader.GetOrdinal("UpdatedBy"))
            };
        }

        private static bool HasColumn(SqlDataReader reader, string columnName)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
