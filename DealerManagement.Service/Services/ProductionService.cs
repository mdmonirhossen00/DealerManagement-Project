using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DealerManagement.Model.Common;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Repository.Interfaces;
using DealerManagement.Service.Interfaces;

namespace DealerManagement.Service.Services
{
    public class ProductionService : IProductionService
    {
        private readonly IProductionRepository _repo;

        public ProductionService(IProductionRepository repo)
        {
            _repo = repo;
        }

        public async Task<ProductionMaster?> GetByIdWithDetailsAsync(long id)
        {
            return await _repo.GetByIdWithDetailsAsync(id);
        }

        public async Task<(List<ProductionMaster> Items, int TotalCount)> GetGridDataAsync(GridOptions options)
        {
            return await _repo.GetGridDataAsync(options);
        }

        private static string? ValidateProduction(ProductionMaster master, bool isUpdate)
        {
            if (isUpdate && master.ProductionID <= 0)
                return "Invalid Production ID.";
            if (string.IsNullOrWhiteSpace(master.ProductionNo))
                return "Production Number is required.";
            if (master.ProductionDate == default)
                return "Production Date is required.";
            if (master.DetailsList == null || master.DetailsList.Count == 0)
                return "Please add at least one produced product item.";

            var seenProducts = new HashSet<int>();
            foreach (var item in master.DetailsList)
            {
                if (item.ProductID <= 0)
                    return "Valid product is required for each line.";
                if (!seenProducts.Add(item.ProductID))
                    return "Duplicate product lines are not allowed in the same production batch.";
                if (item.Quantity <= 0)
                    return "Quantity must be greater than zero.";
                if (item.UnitCost.HasValue && item.UnitCost.Value < 0)
                    return "Unit Cost cannot be negative.";
            }
            return null;
        }

        public async Task<ResultModel<ProductionMaster>> InsertAsync(ProductionMaster master)
        {
            var result = new ResultModel<ProductionMaster>();
            var err = ValidateProduction(master, false);
            if (err != null)
            {
                result.Success = false;
                result.Message = err;
                return result;
            }

            if (await _repo.ExistsByNoAsync(master.ProductionNo))
            {
                result.Success = false;
                result.Message = $"Production No '{master.ProductionNo}' already exists.";
                return result;
            }

            try
            {
                long newId = await _repo.InsertAsync(master);
                master.ProductionID = newId;
                result.Success = true;
                result.Message = "Production record created successfully.";
                result.Data = master;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error saving production: " + ex.Message;
            }

            return result;
        }

        public async Task<ResultModel<ProductionMaster>> UpdateAsync(ProductionMaster master)
        {
            var result = new ResultModel<ProductionMaster>();
            var err = ValidateProduction(master, true);
            if (err != null)
            {
                result.Success = false;
                result.Message = err;
                return result;
            }

            if (await _repo.ExistsByNoAsync(master.ProductionNo, master.ProductionID))
            {
                result.Success = false;
                result.Message = $"Production No '{master.ProductionNo}' already exists.";
                return result;
            }

            try
            {
                bool updated = await _repo.UpdateAsync(master);
                result.Success = updated;
                result.Message = updated ? "Production record updated successfully." : "Production record not found.";
                result.Data = master;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error updating production: " + ex.Message;
            }

            return result;
        }

        public async Task<ResultModel<bool>> DeleteAsync(long id)
        {
            var result = new ResultModel<bool>();
            try
            {
                bool deleted = await _repo.DeleteAsync(id);
                result.Success = deleted;
                result.Message = deleted ? "Production record deleted successfully." : "Production record not found.";
                result.Data = deleted;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error deleting production: " + ex.Message;
                result.Data = false;
            }
            return result;
        }
    }
}

