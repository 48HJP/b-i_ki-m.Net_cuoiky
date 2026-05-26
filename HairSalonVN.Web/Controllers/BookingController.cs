using System.Globalization;
using HairSalonVN.Web.Helpers;
using HairSalonVN.Web.Models.Booking;
using HairSalonVN.Web.Services;
using Microsoft.AspNetCore.Mvc;
using HairSalonVN.Web.Models.Shared;

namespace HairSalonVN.Web.Controllers
{
    [Controller]
    public class BookingController : Controller
    {
        private readonly BookingApiService _booking;
        private readonly ServiceApiService _services;
        private readonly ReviewApiService _reviews;

        public BookingController(
            BookingApiService b, ServiceApiService s, ReviewApiService r)
        { _booking = b; _services = s; _reviews = r; }

        // ── BƯỚC 1: Chọn dịch vụ ─────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var r = await _services.GetAllAsync();
            return View(r?.Data ?? new List<ServiceCardViewModel>());
        }

        // ── BƯỚC 2: Chọn stylist & khung giờ ─────────────────────
        [HttpGet]
        public async Task<IActionResult> SelectSlot(
            Guid serviceId, string date)
        {
            var svcR = await _services.GetByServiceAsync(serviceId);
            var staffR = await _services.GetStaffByServiceAsync(serviceId);
            var staffList = staffR?.Data?.ToList() ?? new();

            if (string.IsNullOrEmpty(date) || !DateTime.TryParse(date, out var parsedDate))
            {
                date = DateTime.Today.ToString("yyyy-MM-dd");
            }

            ViewBag.ServiceId = serviceId;
            ViewBag.ServiceName = svcR?.Data?.Name ?? "";
            ViewBag.ServicePrice = svcR?.Data?.Price ?? 0;
            ViewBag.Duration = svcR?.Data?.DurationMinutes ?? 0;
            ViewBag.Date = date;
            ViewBag.ApiBaseUrl = _services.BaseUrl;
            return View(staffList);
        }

        // ── AJAX: Lấy slot trống (gọi từ JS) ─────────────────────
        [HttpGet]
        public async Task<IActionResult> GetSlots(
            Guid staffId, Guid serviceId, DateTime date)
        {
            var r = await _booking.GetSlotsAsync(staffId, serviceId, date);
            if (r == null)
                return Json(new { success = false, message = "Không thể tải khung giờ. Vui lòng thử lại." });
            return Json(new { success = r.Success, data = r.Data, message = r.Message, errors = r.Errors });
        }

