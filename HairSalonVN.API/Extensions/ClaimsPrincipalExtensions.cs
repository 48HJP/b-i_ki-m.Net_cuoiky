using System.Security.Claims;

namespace HairSalonVN.API.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetId(this ClaimsPrincipal u)
            => Guid.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException());

        public static bool TryGetId(this ClaimsPrincipal u, out Guid id)
        {
            var value = u.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out id);
        }

        public static string GetRoleOrEmpty(this ClaimsPrincipal u)
            => u.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        public static string GetEmail(this ClaimsPrincipal u)
            => u.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        public static string GetFullName(this ClaimsPrincipal u)
            => u.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

        public static string GetRole(this ClaimsPrincipal u)
            => u.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
    }

}
