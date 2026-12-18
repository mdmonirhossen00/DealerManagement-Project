using System;
using System.Collections.Generic;

namespace DealerManagement.Model.ViewModels
{
    public class DashboardSummaryVM
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Year { get; set; }
        public int? Month { get; set; }

        // Master Counts
        public int ActiveCustomers { get; set; }
        public int ActiveSuppliers { get; set; }
        public int ActiveProducts { get; set; }
        public int ActiveUsers { get; set; }

        // Sales / Customer Orders
        public ModuleStatVM CustomerOrders { get; set; } = new();
        // Customer Deliveries
        public ModuleStatVM CustomerDeliveries { get; set; } = new();
        // Customer Returns
        public ModuleStatVM CustomerReturns { get; set; } = new();
        // Purchase Orders
        public ModuleStatVM PurchaseOrders { get; set; } = new();
        // Purchase Receipts
        public ModuleStatVM PurchaseReceipts { get; set; } = new();
        // Purchase Returns
        public ModuleStatVM PurchaseReturns { get; set; } = new();
        // Customer Deposits (Collections)
        public ModuleStatVM CustomerDeposits { get; set; } = new();
        // Supplier Deposits (Payments)
        public ModuleStatVM SupplierDeposits { get; set; } = new();
        // Production
        public ModuleStatVM Productions { get; set; } = new();
        // Product Damage
        public ModuleStatVM ProductDamages { get; set; } = new();
        // Sample Delivery
        public ModuleStatVM SampleDeliveries { get; set; } = new();

        // Charts & Tables
        public List<MonthlyTrendItem> MonthlyTrends { get; set; } = new();
        public List<StatusCountItem> OrderStatusBreakdown { get; set; } = new();
        public List<TopEntityItem> TopCustomers { get; set; } = new();
        public List<TopEntityItem> TopProducts { get; set; } = new();
        public List<RecentTransactionItem> RecentTransactions { get; set; } = new();
    }

    public class ModuleStatVM
    {
        public int TotalRecords { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal TotalQuantity { get; set; }
        public int TodayRecords { get; set; }
        public decimal TodayAmount { get; set; }
        public int CurrentMonthRecords { get; set; }
        public decimal CurrentMonthAmount { get; set; }
        public int PendingCount { get; set; }
        public int ApprovedCount { get; set; }
        public int CancelledCount { get; set; }
    }

    public class MonthlyTrendItem
    {
        public int MonthNumber { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public decimal SalesAmount { get; set; }
        public decimal PurchaseAmount { get; set; }
        public decimal CollectionAmount { get; set; }
    }

    public class StatusCountItem
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class TopEntityItem
    {
        public string Name { get; set; } = string.Empty;
        public int RecordCount { get; set; }
        public decimal TotalValue { get; set; }
    }

    public class RecentTransactionItem
    {
        public string Module { get; set; } = string.Empty;
        public string DocumentNo { get; set; } = string.Empty;
        public string PartyName { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }
}
