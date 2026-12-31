using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;

namespace GreensLocalPartyWebsite.Extensions;

public static class EventVisibilityExtensions
{
    public static string GetDisplayName(this EventVisibility visibility)
    {
        var member = typeof(EventVisibility).GetMember(visibility.ToString()).FirstOrDefault();
        var displayAttribute = member?.GetCustomAttribute<DisplayAttribute>();
        return displayAttribute?.GetName() ?? visibility.ToString();
    }

    public static IReadOnlyList<string> GetAllowedRoleNames(this Event @event)
    {
        if (string.IsNullOrWhiteSpace(@event.AllowedRoles))
        {
            return [];
        }

        return @event.AllowedRoles
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(role => role, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool CanBeViewedBy(this Event @event, ClaimsPrincipal user, bool includeUnlisted = false)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        return @event.Visibility switch
        {
            EventVisibility.Public => true,
            EventVisibility.Unlisted => includeUnlisted,
            EventVisibility.Restricted => @event.GetAllowedRoleNames().Any(user.IsInRole),
            _ => false
        };
    }
}
