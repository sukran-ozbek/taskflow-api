using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TaskFlow.Application.Abstractions;

namespace TaskFlow.Api.Infrastructure;

/// <summary>Reads the user id from the validated JWT on the current request.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            var value = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                        ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(value, out var id)
                ? id
                : throw new UnauthorizedAccessException("No authenticated user on this request.");
        }
    }
}
