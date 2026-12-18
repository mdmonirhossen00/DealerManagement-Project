using System;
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
    public class CustomerOrderController : Controller
    {
        private readonly ICustomerOrderService _service;
        private readonly IUserMonitoringService _monitoringService;

        public CustomerOrderController(ICustomerOrderService service, IUserMonitoringService monitoringService)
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
            var model = new CustomerOrderMaster
            {
                Operation = "add",
                Status = "Draft",
                OrderDate = DateTime.Today,
                CustomerOrderNo = "SO-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")
            };
            return View("CreateEdit", model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var model = await _service.GetByIdWithDetailsAsync(id);
            if (model == null)
            {
                return NotFound();
            }
            model.Operation = "update";
            return View("CreateEdit", model);
        }

        [HttpPost]
        public async Task<IActionResult> CreateEdit([FromBody] CustomerOrderMaster model)
        {
            if (model == null)
            {
                return Json(new ResultModel<CustomerOrderMaster>
                {
                    Status = Status.Fail,
                    Message = "Invalid data submitted."
                });
            }

            model.CreatedBy = User.Identity?.Name;
            var ctx = ActivityLogHelper.GetUserContext(HttpContext);

            ResultModel<CustomerOrderMaster> result;
            if (model.Operation == "update")
            {
                var oldObj = await _service.GetByIdWithDetailsAsync(model.CustomerOrderID);
                result = await _service.UpdateAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Update", "CustomerOrder",
                        model.CustomerOrderID.ToString(), $"Updated customer order '{model.CustomerOrderNo}'",
                        oldObj, model, ctx.IpAddress);
                }
            }
            else
            {
                result = await _service.InsertAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Insert", "CustomerOrder",
                        result.Data?.CustomerOrderID.ToString(), $"Created customer order '{model.CustomerOrderNo}'",
                        null, result.Data ?? model, ctx.IpAddress);
                }
            }

            return Json(result);
        }

        [HttpGet]
        public async Task<IActionResult> Report(long id)
        {
            var model = await _service.GetByIdWithDetailsAsync(id);
            if (model == null)
            {
                return NotFound();
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(long id)
        {
            var oldObj = await _service.GetByIdWithDetailsAsync(id);
            var result = await _service.DeleteAsync(id);
            if (result.Success)
            {
                var ctx = ActivityLogHelper.GetUserContext(HttpContext);
                await _monitoringService.LogActivityAsync(
                    ctx.UserId, ctx.UserName, "Delete", "CustomerOrder",
                    id.ToString(), $"Deleted customer order ID {id}",
                    oldObj, null, ctx.IpAddress);
            }
            return Json(result);
        }
    }
}

