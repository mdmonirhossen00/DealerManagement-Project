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
    public class PriceSetupService : IPriceSetupService
    {
        private readonly IPriceSetupRepository _repository;

        public PriceSetupService(IPriceSetupRepository repository)
        {
            _repository = repository;
        }

        public Task<List<PriceSetup>> GetAllAsync() => _repository.GetAllAsync();
        public Task<PriceSetup?> GetByIdAsync(long id) => _repository.GetByIdAsync(id);
        public Task<(List<PriceSetup> Items, int TotalCount)> GetGridDataAsync(GridOptions options) => _repository.GetGridDataAsync(options);

        private static string? ValidateModel(PriceSetup model)
        {
            if (model.ProductID <= 0)
                return "Product is required.";
            if (string.IsNullOrWhiteSpace(model.PriceType))
                return "Price Type is required.";
            if (model.UnitPrice < 0)
                return "Unit price must be non-negative.";
            if (model.EffectiveFrom == default)
                return "Effective From date is required.";
            if (model.EffectiveTo.HasValue && model.EffectiveTo.Value.Date < model.EffectiveFrom.Date)
                return "Effective To date cannot be earlier than Effective From date.";
            return null;
        }

        public async Task<ResultModel<PriceSetup>> InsertAsync(PriceSetup model)
        {
            try
            {
                var err = ValidateModel(model);
                if (err != null)
                {
                    return new ResultModel<PriceSetup> { Status = Status.Fail, Message = err };
                }

                long newId = await _repository.InsertAsync(model);
                model.PriceSetupID = newId;

                return new ResultModel<PriceSetup>
                {
                    Status = Status.Success,
                    Message = MessageModel.InsertSuccess,
                    Data = model
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<PriceSetup> { Status = Status.Fail, Message = ex.Message };
            }
        }

        public async Task<ResultModel<PriceSetup>> UpdateAsync(PriceSetup model)
        {
            try
            {
                var err = ValidateModel(model);
                if (err != null)
                {
                    return new ResultModel<PriceSetup> { Status = Status.Fail, Message = err };
                }

                bool success = await _repository.UpdateAsync(model);
                if (success)
                {
                    return new ResultModel<PriceSetup>
                    {
                        Status = Status.Success,
                        Message = MessageModel.UpdateSuccess,
                        Data = model
                    };
                }

                return new ResultModel<PriceSetup> { Status = Status.Fail, Message = MessageModel.UpdateFail };
            }
            catch (Exception ex)
            {
                return new ResultModel<PriceSetup> { Status = Status.Fail, Message = ex.Message };
            }
        }

        public async Task<ResultModel<bool>> DeleteAsync(long id)
        {
            try
            {
                bool success = await _repository.DeleteAsync(id);
                return new ResultModel<bool>
                {
                    Status = success ? Status.Success : Status.Fail,
                    Message = success ? MessageModel.DeleteSuccess : MessageModel.DeleteFail,
                    Data = success
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<bool> { Status = Status.Fail, Message = ex.Message };
            }
        }
    }
}

