using System;
using System.Threading.Tasks;
using DealerManagement.Model.ViewModels;

namespace DealerManagement.Repository.Interfaces
{
    public interface IDashboardRepository
    {
        Task<DashboardSummaryVM> GetDashboardSummaryAsync(DateTime? fromDate, DateTime? toDate, int year, int? month);
    }
}
