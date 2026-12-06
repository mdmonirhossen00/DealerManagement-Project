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
    public class MenuRepository : BaseRepository, IMenuRepository
    {
        public MenuRepository(IConfiguration configuration) : base(configuration)
        {
        }

        public async Task<List<Menu>> GetActiveMenusAsync()
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);

            // Check if full menus need to be seeded into dbo.Menu
            const string checkSql = "SELECT COUNT(1) FROM dbo.Menu WHERE Controller IS NOT NULL AND Controller NOT IN ('Home', 'Login')";
            using (var checkCmd = conn.CreateCommand())
            {
                checkCmd.CommandText = checkSql;
                var count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync() ?? 0);
                if (count < 20)
                {
                    await SeedAllMenusInternalAsync(conn);
                }
            }

            await EnsureMonitoringMenusExistAsync(conn);

            const string sql = @"
                SELECT 
                    M.Id,
                    M.[Name],
                    M.Controller,
                    M.[Action],
                    M.[Url],
                    M.IconClass,
                    M.ParentId,
                    M.SubParentId,
                    M.SubChildId,
                    M.DisplayOrder,
                    M.Module,
                    M.IsActive,
                    M.CreatedAt,
                    M.OrderLevel,
                    (SELECT COUNT(1) FROM dbo.Menu C WHERE C.ParentId = M.Id AND C.IsActive = 1) AS TotalChild,
                    (SELECT COUNT(1) FROM dbo.Menu SC WHERE SC.SubChildId = M.Id AND SC.IsActive = 1) AS TotalSubChild
                FROM dbo.Menu M
                WHERE M.IsActive = 1
                ORDER BY M.ParentId ASC, M.DisplayOrder ASC";

            var list = new List<Menu>();
            using (var cmd = CreateCommand(sql, conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    list.Add(MapMenu(reader));
                }
            }

            return list;
        }

        public async Task<List<Menu>> GetAllAsync()
        {
            const string sql = @"
                SELECT 
                    M.Id,
                    M.[Name],
                    M.Controller,
                    M.[Action],
                    M.[Url],
                    M.IconClass,
                    M.ParentId,
                    M.SubParentId,
                    M.SubChildId,
                    M.DisplayOrder,
                    M.Module,
                    M.IsActive,
                    M.CreatedAt,
                    M.OrderLevel,
                    (SELECT COUNT(1) FROM dbo.Menu C WHERE C.ParentId = M.Id) AS TotalChild,
                    (SELECT COUNT(1) FROM dbo.Menu SC WHERE SC.SubChildId = M.Id) AS TotalSubChild
                FROM dbo.Menu M
                ORDER BY M.ParentId ASC, M.DisplayOrder ASC";

            var list = new List<Menu>();
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);

            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapMenu(reader));
            }
            return list;
        }

        public async Task<Menu?> GetByIdAsync(int id)
        {
            const string sql = @"
                SELECT TOP 1
                    M.Id,
                    M.[Name],
                    M.Controller,
                    M.[Action],
                    M.[Url],
                    M.IconClass,
                    M.ParentId,
                    M.SubParentId,
                    M.SubChildId,
                    M.DisplayOrder,
                    M.Module,
                    M.IsActive,
                    M.CreatedAt,
                    M.OrderLevel,
                    (SELECT COUNT(1) FROM dbo.Menu C WHERE C.ParentId = M.Id) AS TotalChild,
                    (SELECT COUNT(1) FROM dbo.Menu SC WHERE SC.SubChildId = M.Id) AS TotalSubChild
                FROM dbo.Menu M
                WHERE M.Id = @Id";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);
            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapMenu(reader);
            }
            return null;
        }

        public async Task<(List<Menu> Items, int TotalCount)> GetGridDataAsync(GridOptions options)
        {
            const string baseQuery = @"
                SELECT 
                    Id,
                    [Name],
                    Controller,
                    [Action],
                    [Url],
                    IconClass,
                    ParentId,
                    SubParentId,
                    SubChildId,
                    DisplayOrder,
                    Module,
                    IsActive,
                    CreatedAt,
                    ISNULL(OrderLevel, 0) AS OrderLevel,
                    (SELECT COUNT(1) FROM dbo.Menu C WHERE C.ParentId = dbo.Menu.Id) AS TotalChild,
                    (SELECT COUNT(1) FROM dbo.Menu SC WHERE SC.SubChildId = dbo.Menu.Id) AS TotalSubChild
                FROM dbo.Menu";

            string countQuery = "SELECT COUNT(1) FROM dbo.Menu";

            string filterCondition = options.filter != null ? GridQueryBuilder<Menu>.FilterCondition(options.filter) : "";
            if (!string.IsNullOrEmpty(filterCondition))
            {
                countQuery += " WHERE " + filterCondition;
            }

            string pagedSql = GridQueryBuilder<Menu>.Query(options, baseQuery, "OrderLevel ASC, Id ASC");

            var list = new List<Menu>();
            int totalCount = 0;

            using var conn = GetConnection();
            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);

            using (var countCmd = CreateCommand(countQuery, conn))
            {
                var result = await countCmd.ExecuteScalarAsync();
                totalCount = Convert.ToInt32(result ?? 0);
            }

            using (var dataCmd = CreateCommand(pagedSql, conn))
            {
                using var reader = await dataCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    list.Add(MapMenu(reader));
                }
            }

            return (list, totalCount);
        }

        public async Task<int> InsertAsync(Menu model)
        {
            const string sql = @"
                INSERT INTO dbo.Menu
                    ([Name], Controller, [Action], [Url], IconClass, ParentId, SubParentId, SubChildId, DisplayOrder, Module, IsActive, CreatedAt, OrderLevel)
                OUTPUT INSERTED.Id
                VALUES
                    (@Name, @Controller, @Action, @Url, @IconClass, @ParentId, @SubParentId, @SubChildId, @DisplayOrder, @Module, @IsActive, SYSDATETIME(), @OrderLevel)";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            AddMenuParameters(cmd, model);

            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);
            var id = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(id);
        }

        public async Task<bool> UpdateAsync(Menu model)
        {
            const string sql = @"
                UPDATE dbo.Menu
                SET [Name] = @Name,
                    Controller = @Controller,
                    [Action] = @Action,
                    [Url] = @Url,
                    IconClass = @IconClass,
                    ParentId = @ParentId,
                    SubParentId = @SubParentId,
                    SubChildId = @SubChildId,
                    DisplayOrder = @DisplayOrder,
                    Module = @Module,
                    IsActive = @IsActive,
                    OrderLevel = @OrderLevel
                WHERE Id = @Id";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            AddMenuParameters(cmd, model);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = model.Id;

            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);
            int rows = await cmd.ExecuteNonQueryAsync();
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            const string sql = "DELETE FROM dbo.Menu WHERE Id = @Id";
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);
            int rows = await cmd.ExecuteNonQueryAsync();
            return rows > 0;
        }

        public async Task<bool> ExistsDuplicateMenuAsync(string name, string? controller, string? action, int parentId, int excludeId = 0)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Menu
                WHERE Id <> @ExcludeId
                  AND (
                        (LOWER(LTRIM(RTRIM([Name]))) = LOWER(@Name) AND ParentId = @ParentId)
                        OR (
                            @Controller IS NOT NULL AND @Action IS NOT NULL
                            AND LOWER(LTRIM(RTRIM(ISNULL(Controller, '')))) = LOWER(@Controller)
                            AND LOWER(LTRIM(RTRIM(ISNULL([Action], '')))) = LOWER(@Action)
                        )
                      )";

            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = excludeId;
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name.Trim();
            cmd.Parameters.Add("@ParentId", SqlDbType.Int).Value = parentId;
            cmd.Parameters.Add("@Controller", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(controller) ? DBNull.Value : controller.Trim();
            cmd.Parameters.Add("@Action", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(action) ? DBNull.Value : action.Trim();

            await conn.OpenAsync();
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync() ?? 0);
            return count > 0;
        }

        public async Task<bool> ExistsOrderLevelAsync(int orderLevel, int excludeId = 0)
        {
            const string sql = "SELECT COUNT(1) FROM dbo.Menu WHERE OrderLevel = @OrderLevel AND Id <> @ExcludeId";
            using var conn = GetConnection();
            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@OrderLevel", SqlDbType.Int).Value = orderLevel;
            cmd.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = excludeId;

            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync() ?? 0);
            return count > 0;
        }

        public async Task<int> GetMaxOrderLevelAsync()
        {
            const string sql = "SELECT ISNULL(MAX(OrderLevel), 0) FROM dbo.Menu";
            using var conn = GetConnection();
            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);

            using var cmd = CreateCommand(sql, conn);
            var maxVal = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(maxVal ?? 0);
        }

        public async Task<(bool Success, string Message)> ChangeOrderLevelAsync(int id, int delta)
        {
            if (delta != 1 && delta != -1)
            {
                return (false, "Invalid order level step.");
            }

            using var conn = GetConnection();
            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);

            using var transaction = conn.BeginTransaction();
            try
            {
                int currentOrderLevel;
                using (var curCmd = conn.CreateCommand())
                {
                    curCmd.Transaction = transaction;
                    curCmd.CommandText = "SELECT OrderLevel FROM dbo.Menu WHERE Id = @Id";
                    curCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    var res = await curCmd.ExecuteScalarAsync();
                    if (res == null || res == DBNull.Value)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Menu not found.");
                    }
                    currentOrderLevel = Convert.ToInt32(res);
                }

                int maxOrderLevel;
                using (var maxCmd = conn.CreateCommand())
                {
                    maxCmd.Transaction = transaction;
                    maxCmd.CommandText = "SELECT ISNULL(MAX(OrderLevel), 1) FROM dbo.Menu";
                    maxOrderLevel = Convert.ToInt32(await maxCmd.ExecuteScalarAsync() ?? 1);
                }

                int targetOrderLevel = currentOrderLevel + delta;
                if (targetOrderLevel < 1)
                {
                    await transaction.RollbackAsync();
                    return (false, "Minimum Order Level is 1.");
                }

                if (targetOrderLevel > maxOrderLevel)
                {
                    await transaction.RollbackAsync();
                    return (false, $"Maximum Order Level is {maxOrderLevel}.");
                }

                int? otherMenuId = null;
                using (var findCmd = conn.CreateCommand())
                {
                    findCmd.Transaction = transaction;
                    findCmd.CommandText = "SELECT TOP 1 Id FROM dbo.Menu WHERE OrderLevel = @TargetOrderLevel AND Id <> @Id";
                    findCmd.Parameters.Add("@TargetOrderLevel", SqlDbType.Int).Value = targetOrderLevel;
                    findCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    var otherRes = await findCmd.ExecuteScalarAsync();
                    if (otherRes != null && otherRes != DBNull.Value)
                    {
                        otherMenuId = Convert.ToInt32(otherRes);
                    }
                }

                if (otherMenuId.HasValue)
                {
                    using var swapCmd = conn.CreateCommand();
                    swapCmd.Transaction = transaction;
                    swapCmd.CommandText = "UPDATE dbo.Menu SET OrderLevel = @NewOrder WHERE Id = @OtherId";
                    swapCmd.Parameters.Add("@NewOrder", SqlDbType.Int).Value = currentOrderLevel;
                    swapCmd.Parameters.Add("@OtherId", SqlDbType.Int).Value = otherMenuId.Value;
                    await swapCmd.ExecuteNonQueryAsync();
                }

                using (var updCmd = conn.CreateCommand())
                {
                    updCmd.Transaction = transaction;
                    updCmd.CommandText = "UPDATE dbo.Menu SET OrderLevel = @TargetOrderLevel WHERE Id = @Id";
                    updCmd.Parameters.Add("@TargetOrderLevel", SqlDbType.Int).Value = targetOrderLevel;
                    updCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    await updCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return (true, $"Order Level updated to {targetOrderLevel}.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, ex.Message);
            }
        }

        public async Task<(bool Success, string Message)> MoveOrderLevelAsync(int id, int targetOrderLevel)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            await EnsureOrderLevelColumnAsync(conn);

            using var transaction = conn.BeginTransaction();
            try
            {
                int currentOrderLevel;
                using (var curCmd = conn.CreateCommand())
                {
                    curCmd.Transaction = transaction;
                    curCmd.CommandText = "SELECT OrderLevel FROM dbo.Menu WHERE Id = @Id";
                    curCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    var res = await curCmd.ExecuteScalarAsync();
                    if (res == null || res == DBNull.Value)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Menu not found.");
                    }
                    currentOrderLevel = Convert.ToInt32(res);
                }

                int maxOrderLevel;
                using (var maxCmd = conn.CreateCommand())
                {
                    maxCmd.Transaction = transaction;
                    maxCmd.CommandText = "SELECT ISNULL(MAX(OrderLevel), 1) FROM dbo.Menu";
                    maxOrderLevel = Convert.ToInt32(await maxCmd.ExecuteScalarAsync() ?? 1);
                }

                if (targetOrderLevel < 1) targetOrderLevel = 1;
                if (targetOrderLevel > maxOrderLevel) targetOrderLevel = maxOrderLevel;

                if (targetOrderLevel == currentOrderLevel)
                {
                    await transaction.CommitAsync();
                    return (true, "Order Level unchanged.");
                }

                if (targetOrderLevel > currentOrderLevel)
                {
                    using var shiftDownCmd = conn.CreateCommand();
                    shiftDownCmd.Transaction = transaction;
                    shiftDownCmd.CommandText = @"
                        UPDATE dbo.Menu
                        SET OrderLevel = OrderLevel - 1
                        WHERE OrderLevel > @Current AND OrderLevel <= @Target AND Id <> @Id";
                    shiftDownCmd.Parameters.Add("@Current", SqlDbType.Int).Value = currentOrderLevel;
                    shiftDownCmd.Parameters.Add("@Target", SqlDbType.Int).Value = targetOrderLevel;
                    shiftDownCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    await shiftDownCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    using var shiftUpCmd = conn.CreateCommand();
                    shiftUpCmd.Transaction = transaction;
                    shiftUpCmd.CommandText = @"
                        UPDATE dbo.Menu
                        SET OrderLevel = OrderLevel + 1
                        WHERE OrderLevel >= @Target AND OrderLevel < @Current AND Id <> @Id";
                    shiftUpCmd.Parameters.Add("@Target", SqlDbType.Int).Value = targetOrderLevel;
                    shiftUpCmd.Parameters.Add("@Current", SqlDbType.Int).Value = currentOrderLevel;
                    shiftUpCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    await shiftUpCmd.ExecuteNonQueryAsync();
                }

                using (var updCmd = conn.CreateCommand())
                {
                    updCmd.Transaction = transaction;
                    updCmd.CommandText = "UPDATE dbo.Menu SET OrderLevel = @Target WHERE Id = @Id";
                    updCmd.Parameters.Add("@Target", SqlDbType.Int).Value = targetOrderLevel;
                    updCmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                    await updCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return (true, $"Order Level moved to {targetOrderLevel}.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, ex.Message);
            }
        }

        private static async Task EnsureOrderLevelColumnAsync(SqlConnection conn)
        {
            const string addColumnSql = @"
                IF COL_LENGTH('dbo.Menu', 'OrderLevel') IS NULL
                BEGIN
                    ALTER TABLE dbo.Menu ADD OrderLevel INT NULL;
                END;";

            using (var addCmd = conn.CreateCommand())
            {
                addCmd.CommandText = addColumnSql;
                await addCmd.ExecuteNonQueryAsync();
            }

            const string backfillSql = @"
                IF EXISTS (SELECT 1 FROM dbo.Menu WHERE OrderLevel IS NULL OR OrderLevel <= 0)
                BEGIN
                    DECLARE @MaxOrder INT = (SELECT ISNULL(MAX(OrderLevel), 0) FROM dbo.Menu WHERE OrderLevel > 0);
                    ;WITH MissingOrder AS (
                        SELECT Id, ROW_NUMBER() OVER (ORDER BY ParentId ASC, DisplayOrder ASC, Id ASC) AS RowNum
                        FROM dbo.Menu
                        WHERE OrderLevel IS NULL OR OrderLevel <= 0
                    )
                    UPDATE M
                    SET M.OrderLevel = @MaxOrder + O.RowNum
                    FROM dbo.Menu M
                    INNER JOIN MissingOrder O ON M.Id = O.Id;
                END;";

            using (var backfillCmd = conn.CreateCommand())
            {
                backfillCmd.CommandText = backfillSql;
                await backfillCmd.ExecuteNonQueryAsync();
            }
        }

        private static void AddMenuParameters(SqlCommand cmd, Menu model)
        {
            cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = model.Name.Trim();
            cmd.Parameters.Add("@Controller", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(model.Controller) ? DBNull.Value : model.Controller.Trim();
            cmd.Parameters.Add("@Action", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(model.Action) ? DBNull.Value : model.Action.Trim();
            cmd.Parameters.Add("@Url", SqlDbType.NVarChar, 250).Value = string.IsNullOrWhiteSpace(model.Url) ? DBNull.Value : model.Url.Trim();
            cmd.Parameters.Add("@IconClass", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(model.IconClass) ? DBNull.Value : model.IconClass.Trim();
            cmd.Parameters.Add("@ParentId", SqlDbType.Int).Value = model.ParentId;
            cmd.Parameters.Add("@SubParentId", SqlDbType.Int).Value = model.SubParentId;
            cmd.Parameters.Add("@SubChildId", SqlDbType.Int).Value = model.SubChildId;
            cmd.Parameters.Add("@DisplayOrder", SqlDbType.Int).Value = model.DisplayOrder;
            cmd.Parameters.Add("@Module", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(model.Module) ? DBNull.Value : model.Module.Trim();
            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value = model.IsActive;
            cmd.Parameters.Add("@OrderLevel", SqlDbType.Int).Value = model.OrderLevel;
        }

        private async Task SeedAllMenusInternalAsync(SqlConnection conn)
        {
            using var transaction = conn.BeginTransaction();
            try
            {
                const string clearSql = @"
                    DELETE FROM dbo.Menu;
                    DBCC CHECKIDENT ('dbo.Menu', RESEED, 0);";

                using (var clearCmd = conn.CreateCommand())
                {
                    clearCmd.Transaction = transaction;
                    clearCmd.CommandText = clearSql;
                    await clearCmd.ExecuteNonQueryAsync();
                }

                // Insert Level 1 Parents
                const string insertParentSql = @"
                    INSERT INTO dbo.Menu (Name, Controller, Action, Url, IconClass, ParentId, SubParentId, SubChildId, DisplayOrder, Module, IsActive, CreatedAt)
                    OUTPUT INSERTED.Id
                    VALUES (@Name, @Controller, @Action, @Url, @IconClass, @ParentId, 0, 0, @DisplayOrder, @Module, 1, SYSDATETIME());";

                int dashboardId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Dashboard");
                    cmd.Parameters.AddWithValue("@Controller", "Home");
                    cmd.Parameters.AddWithValue("@Action", "Index");
                    cmd.Parameters.AddWithValue("@Url", "/Home/Index");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-tachometer-alt");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 1);
                    cmd.Parameters.AddWithValue("@Module", "Core");
                    dashboardId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int masterSetupId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Master Setup");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-boxes");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 2);
                    cmd.Parameters.AddWithValue("@Module", "Setup");
                    masterSetupId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int stakeholdersId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Stakeholders");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-users");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 3);
                    cmd.Parameters.AddWithValue("@Module", "Stakeholders");
                    stakeholdersId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int salesId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Sales & Distribution");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-shopping-cart");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 4);
                    cmd.Parameters.AddWithValue("@Module", "Sales");
                    salesId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int purchaseId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Procurement & Purchase");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-truck-loading");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 5);
                    cmd.Parameters.AddWithValue("@Module", "Purchase");
                    purchaseId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int productionId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Production & Loss");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-industry");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 6);
                    cmd.Parameters.AddWithValue("@Module", "Production");
                    productionId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int financialsId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Financials & Collections");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-wallet");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 7);
                    cmd.Parameters.AddWithValue("@Module", "Financials");
                    financialsId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                int adminId;
                using (var cmd = conn.CreateCommand())
                {
                    cmd.Transaction = transaction;
                    cmd.CommandText = insertParentSql;
                    cmd.Parameters.AddWithValue("@Name", "Administration");
                    cmd.Parameters.AddWithValue("@Controller", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Action", DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", "#");
                    cmd.Parameters.AddWithValue("@IconClass", "fas fa-cogs");
                    cmd.Parameters.AddWithValue("@ParentId", 0);
                    cmd.Parameters.AddWithValue("@DisplayOrder", 8);
                    cmd.Parameters.AddWithValue("@Module", "Admin");
                    adminId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                // Insert Children
                const string insertChildSql = @"
                    INSERT INTO dbo.Menu (Name, Controller, Action, Url, IconClass, ParentId, SubParentId, SubChildId, DisplayOrder, Module, IsActive, CreatedAt)
                    VALUES (@Name, @Controller, @Action, @Url, @IconClass, @ParentId, 0, 0, @DisplayOrder, @Module, 1, SYSDATETIME());";

                var children = new List<(string Name, string Controller, string Action, string Url, string IconClass, int ParentId, int DisplayOrder, string Module)>
                {
                    // 1. Master Setup
                    ("Product Category", "ProductCategory", "Index", "/ProductCategory/Index", "fas fa-tags", masterSetupId, 1, "Setup"),
                    ("Product Name", "ProductName", "Index", "/ProductName/Index", "fas fa-cube", masterSetupId, 2, "Setup"),
                    ("Product Definition", "ProductSetup", "Index", "/ProductSetup/Index", "fas fa-box-open", masterSetupId, 3, "Setup"),
                    ("Price Setup", "PriceSetup", "Index", "/PriceSetup/Index", "fas fa-money-bill-wave", masterSetupId, 4, "Setup"),
                    ("Product Color", "ProductColor", "Index", "/ProductColor/Index", "fas fa-palette", masterSetupId, 5, "Setup"),
                    ("Product Size", "ProductSize", "Index", "/ProductSize/Index", "fas fa-ruler-combined", masterSetupId, 6, "Setup"),
                    ("Product Grade", "ProductGrade", "Index", "/ProductGrade/Index", "fas fa-star", masterSetupId, 7, "Setup"),

                    // 2. Stakeholders
                    ("Customer / Dealer", "Customer", "Index", "/Customer/Index", "fas fa-user-tie", stakeholdersId, 1, "Stakeholders"),
                    ("Supplier Master", "Supplier", "Index", "/Supplier/Index", "fas fa-building", stakeholdersId, 2, "Stakeholders"),

                    // 3. Sales & Distribution
                    ("Customer Order", "CustomerOrder", "Index", "/CustomerOrder/Index", "fas fa-file-invoice", salesId, 1, "Sales"),
                    ("Delivery Challan", "CustomerDelivery", "Index", "/CustomerDelivery/Index", "fas fa-truck", salesId, 2, "Sales"),
                    ("Sales Return", "CustomerReturn", "Index", "/CustomerReturn/Index", "fas fa-undo-alt", salesId, 3, "Sales"),
                    ("Sample Delivery", "SampleDelivery", "Index", "/SampleDelivery/Index", "fas fa-gift", salesId, 4, "Sales"),

                    // 4. Procurement & Purchase
                    ("Purchase Order", "PurchaseOrder", "Index", "/PurchaseOrder/Index", "fas fa-clipboard-list", purchaseId, 1, "Purchase"),
                    ("Purchase Receipt (MRR)", "PurchaseReceipt", "Index", "/PurchaseReceipt/Index", "fas fa-warehouse", purchaseId, 2, "Purchase"),
                    ("Purchase Return", "PurchaseReturn", "Index", "/PurchaseReturn/Index", "fas fa-truck-loading", purchaseId, 3, "Purchase"),

                    // 5. Production & Loss
                    ("Production Entry", "Production", "Index", "/Production/Index", "fas fa-cogs", productionId, 1, "Production"),
                    ("Damage & Missing", "ProductDamage", "Index", "/ProductDamage/Index", "fas fa-exclamation-triangle", productionId, 2, "Production"),

                    // 6. Financials & Collections
                    ("Dealer Collection", "CustomerDeposit", "Index", "/CustomerDeposit/Index", "fas fa-money-check-alt", financialsId, 1, "Financials"),
                    ("Dealer Commission", "CustomerCommission", "Index", "/CustomerCommission/Index", "fas fa-percentage", financialsId, 2, "Financials"),
                    ("Dealer Opening Balance", "CustomerOpeningBalance", "Index", "/CustomerOpeningBalance/Index", "fas fa-book-open", financialsId, 3, "Financials"),
                    ("Supplier Payment", "SupplierDeposit", "Index", "/SupplierDeposit/Index", "fas fa-hand-holding-usd", financialsId, 4, "Financials"),
                    ("Supplier Rebate", "SupplierCommission", "Index", "/SupplierCommission/Index", "fas fa-tag", financialsId, 5, "Financials"),
                    ("Supplier Opening Balance", "SupplierOpeningBalance", "Index", "/SupplierOpeningBalance/Index", "fas fa-book", financialsId, 6, "Financials"),

                    // 7. Administration
                    ("User Management", "User", "Index", "/User/Index", "fas fa-users-cog", adminId, 1, "Admin"),
                    ("Role Management", "Role", "Index", "/Role/Index", "fas fa-user-shield", adminId, 2, "Admin"),
                    ("Role Menu Permission", "RoleMenu", "Index", "/RoleMenu/Index", "fas fa-shield-alt", adminId, 3, "Admin"),
                    ("Live Active Users", "UserMonitoring", "LiveUsers", "/UserMonitoring/LiveUsers", "fas fa-signal", adminId, 4, "Admin"),
                    ("Login History", "UserMonitoring", "LoginHistory", "/UserMonitoring/LoginHistory", "fas fa-history", adminId, 5, "Admin"),
                    ("User Activity Logs", "UserMonitoring", "ActivityLogs", "/UserMonitoring/ActivityLogs", "fas fa-clipboard-check", adminId, 6, "Admin"),
                    ("User Stay Time", "UserMonitoring", "StayTime", "/UserMonitoring/StayTime", "fas fa-clock", adminId, 7, "Admin")
                };

                foreach (var child in children)
                {
                    using var cCmd = conn.CreateCommand();
                    cCmd.Transaction = transaction;
                    cCmd.CommandText = insertChildSql;
                    cCmd.Parameters.AddWithValue("@Name", child.Name);
                    cCmd.Parameters.AddWithValue("@Controller", child.Controller);
                    cCmd.Parameters.AddWithValue("@Action", child.Action);
                    cCmd.Parameters.AddWithValue("@Url", child.Url);
                    cCmd.Parameters.AddWithValue("@IconClass", child.IconClass);
                    cCmd.Parameters.AddWithValue("@ParentId", child.ParentId);
                    cCmd.Parameters.AddWithValue("@DisplayOrder", child.DisplayOrder);
                    cCmd.Parameters.AddWithValue("@Module", child.Module);
                    await cCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static async Task EnsureMonitoringMenusExistAsync(SqlConnection conn)
        {
            const string findAdminSql = "SELECT TOP 1 Id FROM dbo.Menu WHERE ParentId = 0 AND (Name = 'Administration' OR Module = 'Admin')";
            int adminId;
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = findAdminSql;
                var res = await cmd.ExecuteScalarAsync();
                if (res == null || res == DBNull.Value) return;
                adminId = Convert.ToInt32(res);
            }

            var monitoringMenus = new (string Name, string Controller, string Action, string Url, string IconClass, int DisplayOrder)[]
            {
                ("Live Active Users", "UserMonitoring", "LiveUsers", "/UserMonitoring/LiveUsers", "fas fa-signal", 4),
                ("Login History", "UserMonitoring", "LoginHistory", "/UserMonitoring/LoginHistory", "fas fa-history", 5),
                ("User Activity Logs", "UserMonitoring", "ActivityLogs", "/UserMonitoring/ActivityLogs", "fas fa-clipboard-check", 6),
                ("User Stay Time", "UserMonitoring", "StayTime", "/UserMonitoring/StayTime", "fas fa-clock", 7),
                ("Menu Setup", "Menu", "Index", "/Menu/Index", "fas fa-bars", 8)
            };

            const string existsSql = "SELECT COUNT(1) FROM dbo.Menu WHERE Controller = @Controller AND Action = @Action";
            const string insertSql = @"
                INSERT INTO dbo.Menu (Name, Controller, Action, Url, IconClass, ParentId, SubParentId, SubChildId, DisplayOrder, Module, IsActive, CreatedAt, OrderLevel)
                VALUES (@Name, @Controller, @Action, @Url, @IconClass, @ParentId, 0, 0, @DisplayOrder, 'Admin', 1, SYSDATETIME(), (SELECT ISNULL(MAX(OrderLevel), 0) + 1 FROM dbo.Menu));";

            foreach (var m in monitoringMenus)
            {
                using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = existsSql;
                checkCmd.Parameters.AddWithValue("@Controller", m.Controller);
                checkCmd.Parameters.AddWithValue("@Action", m.Action);
                int exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync() ?? 0);
                if (exists == 0)
                {
                    using var insCmd = conn.CreateCommand();
                    insCmd.CommandText = insertSql;
                    insCmd.Parameters.AddWithValue("@Name", m.Name);
                    insCmd.Parameters.AddWithValue("@Controller", m.Controller);
                    insCmd.Parameters.AddWithValue("@Action", m.Action);
                    insCmd.Parameters.AddWithValue("@Url", m.Url);
                    insCmd.Parameters.AddWithValue("@IconClass", m.IconClass);
                    insCmd.Parameters.AddWithValue("@ParentId", adminId);
                    insCmd.Parameters.AddWithValue("@DisplayOrder", m.DisplayOrder);
                    await insCmd.ExecuteNonQueryAsync();
                }
            }
        }

        private static Menu MapMenu(SqlDataReader reader)
        {
            return new Menu
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Controller = reader.IsDBNull(reader.GetOrdinal("Controller")) ? null : reader.GetString(reader.GetOrdinal("Controller")),
                Action = reader.IsDBNull(reader.GetOrdinal("Action")) ? null : reader.GetString(reader.GetOrdinal("Action")),
                Url = reader.IsDBNull(reader.GetOrdinal("Url")) ? null : reader.GetString(reader.GetOrdinal("Url")),
                IconClass = reader.IsDBNull(reader.GetOrdinal("IconClass")) ? null : reader.GetString(reader.GetOrdinal("IconClass")),
                ParentId = reader.GetInt32(reader.GetOrdinal("ParentId")),
                SubParentId = reader.GetInt32(reader.GetOrdinal("SubParentId")),
                SubChildId = reader.GetInt32(reader.GetOrdinal("SubChildId")),
                DisplayOrder = reader.GetInt32(reader.GetOrdinal("DisplayOrder")),
                Module = reader.IsDBNull(reader.GetOrdinal("Module")) ? null : reader.GetString(reader.GetOrdinal("Module")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                OrderLevel = reader.IsDBNull(reader.GetOrdinal("OrderLevel")) ? 0 : reader.GetInt32(reader.GetOrdinal("OrderLevel")),
                TotalChild = reader.GetInt32(reader.GetOrdinal("TotalChild")),
                TotalSubChild = reader.GetInt32(reader.GetOrdinal("TotalSubChild"))
            };
        }
    }
}
