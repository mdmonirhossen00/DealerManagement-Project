using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using DealerManagement.Model.ViewModels;
using DealerManagement.Repository.Base;
using DealerManagement.Repository.Interfaces;

namespace DealerManagement.Repository.Repositories
{
    public class DashboardRepository : BaseRepository, IDashboardRepository
    {
        public DashboardRepository(IConfiguration configuration) : base(configuration)
        {
        }

        public async Task<DashboardSummaryVM> GetDashboardSummaryAsync(DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            var summary = new DashboardSummaryVM
            {
                FromDate = fromDate,
                ToDate = toDate,
                Year = year,
                Month = month
            };

            using var conn = GetConnection();
            await conn.OpenAsync();

            // 1. Master Counts
            const string masterSql = @"
                SELECT
                    (SELECT COUNT(1) FROM dbo.Customer WHERE IsActive = 1) AS ActiveCustomers,
                    (SELECT COUNT(1) FROM dbo.Supplier WHERE IsActive = 1) AS ActiveSuppliers,
                    (SELECT COUNT(1) FROM dbo.ProductSetup WHERE IsActive = 1) AS ActiveProducts,
                    (SELECT COUNT(1) FROM dbo.Users WHERE IsActive = 1) AS ActiveUsers";

            using (var cmd = CreateCommand(masterSql, conn))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    summary.ActiveCustomers = reader.GetInt32(0);
                    summary.ActiveSuppliers = reader.GetInt32(1);
                    summary.ActiveProducts = reader.GetInt32(2);
                    summary.ActiveUsers = reader.GetInt32(3);
                }
            }

            // 2. Module Statistics (Filtered by FromDate/ToDate or Year/Month)
            summary.CustomerOrders = await GetMasterDetailStatAsync(
                conn,
                "dbo.CustomerOrderMaster", "CustomerOrderID", "OrderDate", "Status",
                "dbo.CustomerOrderDetails", "CustomerOrderID", "LineTotal", "Quantity",
                fromDate, toDate, year, month);

            summary.CustomerDeliveries = await GetMasterDetailStatAsync(
                conn,
                "dbo.CustomerDeliveryMaster", "CustomerDeliveryID", "DeliveryDate", "Status",
                "dbo.CustomerDeliveryDetails", "CustomerDeliveryID", "Quantity * UnitPrice", "Quantity",
                fromDate, toDate, year, month);

            summary.CustomerReturns = await GetMasterDetailStatAsync(
                conn,
                "dbo.CustomerReturnMaster", "CustomerReturnID", "ReturnDate", "Status",
                "dbo.CustomerReturnDetails", "CustomerReturnID", "Quantity * UnitPrice", "Quantity",
                fromDate, toDate, year, month);

            summary.PurchaseOrders = await GetMasterDetailStatAsync(
                conn,
                "dbo.PurchaseOrderMaster", "PurchaseOrderID", "OrderDate", "Status",
                "dbo.PurchaseOrderDetails", "PurchaseOrderID", "LineTotal", "Quantity",
                fromDate, toDate, year, month);

            summary.PurchaseReceipts = await GetMasterDetailStatAsync(
                conn,
                "dbo.PurchaseReceiptMaster", "PurchaseReceiptID", "ReceiptDate", "Status",
                "dbo.PurchaseReceiptDetails", "PurchaseReceiptID", "Quantity * UnitCost", "Quantity",
                fromDate, toDate, year, month);

            summary.PurchaseReturns = await GetMasterDetailStatAsync(
                conn,
                "dbo.PurchaseReturnMaster", "PurchaseReturnID", "ReturnDate", "Status",
                "dbo.PurchaseReturnDetails", "PurchaseReturnID", "Quantity * UnitPrice", "Quantity",
                fromDate, toDate, year, month);

            summary.CustomerDeposits = await GetSingleTableAmountStatAsync(
                conn, "dbo.CustomerDeposit", "DepositDate", "Amount", "Status",
                fromDate, toDate, year, month);

            summary.SupplierDeposits = await GetSingleTableAmountStatAsync(
                conn, "dbo.SupplierDeposit", "DepositDate", "Amount", "Status",
                fromDate, toDate, year, month);

            summary.Productions = await GetMasterDetailStatAsync(
                conn,
                "dbo.ProductionMaster", "ProductionID", "ProductionDate", "Status",
                "dbo.ProductionDetails", "ProductionID", "Quantity * UnitCost", "Quantity",
                fromDate, toDate, year, month);

