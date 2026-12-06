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
    public class MenuService : IMenuService
    {
        private readonly IMenuRepository _menuRepository;
        private readonly IRoleMenuRepository _roleMenuRepository;

        public MenuService(IMenuRepository menuRepository, IRoleMenuRepository roleMenuRepository)
        {
            _menuRepository = menuRepository;
            _roleMenuRepository = roleMenuRepository;
        }

        public async Task<ResultModel<List<Menu>>> GetActiveMenusAsync()
        {
            try
            {
                var menus = await _menuRepository.GetActiveMenusAsync();
                return new ResultModel<List<Menu>>
                {
                    Status = Status.Success,
                    Message = MessageModel.DataLoaded,
                    Data = menus
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<List<Menu>>
                {
                    Status = Status.Fail,
                    Message = ex.Message,
                    Exception = ex,
                    Data = new List<Menu>()
                };
            }
        }

        public async Task<ResultModel<List<Menu>>> GetAllAsync()
        {
            try
            {
                var menus = await _menuRepository.GetAllAsync();
                return new ResultModel<List<Menu>>
                {
                    Status = Status.Success,
                    Message = MessageModel.DataLoaded,
                    Data = menus
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<List<Menu>>
                {
                    Status = Status.Fail,
                    Message = ex.Message,
                    Exception = ex,
                    Data = new List<Menu>()
                };
            }
        }

        public async Task<ResultModel<List<Menu>>> GetAuthorizedMenusForUserAsync(int userId)
        {
            try
            {
                var menus = await _roleMenuRepository.GetMenusByUserIdAsync(userId);
                return new ResultModel<List<Menu>>
                {
                    Status = Status.Success,
                    Message = MessageModel.DataLoaded,
                    Data = menus
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<List<Menu>>
                {
                    Status = Status.Fail,
                    Message = ex.Message,
                    Exception = ex,
                    Data = new List<Menu>()
                };
            }
        }

        public Task<(List<Menu> Items, int TotalCount)> GetGridDataAsync(GridOptions options)
            => _menuRepository.GetGridDataAsync(options);

        public Task<Menu?> GetByIdAsync(int id)
            => _menuRepository.GetByIdAsync(id);

        public Task<int> GetMaxOrderLevelAsync()
            => _menuRepository.GetMaxOrderLevelAsync();

        public async Task<ResultModel<Menu>> InsertAsync(Menu model)
        {
            try
            {
                var validationError = await ValidateMenuAsync(model, isUpdate: false);
                if (validationError != null)
                {
                    return new ResultModel<Menu> { Status = Status.Fail, Message = validationError };
                }

                int newId = await _menuRepository.InsertAsync(model);
                model.Id = newId;

                return new ResultModel<Menu>
                {
                    Status = Status.Success,
                    Message = MessageModel.InsertSuccess,
                    Data = model
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<Menu> { Status = Status.Fail, Message = ex.Message, Exception = ex };
            }
        }

        public async Task<ResultModel<Menu>> UpdateAsync(Menu model)
        {
            try
            {
                var validationError = await ValidateMenuAsync(model, isUpdate: true);
                if (validationError != null)
                {
                    return new ResultModel<Menu> { Status = Status.Fail, Message = validationError };
                }

                bool success = await _menuRepository.UpdateAsync(model);
                if (success)
                {
                    return new ResultModel<Menu>
                    {
                        Status = Status.Success,
                        Message = MessageModel.UpdateSuccess,
                        Data = model
                    };
                }

                return new ResultModel<Menu> { Status = Status.Fail, Message = MessageModel.UpdateFail };
            }
            catch (Exception ex)
            {
                return new ResultModel<Menu> { Status = Status.Fail, Message = ex.Message, Exception = ex };
            }
        }

        public async Task<ResultModel<bool>> DeleteAsync(int id)
        {
            try
            {
                bool success = await _menuRepository.DeleteAsync(id);
                return new ResultModel<bool>
                {
                    Status = success ? Status.Success : Status.Fail,
                    Message = success ? MessageModel.DeleteSuccess : MessageModel.DeleteFail,
                    Data = success
                };
            }
            catch (Exception)
            {
                return new ResultModel<bool>
                {
                    Status = Status.Fail,
                    Message = "Cannot delete this menu because it is referenced by child menus or role permissions."
                };
            }
        }

        public async Task<ResultModel<bool>> ChangeOrderLevelAsync(int id, int delta)
        {
            try
            {
                var (success, message) = await _menuRepository.ChangeOrderLevelAsync(id, delta);
                return new ResultModel<bool>
                {
                    Status = success ? Status.Success : Status.Fail,
                    Message = message,
                    Data = success
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<bool>
                {
                    Status = Status.Fail,
                    Message = ex.Message,
                    Exception = ex
                };
            }
        }

        public async Task<ResultModel<bool>> MoveOrderLevelAsync(int id, int targetOrderLevel)
        {
            try
            {
                var (success, message) = await _menuRepository.MoveOrderLevelAsync(id, targetOrderLevel);
                return new ResultModel<bool>
                {
                    Status = success ? Status.Success : Status.Fail,
                    Message = message,
                    Data = success
                };
            }
            catch (Exception ex)
            {
                return new ResultModel<bool>
                {
                    Status = Status.Fail,
                    Message = ex.Message,
                    Exception = ex
                };
            }
        }

        private async Task<string?> ValidateMenuAsync(Menu model, bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(model.Name))
            {
                return "Menu Name is required.";
            }

            if (model.OrderLevel < 1)
            {
                return "Order Level must be at least 1.";
            }

            int excludeId = isUpdate ? model.Id : 0;

            if (await _menuRepository.ExistsDuplicateMenuAsync(model.Name, model.Controller, model.Action, model.ParentId, excludeId))
            {
                return "A duplicate menu with this Name (under the same parent) or Controller/Action already exists.";
            }

            if (await _menuRepository.ExistsOrderLevelAsync(model.OrderLevel, excludeId))
            {
                return $"Order Level {model.OrderLevel} already exists. Order Level cannot be duplicated.";
            }

            return null;
        }
    }
}
