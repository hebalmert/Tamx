using System.Security.Claims;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.AppFront.Helper;

public static class DashboardRoute
{
    public static string For(ClaimsPrincipal user)
    {
        var roles = user.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "role")
            .Select(c => c.Value)
            .ToList();

        bool Has(string role) => roles.Any(x => string.Equals(x, role, StringComparison.OrdinalIgnoreCase));

        if (Has("Admin")) return "/saas-dashboard";
        if (Has(UserType.Client.ToString())) return "/client-dashboard";
        if (Has(UserType.Technician.ToString())) return "/tech-dashboard";

        return "/dashboard";
    }
}
