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
    public class SampleDeliveryService : ISampleDeliveryService
    {
        private readonly ISampleDeliveryRepository _repo;

        public SampleDeliveryService(ISampleDeliveryRepository repo)
        {
            _repo = repo;
        }

        public async Task<SampleDeliveryMaster?> GetByIdWithDetailsAsync(long id)
        {
            return await _repo.GetByIdWithDetailsAsync(id);
        }

        public async Task<(List<SampleDeliveryMaster> Items, int TotalCount)> GetGridDataAsync(GridOptions options)
        {
            return await _repo.GetGridDataAsync(options);
        }

        private static string? ValidateSample(SampleDeliveryMaster master, bool isUpdate)
        {
            if (isUpdate && master.SampleDeliveryID <= 0)
                return "Invalid Sample Delivery ID.";
            if (string.IsNullOrWhiteSpace(master.SampleDeliveryNo))
                return "Sample Delivery Number is required.";
            if (master.DeliveryDate == default)
                return "Delivery Date is required.";
            if (master.DetailsList == null || master.DetailsList.Count == 0)
                return "Please add at least one sample item.";

            var seenProducts = new HashSet<int>();
            foreach (var item in master.DetailsList)
            {
                if (item.ProductID <= 0)
                    return "Valid product is required for each line.";
                if (!seenProducts.Add(item.ProductID))
                    return "Duplicate product lines are not allowed in the same sample delivery.";
                if (item.Quantity <= 0)
                    return "Quantity must be greater than zero.";
                if (item.UnitCost.HasValue && item.UnitCost.Value < 0)
                    return "Unit Cost cannot be negative.";
                if (item.IsReturnable && item.ExpectedReturnDate.HasValue && item.ExpectedReturnDate.Value.Date < master.DeliveryDate.Date)
                    return "Expected Return Date cannot be earlier than Delivery Date.";
            }
            return null;
        }

        public async Task<ResultModel<SampleDeliveryMaster>> InsertAsync(SampleDeliveryMaster master)
        {
            var result = new ResultModel<SampleDeliveryMaster>();
            var err = ValidateSample(master, false);
            if (err != null)
            {
                result.Success = false;
                result.Message = err;
                return result;
            }

            if (await _repo.ExistsByNoAsync(master.SampleDeliveryNo))
            {
                result.Success = false;
                result.Message = $"Sample Delivery No '{master.SampleDeliveryNo}' already exists.";
                return result;
            }

            try
            {
                long newId = await _repo.InsertAsync(master);
                master.SampleDeliveryID = newId;
                result.Success = true;
                result.Message = "Sample Delivery created successfully.";
                result.Data = master;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error saving Sample Delivery: " + ex.Message;
            }

            return result;
        }

        public async Task<ResultModel<SampleDeliveryMaster>> UpdateAsync(SampleDeliveryMaster master)
        {
            var result = new ResultModel<SampleDeliveryMaster>();
            var err = ValidateSample(master, true);
            if (err != null)
            {
                result.Success = false;
                result.Message = err;
                return result;
            }

            if (await _repo.ExistsByNoAsync(master.SampleDeliveryNo, master.SampleDeliveryID))
            {
                result.Success = false;
                result.Message = $"Sample Delivery No '{master.SampleDeliveryNo}' already exists.";
                return result;
            }

            try
            {
                bool updated = await _repo.UpdateAsync(master);
                result.Success = updated;
                result.Message = updated ? "Sample Delivery updated successfully." : "Sample Delivery not found.";
                result.Data = master;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error updating Sample Delivery: " + ex.Message;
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
                result.Message = deleted ? "Sample Delivery deleted successfully." : "Sample Delivery not found.";
                result.Data = deleted;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error deleting Sample Delivery: " + ex.Message;
                result.Data = false;
            }
            return result;
        }
    }
}

