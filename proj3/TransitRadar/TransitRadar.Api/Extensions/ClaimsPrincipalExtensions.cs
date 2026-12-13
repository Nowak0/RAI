using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace TransitRadar.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new UnauthorizedAccessException("Token JWT nie zawiera poprawnego oświadczenia 'sub'.");
    }
}
