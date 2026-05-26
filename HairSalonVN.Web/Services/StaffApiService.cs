using HairSalonVN.Web.Models.Booking;
using HairSalonVN.Web.Models.Shared;

namespace HairSalonVN.Web.Services
{
    public class StaffApiService : ApiClientBase
    {
        public StaffApiService(HttpClient http, IHttpContextAccessor ctx)
            : base(http, ctx) { }

        public Task<ApiResponse<StaffDetailViewModel>?> GetMeAsync()
            => GetAsync<StaffDetailViewModel>("staff/me");

        public Task<ApiResponse<StaffDetailViewModel>?> GetByIdAsync(Guid id)
            => GetAsync<StaffDetailViewModel>($"staff/{id}");

        public Task<ApiResponse<object>?> UpdateWorkingHoursAsync(
            Guid staffId, IEnumerable<WorkingHourUpdateModel> hours)
            => PutAsync<object>($"staff/{staffId}/working-hours",
                hours.Select(h => new
                {
                    h.DayOfWeek,
                    StartTime = ParseTime(h.StartTime),
                    EndTime = ParseTime(h.EndTime)
                }));

        private static TimeSpan ParseTime(string value)
        {
            if (TimeSpan.TryParse(value, out var ts))
                return ts;
            if (value.Length == 5 && value[2] == ':')
                return TimeSpan.Parse(value + ":00");
            return TimeSpan.FromHours(8);
        }
    }

    public class WorkingHourUpdateModel
    {
        public int DayOfWeek { get; set; }
        public string StartTime { get; set; } = "08:00";
        public string EndTime { get; set; } = "20:00";
    }
}
