using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Service.Interfaces;
using DealerManagement.UI.Helpers;

namespace DealerManagement.UI.Controllers
{
    [Authorize]
    public class ProductColorController : Controller
    {
        private readonly IProductAttributeService _service;
        private readonly IUserMonitoringService _monitoringService;

        public ProductColorController(IProductAttributeService service, IUserMonitoringService monitoringService)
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
            try
            {
                var (items, total) = await _service.GetColorGridDataAsync(options);
                return Json(new { items, totalCount = total });
            }
            catch (System.Exception ex)
            {
                return Json(new { items = new System.Collections.Generic.List<ProductColor>(), totalCount = 0, error = ex.Message });
            }
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View("CreateEdit", new ProductColor { Operation = "add", IsActive = true });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _service.GetColorByIdAsync(id);
            if (model == null) return NotFound();
            model.Operation = "update";
            return View("CreateEdit", model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateEdit([FromBody] ProductColor model)
        {
            var ctx = ActivityLogHelper.GetUserContext(HttpContext);
            bool isUpdate = model.Operation == "update" && model.ProductColorID > 0;
            var oldObj = isUpdate ? await _service.GetColorByIdAsync(model.ProductColorID) : null;

            var res = await _service.SaveColorAsync(model);
            if (res.Success)
            {
                await _monitoringService.LogActivityAsync(
                    ctx.UserId, ctx.UserName,
                    isUpdate ? "Update" : "Insert",
                    "ProductColor",
                    res.Data?.ProductColorID.ToString() ?? model.ProductColorID.ToString(),
                    $"{(isUpdate ? "Updated" : "Created")} color '{model.ColorName}'",
                    oldObj, res.Data ?? model, ctx.IpAddress);
            }
            return Json(res);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var oldObj = await _service.GetColorByIdAsync(id);
            var res = await _service.DeleteColorAsync(id);
            if (res.Success)
            {
                var ctx = ActivityLogHelper.GetUserContext(HttpContext);
                await _monitoringService.LogActivityAsync(
                    ctx.UserId, ctx.UserName, "Delete", "ProductColor",
                    id.ToString(), $"Deleted color ID {id}",
                    oldObj, null, ctx.IpAddress);
            }
            return Json(res);
        }
    }
}

