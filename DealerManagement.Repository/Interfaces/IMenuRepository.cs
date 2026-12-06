using System.Collections.Generic;
using System.Threading.Tasks;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;

namespace DealerManagement.Repository.Interfaces
{
    public interface IMenuRepository
    {
        Task<List<Menu>> GetActiveMenusAsync();
        Task<List<Menu>> GetAllAsync();
        Task<Menu?> GetByIdAsync(int id);
        Task<(List<Menu> Items, int TotalCount)> GetGridDataAsync(GridOptions options);
        Task<int> InsertAsync(Menu model);
        Task<bool> UpdateAsync(Menu model);
        Task<bool> DeleteAsync(int id);
        Task<bool> ExistsDuplicateMenuAsync(string name, string? controller, string? action, int parentId, int excludeId = 0);
        Task<bool> ExistsOrderLevelAsync(int orderLevel, int excludeId = 0);
        Task<int> GetMaxOrderLevelAsync();
        Task<(bool Success, string Message)> ChangeOrderLevelAsync(int id, int delta);
        Task<(bool Success, string Message)> MoveOrderLevelAsync(int id, int targetOrderLevel);
    }
}

