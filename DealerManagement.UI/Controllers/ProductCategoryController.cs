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
    [Authorize]
    public class ProductCategoryController : Controller
    {
        private readonly IProductCategoryService _service;
        private readonly IUserMonitoringService _monitoringService;

        public ProductCategoryController(IProductCategoryService service, IUserMonitoringService monitoringService)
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
            return Json(new { items, totalCount = total });
        }

        [HttpGet]
        public IActionResult Create()
        {
            var model = new ProductCategory
            {
                Operation = "add",
                IsActive = true
            };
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
            model.Operation = "update";
            return View("CreateEdit", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEdit(ProductCategory model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResultModel<ProductCategory>
                {
                    Status = Status.Fail,
                    Message = "Please correct validation errors."
                });
            }

            var ctx = ActivityLogHelper.GetUserContext(HttpContext);
            ResultModel<ProductCategory> result;
            if (model.Operation == "update")
            {
                var oldObj = await _service.GetByIdAsync(model.ProductCategoryID);
                result = await _service.UpdateAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Update", "ProductCategory",
                        model.ProductCategoryID.ToString(), $"Updated category '{model.CategoryName}'",
                        oldObj, model, ctx.IpAddress);
                }
            }
            else
            {
                result = await _service.InsertAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Insert", "ProductCategory",
                        result.Data?.ProductCategoryID.ToString(), $"Created category '{model.CategoryName}'",
                        null, result.Data ?? model, ctx.IpAddress);
                }
            }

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
                    ctx.UserId, ctx.UserName, "Delete", "ProductCategory",
                    id.ToString(), $"Deleted category ID {id}",
                    oldObj, null, ctx.IpAddress);
            }
            return Json(result);
        }
    }
}

