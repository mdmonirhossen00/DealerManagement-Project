using System;
using System.Threading.Tasks;
using DealerManagement.Model.Common;
using DealerManagement.Model.ViewModels;
using DealerManagement.Repository.Interfaces;
using DealerManagement.Service.Interfaces;

namespace DealerManagement.Service.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly IDashboardRepository _dashboardRepository;

        public DashboardService(IDashboardRepository dashboardRepository)
        {
            _dashboardRepository = dashboardRepository;
        }

        public async Task<ResultModel<DashboardSummaryVM>> GetDashboardSummaryAsync(DateTime? fromDate, DateTime? toDate, int? year, int? month)
        {
            try
            {
                int effectiveYear = year ?? DateTime.Today.Year;
                if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
                {
                    return new ResultModel<DashboardSummaryVM>
                    {
                        Status = Status.Fail,
                        Message = "From Date cannot be later than To Date."
                    };
                }

                var data = await _dashboardRepository.GetDashboardSummaryAsync(fromDate, toDate, effectiveYear, month);
                return new ResultModel<DashboardSummaryVM>
                {
                    Status = Status.Success,
                    Message = "Dashboard data loaded successfully.",
                    Data = data
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<DashboardSummaryVM>
                {
                    Status = Status.Fail,
                    Message = "Failed to load dashboard statistics.",
                    Exception = ex
                };
            }
        }
    }
}
