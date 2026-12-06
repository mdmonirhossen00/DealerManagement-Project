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
    public class CustomerReturnService : ICustomerReturnService
    {
        private readonly ICustomerReturnRepository _repo;

        public CustomerReturnService(ICustomerReturnRepository repo)
        {
            _repo = repo;
        }

        public async Task<CustomerReturnMaster?> GetByIdWithDetailsAsync(long id)
        {
            return await _repo.GetByIdWithDetailsAsync(id);
        }

        public async Task<(List<CustomerReturnMaster> Items, int TotalCount)> GetGridDataAsync(GridOptions options)
        {
            return await _repo.GetGridDataAsync(options);
        }

        private static string? ValidateReturn(CustomerReturnMaster master, bool isUpdate)
        {
            if (isUpdate && master.CustomerReturnID <= 0)
                return "Invalid Sales Return ID.";
            if (string.IsNullOrWhiteSpace(master.CustomerReturnNo))
                return "Sales Return Number is required.";
            if (master.CustomerID <= 0)
                return "Customer / Dealer is required.";
            if (master.ReturnDate == default)
                return "Return Date is required.";
            if (master.DetailsList == null || master.DetailsList.Count == 0)
                return "Please add at least one product item to return.";

            var seenProducts = new HashSet<int>();
            foreach (var item in master.DetailsList)
            {
                if (item.ProductID <= 0)
                    return "Valid product is required for each line.";
                if (!seenProducts.Add(item.ProductID))
                    return "Duplicate product lines are not allowed in the same return.";
                if (item.Quantity <= 0)
                    return "Quantity must be greater than zero.";
                if (item.UnitPrice < 0)
                    return "Unit Price cannot be negative.";
            }
            return null;
        }

        public async Task<ResultModel<CustomerReturnMaster>> InsertAsync(CustomerReturnMaster master)
        {
            var result = new ResultModel<CustomerReturnMaster>();
            var err = ValidateReturn(master, false);
            if (err != null)
            {
                result.Success = false;
                result.Message = err;
                return result;
            }

            if (await _repo.ExistsByNoAsync(master.CustomerReturnNo))
            {
                result.Success = false;
                result.Message = $"Sales Return No '{master.CustomerReturnNo}' already exists.";
                return result;
            }

            try
            {
                long newId = await _repo.InsertAsync(master);
                master.CustomerReturnID = newId;
                result.Success = true;
                result.Message = "Sales Return created successfully.";
                result.Data = master;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error saving Sales Return: " + ex.Message;
            }

            return result;
        }

        public async Task<ResultModel<CustomerReturnMaster>> UpdateAsync(CustomerReturnMaster master)
        {
            var result = new ResultModel<CustomerReturnMaster>();
            var err = ValidateReturn(master, true);
            if (err != null)
            {
                result.Success = false;
                result.Message = err;
                return result;
            }

            if (await _repo.ExistsByNoAsync(master.CustomerReturnNo, master.CustomerReturnID))
            {
                result.Success = false;
                result.Message = $"Sales Return No '{master.CustomerReturnNo}' already exists.";
                return result;
            }

            try
            {
                bool updated = await _repo.UpdateAsync(master);
                result.Success = updated;
                result.Message = updated ? "Sales Return updated successfully." : "Sales Return not found.";
                result.Data = master;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error updating Sales Return: " + ex.Message;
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
                result.Message = deleted ? "Sales Return deleted successfully." : "Sales Return not found.";
                result.Data = deleted;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = "Error deleting Sales Return: " + ex.Message;
                result.Data = false;
            }
            return result;
        }
    }
}