            summary.ProductDamages = await GetMasterDetailStatAsync(
                conn,
                "dbo.ProductDamageOrBrokenOrMisdingMaster", "ProductDamageMasterID", "ReportDate", "Status",
                "dbo.ProductDamageOrBrokenOrMissingDetails", "ProductDamageMasterID", "EstimatedLoss", "Quantity",
                fromDate, toDate, year, month);

            summary.SampleDeliveries = await GetMasterDetailStatAsync(
                conn,
                "dbo.SampleDeliveryMaster", "SampleDeliveryID", "DeliveryDate", "Status",
                "dbo.SampleDeliveryDetails", "SampleDeliveryID", "Quantity * UnitCost", "Quantity",
                fromDate, toDate, year, month);

            // 3. Monthly Trends for Selected Year
            summary.MonthlyTrends = await GetMonthlyTrendsAsync(conn, year);

            // 4. Customer Order Status Breakdown
            summary.OrderStatusBreakdown = await GetOrderStatusBreakdownAsync(conn, fromDate, toDate, year, month);

            // 5. Top 5 Customers & Top 5 Products
            summary.TopCustomers = await GetTopCustomersAsync(conn, fromDate, toDate, year, month);
            summary.TopProducts = await GetTopProductsAsync(conn, fromDate, toDate, year, month);

            // 6. Recent Transactions
            summary.RecentTransactions = await GetRecentTransactionsAsync(conn);

