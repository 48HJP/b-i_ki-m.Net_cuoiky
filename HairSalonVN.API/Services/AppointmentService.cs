using HairSalonVN.API.Helpers;
using HairSalonVN.API.Services.DTOs.Appointment;
using HairSalonVN.API.Services.DTOs.Common;
using HairSalonVN.API.Services.Interfaces;
using HairSalonVN.API.Services.Repositories.Interfaces;
using HairSalonVN.Database;
using HairSalonVN.Database.Constants;
using HairSalonVN.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HairSalonVN.API.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IRepository<Appointment> _apptRepo;
        private readonly IRepository<Service> _svcRepo;
        private readonly IRepository<WorkingHour> _whRepo;
        private readonly IRepository<Staff> _staffRepo;
        private readonly SalonDbContext _ctx;
        private readonly EmailService _email;

        public AppointmentService(
            IRepository<Appointment> a, IRepository<Service> s,
            IRepository<WorkingHour> w, IRepository<Staff> staffRepo,
            SalonDbContext ctx, EmailService e)
        {
            _apptRepo = a;
            _svcRepo = s;
            _whRepo = w;
            _staffRepo = staffRepo;
            _ctx = ctx;
            _email = e;
        }

        // ── GetAll (lọc theo Role) ────────────────────────────────
        public async Task<IEnumerable<AppointmentResponseDto>> GetAllAsync(
            Guid requesterId, string role)
        {
            var list = await BuildAppointmentQuery(role, requesterId).ToListAsync();
            return list.Select(a => MapToDto(a));
        }

        // ── GetMyAppointments (lấy lịch của user hiện tại) ────────
        public async Task<IEnumerable<AppointmentResponseDto>> GetMyAppointmentsAsync(
            Guid requesterId, string role)
        {
            var list = await BuildAppointmentQuery(role, requesterId).ToListAsync();
            return list.Select(a => MapToDto(a));
        }

        // ── Build query chung cho cả Customer, Staff và Admin ─────
        private IQueryable<Appointment> BuildAppointmentQuery(string role, Guid requesterId)
        {
            var query = _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .Include(a => a.Review)
                .AsQueryable();

            if (role == Roles.Customer)
                query = query.Where(a => a.CustomerId == requesterId);
            else if (role == Roles.Staff)
                query = query.Where(a => a.Staff.UserId == requesterId);
            // Admin: không filter

            return query;
        }

        // ── GetByStaffId (lấy lịch của một staff cụ thể) ─────────
        public async Task<IEnumerable<AppointmentResponseDto>> GetByStaffIdAsync(Guid staffId)
        {
            var list = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .Include(a => a.Review)
                .Where(a => a.StaffId == staffId)
                .ToListAsync();
            return list.Select(a => MapToDto(a));
        }

        // ── GetTodayAppointments (lấy lịch hôm nay của staff) ──────
        public async Task<IEnumerable<AppointmentResponseDto>> GetTodayAppointmentsAsync(Guid userId)
        {
            var today = DateTime.Today;
            var staff = await _staffRepo.FindAsync(s => s.UserId == userId);
            var staffId = staff.FirstOrDefault()?.Id;

            if (staffId == null)
                return Enumerable.Empty<AppointmentResponseDto>();

            var list = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .Include(a => a.Review)
                .Where(a => a.StaffId == staffId && a.AppointmentDate.Date == today)
                .ToListAsync();

            return list.Select(a => MapToDto(a));
        }

        // ── GetMyShiftAppointments (lịch được gán cho Staff đang login) ─
        public async Task<IEnumerable<AppointmentResponseDto>> GetMyShiftAppointmentsAsync(Guid userId)
        {
            var staff = await _staffRepo.FindAsync(s => s.UserId == userId);
            var staffId = staff.FirstOrDefault()?.Id;

            if (staffId == null)
                return Enumerable.Empty<AppointmentResponseDto>();

            var list = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .Include(a => a.Review)
                .Where(a => a.StaffId == staffId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return list.Select(a => MapToDto(a));
        }

        // ── GetById ───────────────────────────────────────────────
        public async Task<AppointmentResponseDto?> GetByIdAsync(
            Guid id, Guid requesterId, string role)
        {
            var appt = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .Include(a => a.Review)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (appt == null) return null;

            if (string.IsNullOrEmpty(role))
                return null;

            // Customer - chỉ xem được lịch của mình
            if (role == Roles.Customer && appt.CustomerId != requesterId)
                return null;

            // Staff - chỉ xem được lịch được phân công
            if (role == Roles.Staff && appt.Staff?.UserId != requesterId)
                return null;

            return MapToDto(appt);
        }

        // ── Create — Slot Conflict Check ──────────────────────────
        public async Task<ApiResponse<AppointmentResponseDto>> CreateAsync(
            AppointmentCreateDto dto, Guid customerId)
        {
            // 1. Validate dịch vụ
            var service = await _svcRepo.GetByIdAsync(dto.ServiceId);
            if (service is null || !service.IsActive)
                return ApiResponse<AppointmentResponseDto>
                    .Fail("Dịch vụ không tồn tại hoặc đã ngừng");

            var startTime = dto.AppointmentDate;
            var endTime = startTime.AddMinutes(service.DurationMinutes);

            // 2. Kiểm tra working hours
            var dayOfWeek = (int)startTime.DayOfWeek;
            var workHours = await _whRepo.FindAsync(
                w => w.StaffId == dto.StaffId && w.DayOfWeek == dayOfWeek);
            var wh = workHours.FirstOrDefault();
            var (workStart, workEnd) = WorkingHoursHelper.Resolve(wh, dayOfWeek);

            var apptTimeSpan = startTime.TimeOfDay;
            if (apptTimeSpan < workStart || endTime.TimeOfDay > workEnd)
                return ApiResponse<AppointmentResponseDto>
                    .Fail($"Stylist làm {workStart:hh\\:mm}–{workEnd:hh\\:mm}");

            // 3. Kiểm tra conflict slot
            var existing = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => a.StaffId == dto.StaffId &&
                     a.Status != AppointmentStatus.Cancelled &&
                     a.AppointmentDate < endTime)
                .ToListAsync();

            bool hasConflict = existing.Any(a =>
                a.AppointmentDate.AddMinutes(a.Service.DurationMinutes)
                > startTime);

            if (hasConflict)
                return ApiResponse<AppointmentResponseDto>
                    .Fail("Stylist đã có lịch trong khung giờ này");

            // 4. Tạo lịch hẹn
            var appt = new Appointment
            {
                CustomerId = customerId,
                StaffId = dto.StaffId,
                ServiceId = dto.ServiceId,
                AppointmentDate = dto.AppointmentDate,
                BookingCode = GenerateCode(),
                Notes = dto.Notes,
                IsGuestBooking = false,
            };
            await _apptRepo.AddAsync(appt);
            await _apptRepo.SaveChangesAsync();

            // 5. Load relationships for response
            var result = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(a => a.Id == appt.Id);

            // 6. Gửi email không block response
            _ = Task.Run(() => _email.SendBookingConfirmationAsync(result ?? appt));

            return ApiResponse<AppointmentResponseDto>
                .Ok(MapToDto(result ?? appt), "Đặt lịch thành công!");
        }

        // ── Guest Create (cho khách chưa đăng nhập) ──────────────
        public async Task<ApiResponse<AppointmentResponseDto>> GuestCreateAsync(
            AppointmentCreateDto dto)
        {
            // Validate guest info
            if (string.IsNullOrWhiteSpace(dto.GuestName))
                return ApiResponse<AppointmentResponseDto>.Fail("Vui lòng nhập họ tên");
            if (string.IsNullOrWhiteSpace(dto.GuestPhone))
                return ApiResponse<AppointmentResponseDto>.Fail("Vui lòng nhập số điện thoại");
            if (dto.GuestPhone.Length < 10)
                return ApiResponse<AppointmentResponseDto>.Fail("Số điện thoại không hợp lệ");

            // Validate dịch vụ
            var service = await _svcRepo.GetByIdAsync(dto.ServiceId);
            if (service is null || !service.IsActive)
                return ApiResponse<AppointmentResponseDto>
                    .Fail("Dịch vụ không tồn tại hoặc đã ngừng");

            var startTime = dto.AppointmentDate;
            var endTime = startTime.AddMinutes(service.DurationMinutes);

            // Kiểm tra working hours
            var dayOfWeek = (int)startTime.DayOfWeek;
            var workHours = await _whRepo.FindAsync(
                w => w.StaffId == dto.StaffId && w.DayOfWeek == dayOfWeek);
            var wh = workHours.FirstOrDefault();
            var (workStart, workEnd) = WorkingHoursHelper.Resolve(wh, dayOfWeek);

            var apptTimeSpan = startTime.TimeOfDay;
            if (apptTimeSpan < workStart || endTime.TimeOfDay > workEnd)
                return ApiResponse<AppointmentResponseDto>
                    .Fail($"Stylist làm {workStart:hh\\:mm}–{workEnd:hh\\:mm}");

            // Kiểm tra conflict slot
            var existing = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => a.StaffId == dto.StaffId &&
                     a.Status != AppointmentStatus.Cancelled &&
                     a.AppointmentDate < endTime)
                .ToListAsync();

            bool hasConflict = existing.Any(a =>
                a.AppointmentDate.AddMinutes(a.Service.DurationMinutes)
                > startTime);

            if (hasConflict)
                return ApiResponse<AppointmentResponseDto>
                    .Fail("Stylist đã có lịch trong khung giờ này");

            // Tạo lịch hẹn
            var appt = new Appointment
            {
                CustomerId = null,
                StaffId = dto.StaffId,
                ServiceId = dto.ServiceId,
                AppointmentDate = dto.AppointmentDate,
                BookingCode = GenerateCode(),
                Notes = dto.Notes,
                IsGuestBooking = true,
                GuestName = dto.GuestName,
                GuestPhone = dto.GuestPhone,
                GuestEmail = dto.GuestEmail,
            };
            await _apptRepo.AddAsync(appt);
            await _apptRepo.SaveChangesAsync();

            // Load relationships
            var result = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Include(a => a.Customer)
                .Include(a => a.Staff)
                    .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(a => a.Id == appt.Id);

            // Gửi email không block response
            _ = Task.Run(() => _email.SendBookingConfirmationAsync(result ?? appt));

            return ApiResponse<AppointmentResponseDto>
                .Ok(MapToDto(result ?? appt), "Đặt lịch thành công!");
        }

        // ── UpdateStatus ──────────────────────────────────────────
        public async Task<ApiResponse<object>> UpdateStatusAsync(
            Guid id, string newStatus, Guid requesterId, string role)
        {
            var appt = await _apptRepo.GetByIdAsync(id);
            if (appt is null)
                return ApiResponse<object>.Fail("Không tìm thấy lịch hẹn");

            if (!AppointmentStatus.CanTransition(appt.Status, newStatus))
                return ApiResponse<object>.Fail(
                    $"Không thể chuyển từ {appt.Status} sang {newStatus}");

            if (role == Roles.Customer)
            {
                if (appt.CustomerId != requesterId)
                    return ApiResponse<object>.Fail("Không có quyền");
                if (newStatus != AppointmentStatus.Cancelled)
                    return ApiResponse<object>.Fail(
                        "Customer chỉ có thể huỷ lịch");
            }
            else if (role == Roles.Staff)
            {
                var staff = await _staffRepo.FindAsync(s => s.UserId == requesterId);
                var staffId = staff.FirstOrDefault()?.Id;
                if (staffId is null || appt.StaffId != staffId)
                    return ApiResponse<object>.Fail("Không có quyền");
            }

            appt.Status = newStatus;
            _apptRepo.Update(appt);
            await _apptRepo.SaveChangesAsync();

            if (newStatus == AppointmentStatus.Completed)
            {
                var hasPayment = await _ctx.Payments
                    .AnyAsync(p => p.AppointmentId == id);
                if (!hasPayment)
                {
                    var service = await _svcRepo.GetByIdAsync(appt.ServiceId);
                    await _ctx.Payments.AddAsync(new Payment
                    {
                        AppointmentId = id,
                        Amount = service?.Price ?? 0,
                        Method = "Cash",
                        Status = "Paid",
                        PaidAt = DateTime.UtcNow
                    });
                    await _ctx.SaveChangesAsync();
                }
            }

            return ApiResponse<object>.Ok(null,
                $"Cập nhật thành {newStatus} thành công");
        }

        // ── Available Slots ───────────────────────────────────────
        public async Task<IEnumerable<AvailableSlotDto>>
            GetAvailableSlotsAsync(Guid staffId, Guid serviceId, DateTime date)
        {
            var service = await _svcRepo.GetByIdAsync(serviceId);
            if (service is null) return Enumerable.Empty<AvailableSlotDto>();

            var dayOfWeek = (int)date.DayOfWeek;
            var whs = await _whRepo.FindAsync(
                w => w.StaffId == staffId && w.DayOfWeek == dayOfWeek);
            var wh = whs.FirstOrDefault();

            var (startTime, endTime) = WorkingHoursHelper.Resolve(wh, dayOfWeek);

            var dayStart = date.Date + startTime;
            var dayEnd = date.Date + endTime;
            var duration = TimeSpan.FromMinutes(service.DurationMinutes);

            var booked = await _ctx.Appointments
                .AsNoTracking()
                .Include(a => a.Service)
                .Where(a => a.StaffId == staffId &&
                     a.Status != AppointmentStatus.Cancelled &&
                     a.AppointmentDate.Date == date.Date)
                .ToListAsync();

            var slots = new List<AvailableSlotDto>();
            for (var t = dayStart; t + duration <= dayEnd;
                 t = t.AddMinutes(30))
            {
                var slotEnd = t + duration;
                var occupied = booked.Any(b =>
                    b.AppointmentDate < slotEnd &&
                    b.AppointmentDate.AddMinutes(
                        b.Service.DurationMinutes) > t);

                slots.Add(new AvailableSlotDto
                {
                    Time = t,
                    Label = t.ToString("HH:mm"),
                    IsAvail = !occupied,
                });
            }
            return slots;
        }

        private static string GenerateCode()
            => "HS" + DateTime.UtcNow.ToString("yyMMdd")
                   + Guid.NewGuid().ToString("N")[..6].ToUpper();

        private static AppointmentResponseDto MapToDto(
            Appointment a) => new()
        {
            Id = a.Id,
            BookingCode = a.BookingCode,
            ServiceId = a.ServiceId,
            Status = a.Status,
            AppointmentDate = a.AppointmentDate,
            Notes = a.Notes,
            CreatedAt = a.CreatedAt,
            ServiceName = a.Service?.Name ?? "",
            ServiceImageUrl = a.Service?.ImageUrl ?? "",
            ServicePrice = a.Service?.Price ?? 0,
            DurationMinutes = a.Service?.DurationMinutes ?? 0,
            StaffId = a.StaffId,
            CustomerName = a.IsGuestBooking ? a.GuestName ?? "" : a.Customer?.FullName ?? "",
            CustomerPhone = a.IsGuestBooking ? a.GuestPhone ?? "" : a.Customer?.Phone ?? "",
            StaffName = a.Staff?.User?.FullName ?? "",
            IsGuestBooking = a.IsGuestBooking,
            GuestName = a.GuestName,
            GuestPhone = a.GuestPhone,
            HasReview = a.Review != null,
        };
    }
}

