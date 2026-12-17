using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Backend.Controllers.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        string? value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (Guid.TryParse(value, out Guid userId))
        {
            return userId;
        }

        return null;
    }
}
