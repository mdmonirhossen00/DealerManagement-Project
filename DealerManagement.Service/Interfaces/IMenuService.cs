using System.Collections.Generic;
using System.Threading.Tasks;
using DealerManagement.Model.Common;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;

namespace DealerManagement.Service.Interfaces
{
    public interface IMenuService
    {
        Task<ResultModel<List<Menu>>> GetActiveMenusAsync();
        Task<ResultModel<List<Menu>>> GetAllAsync();
        Task<ResultModel<List<Menu>>> GetAuthorizedMenusForUserAsync(int userId);
        Task<(List<Menu> Items, int TotalCount)> GetGridDataAsync(GridOptions options);
        Task<Menu?> GetByIdAsync(int id);
        Task<int> GetMaxOrderLevelAsync();
        Task<ResultModel<Menu>> InsertAsync(Menu model);
        Task<ResultModel<Menu>> UpdateAsync(Menu model);
        Task<ResultModel<bool>> DeleteAsync(int id);
        Task<ResultModel<bool>> ChangeOrderLevelAsync(int id, int delta);
        Task<ResultModel<bool>> MoveOrderLevelAsync(int id, int targetOrderLevel);
    }
}

