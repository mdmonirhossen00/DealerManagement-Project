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
    public class CustomerController : Controller
    {
        private readonly ICustomerService _service;
        private readonly IUserMonitoringService _monitoringService;

        public CustomerController(ICustomerService service, IUserMonitoringService monitoringService)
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
            var model = new Customer
            {
                Operation = "add",
                IsActive = true,
                CustomerType = "Dealer",
                OpeningDate = System.DateTime.Today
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
        public async Task<IActionResult> CreateEdit(Customer model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new ResultModel<Customer>
                {
                    Status = Status.Fail,
                    Message = "Please correct validation errors."
                });
            }

            var ctx = ActivityLogHelper.GetUserContext(HttpContext);
            ResultModel<Customer> result;
            if (model.Operation == "update")
            {
                var oldObj = await _service.GetByIdAsync(model.CustomerID);
                result = await _service.UpdateAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Update", "Customer",
                        model.CustomerID.ToString(), $"Updated customer '{model.CustomerName}'",
                        oldObj, model, ctx.IpAddress);
                }
            }
            else
            {
                result = await _service.InsertAsync(model);
                if (result.Success)
                {
                    await _monitoringService.LogActivityAsync(
                        ctx.UserId, ctx.UserName, "Insert", "Customer",
                        result.Data?.CustomerID.ToString(), $"Created customer '{model.CustomerName}'",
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
                    ctx.UserId, ctx.UserName, "Delete", "Customer",
                    id.ToString(), $"Deleted customer ID {id}",
                    oldObj, null, ctx.IpAddress);
            }
            return Json(result);
        }
    }
}

