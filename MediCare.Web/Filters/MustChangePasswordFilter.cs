using Microsoft.AspNetCore.Http;

namespace MediCare.Web.Filters;

public static class MustChangePasswordPolicy
{
    public static bool ShouldRedirect(bool mustChangePassword, PathString path) =>
        mustChangePassword && !IsStaticAsset(path) &&
        !path.Equals("/Account/ChangePassword", StringComparison.OrdinalIgnoreCase) &&
        !path.Equals("/Account/Logout", StringComparison.OrdinalIgnoreCase) &&
        !path.Equals("/Language/Set", StringComparison.OrdinalIgnoreCase);

    public static bool IsStaticAsset(PathString path) =>
        path.StartsWithSegments("/css", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/js", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/lib", StringComparison.OrdinalIgnoreCase) ||
        path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase) ||
        IsRootStyleBundle(path);

    // Only the root bundle (/MediCare.Web.styles.css). A deeper path ending in .styles.css is a routed action
    // ({controller}/{action}/{id}), so a suffix match would let it skip the session guard.
    private static bool IsRootStyleBundle(PathString path) =>
        path.Value is { } value &&
        value.LastIndexOf('/') == 0 &&
        value.EndsWith(".styles.css", StringComparison.OrdinalIgnoreCase);
}