            return summary;
        }

        private static string BuildDateCondition(string dateCol, DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            if (fromDate.HasValue || toDate.HasValue)
            {
                var parts = new List<string>();
                if (fromDate.HasValue) parts.Add($"m.{dateCol} >= @FromDate");
                if (toDate.HasValue) parts.Add($"m.{dateCol} <= @ToDate");
                return string.Join(" AND ", parts);
            }

            if (month.HasValue && month.Value >= 1 && month.Value <= 12)
            {
                return $"YEAR(m.{dateCol}) = @Year AND MONTH(m.{dateCol}) = @Month";
            }

            return $"YEAR(m.{dateCol}) = @Year";
        }

        private static void AddDateParameters(SqlCommand cmd, DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            if (fromDate.HasValue) cmd.Parameters.Add("@FromDate", SqlDbType.Date).Value = fromDate.Value.Date;
            if (toDate.HasValue) cmd.Parameters.Add("@ToDate", SqlDbType.Date).Value = toDate.Value.Date;
            cmd.Parameters.Add("@Year", SqlDbType.Int).Value = year;
            if (month.HasValue && month.Value >= 1 && month.Value <= 12)
                cmd.Parameters.Add("@Month", SqlDbType.Int).Value = month.Value;
        }

        private async Task<ModuleStatVM> GetMasterDetailStatAsync(
            SqlConnection conn,
            string masterTable, string pkCol, string dateCol, string statusCol,
            string detailTable, string fkCol, string amountExpr, string qtyExpr,
            DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            string filterCond = BuildDateCondition(dateCol, fromDate, toDate, year, month);

            string sql = $@"
                SELECT
                    COUNT(DISTINCT CASE WHEN {filterCond} THEN m.{pkCol} END) AS TotalRecords,
                    ISNULL(SUM(CASE WHEN {filterCond} THEN d.LineAmt ELSE 0 END), 0) AS TotalAmount,
                    ISNULL(SUM(CASE WHEN {filterCond} THEN d.LineQty ELSE 0 END), 0) AS TotalQuantity,
                    COUNT(DISTINCT CASE WHEN CAST(m.{dateCol} AS DATE) = CAST(GETDATE() AS DATE) THEN m.{pkCol} END) AS TodayRecords,
                    ISNULL(SUM(CASE WHEN CAST(m.{dateCol} AS DATE) = CAST(GETDATE() AS DATE) THEN d.LineAmt ELSE 0 END), 0) AS TodayAmount,
                    COUNT(DISTINCT CASE WHEN YEAR(m.{dateCol}) = YEAR(GETDATE()) AND MONTH(m.{dateCol}) = MONTH(GETDATE()) THEN m.{pkCol} END) AS CurrentMonthRecords,
                    ISNULL(SUM(CASE WHEN YEAR(m.{dateCol}) = YEAR(GETDATE()) AND MONTH(m.{dateCol}) = MONTH(GETDATE()) THEN d.LineAmt ELSE 0 END), 0) AS CurrentMonthAmount,
                    COUNT(DISTINCT CASE WHEN {filterCond} AND m.{statusCol} IN ('Draft', 'Pending', 'Submitted') THEN m.{pkCol} END) AS PendingCount,
                    COUNT(DISTINCT CASE WHEN {filterCond} AND m.{statusCol} IN ('Approved', 'Completed', 'Posted', 'Delivered', 'Received') THEN m.{pkCol} END) AS ApprovedCount,
                    COUNT(DISTINCT CASE WHEN {filterCond} AND m.{statusCol} IN ('Cancelled', 'Rejected') THEN m.{pkCol} END) AS CancelledCount
                FROM {masterTable} m
                OUTER APPLY (
                    SELECT ISNULL(SUM({amountExpr}), 0) AS LineAmt, ISNULL(SUM({qtyExpr}), 0) AS LineQty
                    FROM {detailTable} dt
                    WHERE dt.{fkCol} = m.{pkCol}
                ) d";

            using var cmd = CreateCommand(sql, conn);
            AddDateParameters(cmd, fromDate, toDate, year, month);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new ModuleStatVM
                {
                    TotalRecords = reader.GetInt32(0),
                    TotalAmount = reader.GetDecimal(1),
                    TotalQuantity = reader.GetDecimal(2),
                    TodayRecords = reader.GetInt32(3),
                    TodayAmount = reader.GetDecimal(4),
                    CurrentMonthRecords = reader.GetInt32(5),
                    CurrentMonthAmount = reader.GetDecimal(6),
                    PendingCount = reader.GetInt32(7),
                    ApprovedCount = reader.GetInt32(8),
                    CancelledCount = reader.GetInt32(9)
                };
            }

            return new ModuleStatVM();
        }

        private async Task<ModuleStatVM> GetSingleTableAmountStatAsync(
            SqlConnection conn,
            string tableName, string dateCol, string amountCol, string statusCol,
            DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            string filterCond = BuildDateCondition(dateCol, fromDate, toDate, year, month);

            string sql = $@"
                SELECT
                    COUNT(CASE WHEN {filterCond} THEN 1 END) AS TotalRecords,
                    ISNULL(SUM(CASE WHEN {filterCond} THEN m.{amountCol} ELSE 0 END), 0) AS TotalAmount,
                    COUNT(CASE WHEN CAST(m.{dateCol} AS DATE) = CAST(GETDATE() AS DATE) THEN 1 END) AS TodayRecords,
                    ISNULL(SUM(CASE WHEN CAST(m.{dateCol} AS DATE) = CAST(GETDATE() AS DATE) THEN m.{amountCol} ELSE 0 END), 0) AS TodayAmount,
                    COUNT(CASE WHEN YEAR(m.{dateCol}) = YEAR(GETDATE()) AND MONTH(m.{dateCol}) = MONTH(GETDATE()) THEN 1 END) AS CurrentMonthRecords,
                    ISNULL(SUM(CASE WHEN YEAR(m.{dateCol}) = YEAR(GETDATE()) AND MONTH(m.{dateCol}) = MONTH(GETDATE()) THEN m.{amountCol} ELSE 0 END), 0) AS CurrentMonthAmount,
                    COUNT(CASE WHEN {filterCond} AND m.{statusCol} IN ('Draft', 'Pending') THEN 1 END) AS PendingCount,
                    COUNT(CASE WHEN {filterCond} AND m.{statusCol} IN ('Posted', 'Approved', 'Completed') THEN 1 END) AS ApprovedCount,
                    COUNT(CASE WHEN {filterCond} AND m.{statusCol} IN ('Cancelled', 'Rejected') THEN 1 END) AS CancelledCount
                FROM {tableName} m";

            using var cmd = CreateCommand(sql, conn);
            AddDateParameters(cmd, fromDate, toDate, year, month);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new ModuleStatVM
                {
                    TotalRecords = reader.GetInt32(0),
                    TotalAmount = reader.GetDecimal(1),
                    TodayRecords = reader.GetInt32(2),
                    TodayAmount = reader.GetDecimal(3),
                    CurrentMonthRecords = reader.GetInt32(4),
                    CurrentMonthAmount = reader.GetDecimal(5),
                    PendingCount = reader.GetInt32(6),
                    ApprovedCount = reader.GetInt32(7),
                    CancelledCount = reader.GetInt32(8)
                };
            }

            return new ModuleStatVM();
        }

        private async Task<List<MonthlyTrendItem>> GetMonthlyTrendsAsync(SqlConnection conn, int year)
        {
            var dict = new Dictionary<int, MonthlyTrendItem>();
            for (int m = 1; m <= 12; m++)
            {
                dict[m] = new MonthlyTrendItem
                {
                    MonthNumber = m,
                    MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(m)
                };
            }

            const string sql = @"
                SELECT MONTH(com.OrderDate) AS M, ISNULL(SUM(cod.LineTotal), 0) AS Amt
                FROM dbo.CustomerOrderMaster com
                INNER JOIN dbo.CustomerOrderDetails cod ON com.CustomerOrderID = cod.CustomerOrderID
                WHERE YEAR(com.OrderDate) = @Year AND com.Status <> 'Cancelled'
                GROUP BY MONTH(com.OrderDate);

                SELECT MONTH(pom.OrderDate) AS M, ISNULL(SUM(pod.LineTotal), 0) AS Amt
                FROM dbo.PurchaseOrderMaster pom
                INNER JOIN dbo.PurchaseOrderDetails pod ON pom.PurchaseOrderID = pod.PurchaseOrderID
                WHERE YEAR(pom.OrderDate) = @Year AND pom.Status <> 'Cancelled'
                GROUP BY MONTH(pom.OrderDate);

                SELECT MONTH(cd.DepositDate) AS M, ISNULL(SUM(cd.Amount), 0) AS Amt
                FROM dbo.CustomerDeposit cd
                WHERE YEAR(cd.DepositDate) = @Year AND cd.Status <> 'Cancelled'
                GROUP BY MONTH(cd.DepositDate);";

            using var cmd = CreateCommand(sql, conn);
            cmd.Parameters.Add("@Year", SqlDbType.Int).Value = year;

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int m = reader.GetInt32(0);
                if (dict.ContainsKey(m)) dict[m].SalesAmount = reader.GetDecimal(1);
            }

            if (await reader.NextResultAsync())
            {
                while (await reader.ReadAsync())
                {
                    int m = reader.GetInt32(0);
                    if (dict.ContainsKey(m)) dict[m].PurchaseAmount = reader.GetDecimal(1);
                }
            }

            if (await reader.NextResultAsync())
            {
                while (await reader.ReadAsync())
                {
                    int m = reader.GetInt32(0);
                    if (dict.ContainsKey(m)) dict[m].CollectionAmount = reader.GetDecimal(1);
                }
            }

            return new List<MonthlyTrendItem>(dict.Values);
        }

        private async Task<List<StatusCountItem>> GetOrderStatusBreakdownAsync(
            SqlConnection conn, DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            string filterCond = BuildDateCondition("OrderDate", fromDate, toDate, year, month);
            string sql = $@"
                SELECT ISNULL(m.Status, 'Unknown') AS StatusName, COUNT(1) AS Cnt
                FROM dbo.CustomerOrderMaster m
                WHERE {filterCond}
                GROUP BY m.Status
                ORDER BY Cnt DESC";

            var list = new List<StatusCountItem>();
            using var cmd = CreateCommand(sql, conn);
            AddDateParameters(cmd, fromDate, toDate, year, month);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new StatusCountItem
                {
                    Status = reader.GetString(0),
                    Count = reader.GetInt32(1)
                });
            }
            return list;
        }

        private async Task<List<TopEntityItem>> GetTopCustomersAsync(
            SqlConnection conn, DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            string filterCond = BuildDateCondition("OrderDate", fromDate, toDate, year, month);
            string sql = $@"
                SELECT TOP 5 c.CustomerName, COUNT(DISTINCT m.CustomerOrderID) AS OrderCount, ISNULL(SUM(cod.LineTotal), 0) AS TotalAmt
                FROM dbo.CustomerOrderMaster m
                INNER JOIN dbo.Customer c ON m.CustomerID = c.CustomerID
                LEFT JOIN dbo.CustomerOrderDetails cod ON m.CustomerOrderID = cod.CustomerOrderID
                WHERE {filterCond} AND m.Status <> 'Cancelled'
                GROUP BY c.CustomerName
                ORDER BY TotalAmt DESC";

            var list = new List<TopEntityItem>();
            using var cmd = CreateCommand(sql, conn);
            AddDateParameters(cmd, fromDate, toDate, year, month);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new TopEntityItem
                {
                    Name = reader.GetString(0),
                    RecordCount = reader.GetInt32(1),
                    TotalValue = reader.GetDecimal(2)
                });
            }
            return list;
        }

        private async Task<List<TopEntityItem>> GetTopProductsAsync(
            SqlConnection conn, DateTime? fromDate, DateTime? toDate, int year, int? month)
        {
            string filterCond = BuildDateCondition("OrderDate", fromDate, toDate, year, month);
            string sql = $@"
                SELECT TOP 5 (p.ProductCode + ' - ' + pn.ProductName) AS ProductLabel, COUNT(1) AS LineCount, ISNULL(SUM(cod.Quantity), 0) AS TotalQty
                FROM dbo.CustomerOrderDetails cod
                INNER JOIN dbo.CustomerOrderMaster m ON cod.CustomerOrderID = m.CustomerOrderID
                INNER JOIN dbo.ProductSetup p ON cod.ProductID = p.ProductID
                INNER JOIN dbo.ProductName pn ON p.ProductNameID = pn.ProductNameID
                WHERE {filterCond} AND m.Status <> 'Cancelled'
                GROUP BY p.ProductCode, pn.ProductName
                ORDER BY TotalQty DESC";

            var list = new List<TopEntityItem>();
            using var cmd = CreateCommand(sql, conn);
            AddDateParameters(cmd, fromDate, toDate, year, month);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new TopEntityItem
                {
                    Name = reader.GetString(0),
                    RecordCount = reader.GetInt32(1),
                    TotalValue = reader.GetDecimal(2)
                });
            }
            return list;
        }

        private async Task<List<RecentTransactionItem>> GetRecentTransactionsAsync(SqlConnection conn)
        {
            const string sql = @"
                SELECT TOP 10 * FROM (
                    SELECT 'Customer Order' AS Module, com.CustomerOrderNo AS DocNo, c.CustomerName AS PartyName,
                           com.OrderDate AS TxDate,
                           ISNULL((SELECT SUM(LineTotal) FROM dbo.CustomerOrderDetails WHERE CustomerOrderID = com.CustomerOrderID), 0) AS Amt,
                           com.Status, '/CustomerOrder/Report/' + CAST(com.CustomerOrderID AS VARCHAR(20)) AS Url
                    FROM dbo.CustomerOrderMaster com
                    INNER JOIN dbo.Customer c ON com.CustomerID = c.CustomerID

                    UNION ALL

                    SELECT 'Purchase Order' AS Module, pom.PurchaseOrderNo AS DocNo, s.SupplierName AS PartyName,
                           pom.OrderDate AS TxDate,
                           ISNULL((SELECT SUM(LineTotal) FROM dbo.PurchaseOrderDetails WHERE PurchaseOrderID = pom.PurchaseOrderID), 0) AS Amt,
                           pom.Status, '/PurchaseOrder/Report/' + CAST(pom.PurchaseOrderID AS VARCHAR(20)) AS Url
                    FROM dbo.PurchaseOrderMaster pom
                    INNER JOIN dbo.Supplier s ON pom.SupplierID = s.SupplierID

                    UNION ALL

                    SELECT 'Customer Delivery' AS Module, cdm.DeliveryNo AS DocNo, c.CustomerName AS PartyName,
                           cdm.DeliveryDate AS TxDate,
                           ISNULL((SELECT SUM(Quantity * UnitPrice) FROM dbo.CustomerDeliveryDetails WHERE CustomerDeliveryID = cdm.CustomerDeliveryID), 0) AS Amt,
                           cdm.Status, '/CustomerDelivery/Report/' + CAST(cdm.CustomerDeliveryID AS VARCHAR(20)) AS Url
                    FROM dbo.CustomerDeliveryMaster cdm
                    INNER JOIN dbo.Customer c ON cdm.CustomerID = c.CustomerID

                    UNION ALL

                    SELECT 'Customer Deposit' AS Module, cd.DepositNo AS DocNo, c.CustomerName AS PartyName,
                           cd.DepositDate AS TxDate, cd.Amount AS Amt,
                           cd.Status, '/CustomerDeposit/Report/' + CAST(cd.CustomerDepositID AS VARCHAR(20)) AS Url
                    FROM dbo.CustomerDeposit cd
                    INNER JOIN dbo.Customer c ON cd.CustomerID = c.CustomerID
                ) T
                ORDER BY TxDate DESC";

            var list = new List<RecentTransactionItem>();
            using var cmd = CreateCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new RecentTransactionItem
                {
                    Module = reader.GetString(0),
                    DocumentNo = reader.GetString(1),
                    PartyName = reader.GetString(2),
                    TransactionDate = reader.GetDateTime(3),
                    Amount = reader.GetDecimal(4),
                    Status = reader.GetString(5),
                    Url = reader.GetString(6)
                });
            }
            return list;
        }
    }
}