namespace HairSalonVN.API.Services
{
    using HairSalonVN.API.Services.DTOs.Common;
    using HairSalonVN.API.Services.DTOs.Services;
    using HairSalonVN.API.Services.DTOs.Staff;
    using HairSalonVN.API.Services.Interfaces;

    public class ServiceService : IServiceService
    {
        private readonly IRepository<Service> _repo;
        private readonly SalonDbContext _ctx;

        public ServiceService(IRepository<Service> repo, SalonDbContext ctx)
        {
            _repo = repo;
            _ctx = ctx;
        }

        public async Task<IEnumerable<Service>> GetAllActiveAsync()
            => await _ctx.Services
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

        public Task<Service?> GetByIdAsync(Guid id) => _repo.GetByIdAsync(id);

        public async Task<IEnumerable<object>> GetByServiceStaffAsync(Guid serviceId)
        {
            var staffServices = await _ctx.StaffServices
                .AsNoTracking()
                .Include(ss => ss.Staff)
                .ThenInclude(s => s.User)
                .Include(ss => ss.Staff.WorkingHours)
                .Where(ss => ss.ServiceId == serviceId && ss.Staff.IsAvailable)
                .ToListAsync();

            return staffServices.Select(ss => new
            {
                ss.Staff.Id,
                ss.Staff.User.FullName,
                ss.Staff.Specialty,
                ss.Staff.Bio,
                ss.Staff.AvatarUrl,
                WorkingHours = ss.Staff.WorkingHours.Select(wh => new
                {
                    wh.DayOfWeek,
                    wh.StartTime,
                    wh.EndTime
                })
            });
        }

