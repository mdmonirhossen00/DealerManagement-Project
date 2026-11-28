using System.Security.Claims;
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
    public class RoleController : Controller
    {
        private readonly IRoleService _roleService;
        private readonly IUserMonitoringService _monitoringService;

        public RoleController(IRoleService roleService, IUserMonitoringService monitoringService)
        {
            _roleService = roleService;
            _monitoringService = monitoringService;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> GetGridData(GridOptions options)
        {
            var (items, total) = await _roleService.GetGridDataAsync(options);
            return Json(new { items, totalCount = total });
        }

        [HttpGet]
        public IActionResult Create()
        {
            var model = new Role
            {
                Operation = "add",
                IsActive = true
            };
            return View("CreateEdit", model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await _roleService.GetByIdAsync(id);
            if (!result.Success || result.Data == null)
            {
                return NotFound();
            }

            var model = result.Data;
            model.Operation = "update";
            return View("CreateEdit", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEdit(Role model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResultModel<Role>
                {
                    Status = Status.Fail,
                    Message = "Please correct validation errors."
                });
            }

            string currentUserName = User.Identity?.Name ?? "System";
            var ctx = ActivityLogHelper.GetUserContext(HttpContext);
            ResultModel<Role> result;

            if (model.Operation == "update")
            {
                var oldRes = await _roleService.GetByIdAsync(model.Id);
                result = await _roleService.UpdateAsync(model, currentUserName);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Update", "Role",
                        model.Id.ToString(), $"Updated role '{model.Name}'",
                        oldRes.Data, model, ctx.IpAddress);
                }
            }
            else
            {
                result = await _roleService.InsertAsync(model, currentUserName);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Insert", "Role",
                        result.Data?.Id.ToString(), $"Created role '{model.Name}'",
                        null, result.Data ?? model, ctx.IpAddress);
                }
            }

            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var oldRes = await _roleService.GetByIdAsync(id);
            var result = await _roleService.DeleteAsync(id);
            if (result.Success)
            {
                var ctx = ActivityLogHelper.GetUserContext(HttpContext);
                await _monitoringService.LogActivityAsync(
                    ctx.UserId, ctx.UserName, "Delete", "Role",
                    id.ToString(), $"Deleted role ID {id}",
                    oldRes.Data, null, ctx.IpAddress);
            }
            return Json(result);
        }
    }
}