        // ── BƯỚC 3: Trang xác nhận (GET) ────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Confirm(
            Guid serviceId, Guid staffId, string date, string time)
        {
            if (serviceId == Guid.Empty || staffId == Guid.Empty
                || string.IsNullOrWhiteSpace(date) || string.IsNullOrWhiteSpace(time))
            {
                TempData["Error"] = "Vui lòng chọn stylist và khung giờ.";
                return RedirectToAction(nameof(SelectSlot),
                    new { serviceId, date = date ?? DateTime.Today.ToString("yyyy-MM-dd") });
            }

            if (!DateTime.TryParse(date, out var dateOnly))
            {
                TempData["Error"] = "Ngày không hợp lệ.";
                return RedirectToAction(nameof(SelectSlot), new { serviceId });
            }

            var timeText = time.Trim();
            if (!TryParseSlotTime(timeText, out var timeOfDay))
            {
                TempData["Error"] = "Khung giờ không hợp lệ.";
                return RedirectToAction(nameof(SelectSlot), new { serviceId, date });
            }

            var appointmentDate = dateOnly.Date.Add(timeOfDay);
            var vm = await BuildConfirmViewModelAsync(serviceId, staffId, appointmentDate);
            SetConfirmViewBags(vm);
            return View(vm);
        }

        // ── POST: Gửi đặt lịch ───────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(AppointmentCreateViewModel vm)
        {
            var isLoggedIn = !string.IsNullOrEmpty(HttpContext.Session.GetString("AccessToken"));
            vm.IsGuestBooking = !isLoggedIn;

            if (!isLoggedIn)
            {
                if (string.IsNullOrWhiteSpace(vm.GuestName))
                    ModelState.AddModelError("GuestName", "Vui lòng nhập họ tên");
                if (string.IsNullOrWhiteSpace(vm.GuestPhone))
                    ModelState.AddModelError("GuestPhone", "Vui lòng nhập số điện thoại");
                else if (vm.GuestPhone.Length < 10)
                    ModelState.AddModelError("GuestPhone", "Số điện thoại không hợp lệ");
            }

            if (!ModelState.IsValid)
            {
                vm = await RefreshConfirmAsync(vm);
                SetConfirmViewBags(vm);
                return View(vm);
            }

            ApiResponse<AppointmentViewModel>? r;
            if (isLoggedIn)
            {
                r = await _booking.CreateAsync(vm);
            }
            else
            {
                r = await _booking.GuestCreateAsync(vm);
            }

            if (r?.Success == true)
            {
                return RedirectToAction("Success",
                    new { code = r.Data!.BookingCode });
            }

            ModelState.AddModelError("",
                r?.Errors?.FirstOrDefault() ?? "Đặt lịch thất bại");

            vm = await RefreshConfirmAsync(vm);
            SetConfirmViewBags(vm);
            return View(vm);
        }

        // ── Trang thành công ──────────────────────────────────────
        public IActionResult Success(string code)
        {
            ViewBag.BookingCode = code;
            return View();
        }

        // ── Lịch hẹn của tôi (Customer) ─────────────────────────────────────
        public async Task<IActionResult> MyBookings()
        {
            if (!SessionAuth.IsLoggedIn(HttpContext))
                return RedirectToAction("Login", "Account");

            var r = await _booking.GetMyAsync();
            var appointments = r?.Data?.ToList() ?? new List<AppointmentViewModel>();

            return View(new MyBookingsViewModel
            {
                Appointments = appointments,
                TotalCount = appointments.Count,
                PendingCount = appointments.Count(a => a.Status == "Pending"),
                ConfirmedCount = appointments.Count(a => a.Status == "Confirmed"),
                CompletedCount = appointments.Count(a => a.Status == "Completed"),
                CancelledCount = appointments.Count(a => a.Status == "Cancelled"),
            });
        }

        // ── POST: Hủy lịch ─────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var r = await _booking.UpdateStatusAsync(id, "Cancelled");
            TempData[r?.Success == true ? "Success" : "Error"] =
                r?.Success == true ? "Đã hủy lịch hẹn" : r?.Errors?.FirstOrDefault();
            return RedirectToAction("MyBookings");
        }

        // ── POST: Tạo đánh giá (form) ────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(CreateReviewViewModel vm)
        {
            if (!SessionAuth.IsLoggedIn(HttpContext))
                return RedirectToAction("Login", "Account",
                    new { returnUrl = "/Booking/MyBookings" });

            if (vm.Rating < 1 || vm.Rating > 5)
            {
                TempData["Error"] = "Điểm đánh giá phải từ 1 đến 5 sao";
                return RedirectToAction("MyBookings");
            }

            var r = await _reviews.CreateAsync(vm);
            TempData[r?.Success == true ? "Success" : "Error"] =
                r?.Success == true ? "Cảm ơn bạn đã đánh giá!"
                    : r?.Errors?.FirstOrDefault() ?? "Có lỗi xảy ra";
            return RedirectToAction("MyBookings");
        }

        private async Task<AppointmentCreateViewModel> BuildConfirmViewModelAsync(
            Guid serviceId, Guid staffId, DateTime appointmentDate)
        {
            var svcR = await _services.GetByServiceAsync(serviceId);
            var staffR = await _services.GetStaffByServiceAsync(serviceId);
            var staff = staffR?.Data?.FirstOrDefault(s => s.StaffId == staffId)
                ?? staffR?.Data?.FirstOrDefault();

            if (staff != null && staff.StaffId != Guid.Empty)
                staffId = staff.StaffId;

            return new AppointmentCreateViewModel
            {
                ServiceId = serviceId,
                StaffId = staffId,
                AppointmentDate = appointmentDate,
                ServiceName = svcR?.Data?.Name ?? "",
                ServicePrice = svcR?.Data?.Price ?? 0,
                Duration = svcR?.Data?.DurationMinutes ?? 0,
                StaffName = staff?.StaffName ?? ""
            };
        }

        private void SetConfirmViewBags(AppointmentCreateViewModel vm)
        {
            ViewBag.ServiceName = vm.ServiceName;
            ViewBag.ServicePrice = vm.ServicePrice;
            ViewBag.Duration = vm.Duration;
            ViewBag.StaffName = vm.StaffName;
        }

        private async Task<AppointmentCreateViewModel> RefreshConfirmAsync(AppointmentCreateViewModel vm)
        {
            var refreshed = await BuildConfirmViewModelAsync(
                vm.ServiceId, vm.StaffId, vm.AppointmentDate);
            refreshed.Notes = vm.Notes;
            refreshed.GuestName = vm.GuestName;
            refreshed.GuestPhone = vm.GuestPhone;
            refreshed.GuestEmail = vm.GuestEmail;
            refreshed.IsGuestBooking = vm.IsGuestBooking;
            return refreshed;
        }

        private static bool TryParseSlotTime(string timeText, out TimeSpan timeOfDay)
        {
            timeText = timeText.Trim();
            
            // Try parsing as DateTime first (most reliable for "HH:mm" format)
            if (DateTime.TryParseExact(timeText, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                timeOfDay = dt.TimeOfDay;
                return true;
            }
            
            // Try parsing with DateTime and "H:mm" format
            if (DateTime.TryParseExact(timeText, "H:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                timeOfDay = dt.TimeOfDay;
                return true;
            }
            
            // Try standard TimeSpan parsing
            if (TimeSpan.TryParse(timeText, CultureInfo.InvariantCulture, out timeOfDay))
                return true;

            return TimeSpan.TryParseExact(
                timeText,
                new[] { @"hh\:mm", @"h\:mm", @"HH\:mm" },
                CultureInfo.InvariantCulture,
                out timeOfDay);
        }
    }

}
