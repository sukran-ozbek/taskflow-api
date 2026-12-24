using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; init; } = "TaskFlow";
    [Required] public string Audience { get; init; } = "TaskFlow";

    /// <summary>HMAC-SHA256 key. Must be at least 32 characters; never commit a real one.</summary>
    [Required, MinLength(32)] public string SigningKey { get; init; } = string.Empty;

    [Range(1, 1440)] public int ExpiryMinutes { get; init; } = 60;
}
