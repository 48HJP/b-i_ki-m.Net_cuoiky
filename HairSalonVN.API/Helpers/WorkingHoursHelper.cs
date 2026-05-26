using HairSalonVN.Database.Entities;

namespace HairSalonVN.API.Helpers;

public static class WorkingHoursHelper
{
    public static (TimeSpan Start, TimeSpan End) Resolve(
        WorkingHour? wh, int dayOfWeek)
    {
        if (wh is not null)
            return (wh.StartTime, wh.EndTime);

        if (dayOfWeek == 0)
            return (TimeSpan.FromHours(9), TimeSpan.FromHours(17));

        return (TimeSpan.FromHours(8), TimeSpan.FromHours(18));
    }
}