        public async Task<Service> CreateAsync(ServiceCreateDto dto)
        {
            var entity = new Service
            {
                Name = dto.Name.Trim(),
                Description = dto.Description?.Trim() ?? "",
                ImageUrl = dto.ImageUrl?.Trim() ?? "",
                Price = dto.Price,
                DurationMinutes = dto.DurationMinutes,
                IsActive = true,
            };
            await _repo.AddAsync(entity);
            await _repo.SaveChangesAsync();

            // Gán dịch vụ mới cho tất cả stylist để khách đặt lịch được ngay
            var staffIds = await _ctx.Staff
                .Where(s => s.IsAvailable)
                .Select(s => s.Id)
                .ToListAsync();
            foreach (var staffId in staffIds)
            {
                await _ctx.StaffServices.AddAsync(new Database.Entities.StaffService
                {
                    StaffId = staffId,
                    ServiceId = entity.Id
                });
            }
            await _ctx.SaveChangesAsync();

            return entity;
        }

        public async Task<ApiResponse<Service>> UpdateAsync(Guid id, ServiceUpdateDto dto)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity is null) return ApiResponse<Service>.Fail("Không tìm thấy dịch vụ");

            entity.Name = dto.Name.Trim();
            entity.Description = dto.Description?.Trim() ?? "";
            entity.ImageUrl = dto.ImageUrl?.Trim() ?? "";
            entity.Price = dto.Price;
            entity.DurationMinutes = dto.DurationMinutes;
            entity.IsActive = dto.IsActive;

