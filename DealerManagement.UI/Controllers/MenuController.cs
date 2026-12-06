using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DealerManagement.Model.Common;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Service.Interfaces;
using DealerManagement.UI.Helpers;

namespace DealerManagement.UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MenuController : Controller
    {
        private readonly IMenuService _service;
        private readonly IUserMonitoringService _monitoringService;

        public MenuController(IMenuService service, IUserMonitoringService monitoringService)
        {
            _service = service;
            _monitoringService = monitoringService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GetGridData(GridOptions options)
        {
            var (items, total) = await _service.GetGridDataAsync(options);
            var maxOrderLevel = await _service.GetMaxOrderLevelAsync();
            return Json(new { items, totalCount = total, maxOrderLevel });
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            int dbMaxOrderLevel = await _service.GetMaxOrderLevelAsync();
            int nextOrderLevel = dbMaxOrderLevel + 1;

            var model = new Menu
            {
                Operation = "add",
                IsActive = true,
                OrderLevel = nextOrderLevel,
                DisplayOrder = 1
            };

            await PopulateDropdownsAsync(excludeId: 0);
            ViewBag.MaxOrderLevel = Math.Max(1, nextOrderLevel);
            return View("CreateEdit", model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _service.GetByIdAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            int dbMaxOrderLevel = await _service.GetMaxOrderLevelAsync();
            model.Operation = "update";
            if (model.OrderLevel < 1)
            {
                model.OrderLevel = 1;
            }

            await PopulateDropdownsAsync(excludeId: id);
            ViewBag.MaxOrderLevel = Math.Max(1, Math.Max(dbMaxOrderLevel, model.OrderLevel));
            return View("CreateEdit", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEdit(Menu model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResultModel<Menu>
                {
                    Status = Status.Fail,
                    Message = "Please correct validation errors."
                });
            }

            var ctx = ActivityLogHelper.GetUserContext(HttpContext);
            ResultModel<Menu> result;

            if (model.Operation == "update")
            {
                var oldObj = await _service.GetByIdAsync(model.Id);
                result = await _service.UpdateAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Update", "Menu",
                        model.Id.ToString(), $"Updated menu '{model.Name}'",
                        oldObj, model, ctx.IpAddress);
                }
            }
            else
            {
                result = await _service.InsertAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Insert", "Menu",
                        result.Data?.Id.ToString(), $"Created menu '{model.Name}'",
                        null, result.Data ?? model, ctx.IpAddress);
                }
            }

            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeOrderLevel(int id, int delta)
        {
            var result = await _service.ChangeOrderLevelAsync(id, delta);
            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> MoveOrderLevel(int id, int targetOrderLevel)
        {
            var result = await _service.MoveOrderLevelAsync(id, targetOrderLevel);
            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var oldObj = await _service.GetByIdAsync(id);
            var result = await _service.DeleteAsync(id);
            if (result.Success)
            {
                var ctx = ActivityLogHelper.GetUserContext(HttpContext);
                await _monitoringService.LogActivityAsync(
                    ctx.UserId, ctx.UserName, "Delete", "Menu",
                    id.ToString(), $"Deleted menu ID {id}",
                    oldObj, null, ctx.IpAddress);
            }
            return Json(result);
        }

        private async Task PopulateDropdownsAsync(int excludeId)
        {
            var allMenusResult = await _service.GetAllAsync();
            var menus = allMenusResult.Data ?? new List<Menu>();
            ViewBag.ParentMenus = menus
                .Where(m => m.Id != excludeId)
                .OrderBy(m => m.OrderLevel)
                .ThenBy(m => m.Name)
                .ToList();
        }
    }
}
