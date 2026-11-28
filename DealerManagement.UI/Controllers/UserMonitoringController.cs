using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DealerManagement.Model.Entities;
using DealerManagement.Model.KendoCommon;
using DealerManagement.Model.ViewModels;
using DealerManagement.Service.Interfaces;

namespace DealerManagement.UI.Controllers
{
    [Authorize]
    public class UserMonitoringController : Controller
    {
        private readonly IUserMonitoringService _monitoringService;
        private readonly IUserService _userService;

        public UserMonitoringController(
            IUserMonitoringService monitoringService,
            IUserService userService)
        {
            _monitoringService = monitoringService;
            _userService = userService;
        }

        [HttpPost]
        public async Task<IActionResult> Heartbeat()
        {
            var sessionClaim = User.FindFirst("LoginSessionId")?.Value;
            if (Guid.TryParse(sessionClaim, out Guid sessionToken))
            {
                await _monitoringService.UpdateHeartbeatAsync(sessionToken);
            }
            return Ok(new { ok = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> LoginHistory()
        {
            var usersRes = await _userService.GetAllAsync();
            ViewBag.Users = usersRes.Data ?? new List<UserVM>();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> GetLoginHistoryGrid(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId)
        {
            try
            {
                var (items, total) = await _monitoringService.GetLoginHistoryGridAsync(options, fromDate, toDate, userId);
                return Json(new { items, totalCount = total });
            }
            catch (Exception ex)
            {
                return Json(new { items = new List<UserLoginHistory>(), totalCount = 0, error = ex.Message });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult LiveUsers()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetLiveUsersData()
        {
            try
            {
                var items = await _monitoringService.GetLiveActiveUsersAsync();
                return Json(new { items, totalCount = items.Count });
            }
            catch (Exception ex)
            {
                return Json(new { items = new List<UserLoginHistory>(), totalCount = 0, error = ex.Message });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> ActivityLogs()
        {
            var usersRes = await _userService.GetAllAsync();
            ViewBag.Users = usersRes.Data ?? new List<UserVM>();
            ViewBag.Modules = await _monitoringService.GetDistinctActivityModulesAsync();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> GetActivityLogsGrid(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId, string? moduleName, string? actionType)
        {
            try
            {
                var (items, total) = await _monitoringService.GetActivityLogGridAsync(
                    options, fromDate, toDate, userId, moduleName, actionType);
                return Json(new { items, totalCount = total });
            }
            catch (Exception ex)
            {
                return Json(new { items = new List<UserActivityLog>(), totalCount = 0, error = ex.Message });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> StayTime()
        {
            var usersRes = await _userService.GetAllAsync();
            ViewBag.Users = usersRes.Data ?? new List<UserVM>();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> GetStayTimeGrid(
            GridOptions options, DateTime? fromDate, DateTime? toDate, int? userId)
        {
            try
            {
                var (items, total) = await _monitoringService.GetUserStayTimeGridAsync(options, fromDate, toDate, userId);
                return Json(new { items, totalCount = total });
            }
            catch (Exception ex)
            {
                return Json(new { items = new List<UserStayTimeVM>(), totalCount = 0, error = ex.Message });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetUserSessionsByDate(int userId, DateTime usageDate)
        {
            try
            {
                var sessions = await _monitoringService.GetUserSessionsByDateAsync(userId, usageDate);
                return Json(new { success = true, items = sessions });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, items = new List<UserLoginHistory>(), error = ex.Message });
            }
        }
    }
}