            _repo.Update(entity);
            await _repo.SaveChangesAsync();
            return ApiResponse<Service>.Ok(entity, "Cập nhật thành công");
        }

        public async Task SoftDeleteAsync(Guid id)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity is null) return;
            entity.IsActive = false;
            _repo.Update(entity);
            await _repo.SaveChangesAsync();
        }
    }

    public class StaffService : IStaffService
    {
        private readonly IRepository<Staff> _staffRepo;
        private readonly IRepository<Database.Entities.StaffService> _staffSvcRepo;
        private readonly IRepository<WorkingHour> _whRepo;
        private readonly SalonDbContext _ctx;

        public StaffService(
            IRepository<Staff> staffRepo,
            IRepository<Database.Entities.StaffService> staffSvcRepo,
            IRepository<WorkingHour> whRepo,
            SalonDbContext ctx)
        {
            _staffRepo = staffRepo;
            _staffSvcRepo = staffSvcRepo;
            _whRepo = whRepo;
            _ctx = ctx;
        }

        public async Task<IEnumerable<Staff>> GetAllAsync()
        {
            return await QueryStaff()
                .Where(s => s.User!.IsActive)
                .OrderBy(s => s.User!.FullName)
                .ToListAsync();
        }

        public async Task<IEnumerable<Staff>> GetByServiceIdAsync(Guid serviceId)
        {
            var staffServices = await _ctx.StaffServices
                .AsNoTracking()
                .Include(ss => ss.Staff)
                .ThenInclude(s => s.User)
                .Include(ss => ss.Staff!)
                .ThenInclude(s => s.WorkingHours)
                .Include(ss => ss.Staff!)
                .ThenInclude(s => s.StaffServices)
                .ThenInclude(x => x.Service)
                .Where(ss => ss.ServiceId == serviceId && ss.Staff != null && ss.Staff.IsAvailable)
                .ToListAsync();

            return staffServices
                .Where(ss => ss.Staff != null)
                .Select(ss => ss.Staff)
                .ToList()!;
        }

        public async Task<Staff?> GetByIdAsync(Guid id) =>
            await QueryStaff()
                .FirstOrDefaultAsync(s => s.Id == id);

        public async Task<Staff?> GetByUserIdAsync(Guid userId) =>
            await QueryStaff()
                .FirstOrDefaultAsync(s => s.UserId == userId);

        private IQueryable<Staff> QueryStaff() =>
            _ctx.Staff
                .AsNoTracking()
                .Include(s => s.User)
                .Include(s => s.WorkingHours)
                .Include(s => s.StaffServices)
                .ThenInclude(ss => ss.Service);

        public async Task<ApiResponse<object>> UpdateWorkingHoursAsync(
            Guid staffId, List<WorkingHourUpdateDto> dto)
        {
            var staff = await _staffRepo.GetByIdAsync(staffId);
            if (staff is null) return ApiResponse<object>.Fail("Không tìm thấy nhân viên");

            var existing = await _whRepo.FindAsync(w => w.StaffId == staffId);
            foreach (var w in existing) _whRepo.Delete(w);

            foreach (var item in dto)
            {
                await _whRepo.AddAsync(new WorkingHour
                {
                    StaffId = staffId,
                    DayOfWeek = item.DayOfWeek,
                    StartTime = item.StartTime,
                    EndTime = item.EndTime,
                });
            }

            await _whRepo.SaveChangesAsync();
            return ApiResponse<object>.Ok(null, "Cập nhật working hours thành công");
        }
    }

    public class EmailService
    {
        private readonly IConfiguration _cfg;
        private readonly ILogger<EmailService> _logger;
        private readonly SalonDbContext _ctx;

        public EmailService(IConfiguration cfg, ILogger<EmailService> logger, SalonDbContext ctx)
        {
            _cfg = cfg;
            _logger = logger;
            _ctx = ctx;
        }

        public async Task SendBookingConfirmationAsync(Appointment appt)
        {
            try
            {
                var host = _cfg["MailSettings:Host"];
                var port = int.Parse(_cfg["MailSettings:Port"]!);
                var from = _cfg["MailSettings:SenderEmail"];
                var name = _cfg["MailSettings:SenderName"];
                var pass = _cfg["MailSettings:Password"];

                if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(pass) || pass == "your-gmail-app-password-here")
                {
                    _logger.LogWarning("Email not configured. Skipping email.");
                    return;
                }

                var customer = appt.CustomerId.HasValue
                    ? await _ctx.Users.FindAsync(appt.CustomerId.Value)
                    : null;
                var staff = await _ctx.Staff.FindAsync(appt.StaffId);
                var service = await _ctx.Services.FindAsync(appt.ServiceId);
                var staffUser = staff != null ? await _ctx.Users.FindAsync(staff.UserId) : null;

                var recipientEmail = appt.IsGuestBooking
                    ? appt.GuestEmail
                    : customer?.Email;
                var recipientName = appt.IsGuestBooking
                    ? appt.GuestName
                    : customer?.FullName;

                if (string.IsNullOrWhiteSpace(recipientEmail)) return;

                var body = $@"
                    <h2>Xin chào {recipientName},</h2>
                    <p>Lịch hẹn của bạn đã được xác nhận!</p>
                    <ul>
                        <li><strong>Dịch vụ:</strong> {service?.Name}</li>
                        <li><strong>Stylist:</strong> {staffUser?.FullName}</li>
                        <li><strong>Thời gian:</strong> {appt.AppointmentDate:dd/MM/yyyy HH:mm}</li>
                        <li><strong>Mã đặt lịch:</strong> {appt.BookingCode}</li>
                    </ul>
                    <p>Vui lòng đến đúng giờ. Cảm ơn bạn!</p>
                    <p><strong>LUXE Hair Salon</strong></p>";

                await SendEmailAsync(recipientEmail, "Xác nhận đặt lịch - " + appt.BookingCode, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send booking confirmation email");
            }
        }

        private async Task SendEmailAsync(string to, string subject, string htmlBody)
        {
            try
            {
                using var client = new MailKit.Net.Smtp.SmtpClient();
                var host = _cfg["MailSettings:Host"]!;
                var port = int.Parse(_cfg["MailSettings:Port"]!);
                var from = _cfg["MailSettings:SenderEmail"]!;
                var name = _cfg["MailSettings:SenderName"]!;
                var pass = _cfg["MailSettings:Password"]!;

                var msg = new MimeKit.MimeMessage();
                msg.From.Add(new MimeKit.MailboxAddress(name, from));
                msg.To.Add(MimeKit.MailboxAddress.Parse(to));
                msg.Subject = subject;
                msg.Body = new MimeKit.TextPart("html") { Text = htmlBody };

                await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(from, pass);
                await client.SendAsync(msg);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To}", to);
            }
        }
    }
}
