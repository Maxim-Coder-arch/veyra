using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Backend.Controllers.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }

    public static Guid? GetSessionId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("sid");
        return Guid.TryParse(value, out var sessionId) ? sessionId : null;
    }
}
