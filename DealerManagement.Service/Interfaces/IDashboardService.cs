using System;
using System.Threading.Tasks;
using DealerManagement.Model.Common;
using DealerManagement.Model.ViewModels;

namespace DealerManagement.Service.Interfaces
{
    public interface IDashboardService
    {
        Task<ResultModel<DashboardSummaryVM>> GetDashboardSummaryAsync(DateTime? fromDate, DateTime? toDate, int? year, int? month);
    }
}
