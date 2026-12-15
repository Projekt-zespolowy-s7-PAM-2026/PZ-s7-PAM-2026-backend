using System.ComponentModel.DataAnnotations;

namespace Michi.API.Options
{
    public sealed class JwtOptions
    {
        public const string SectionName = "Jwt";

        [Required]
        [MinLength(32)]
        public string Key { get; init; } = string.Empty;

        [Required]
        public string Issuer { get; init; } = string.Empty;

        [Required]
        public string Audience { get; init; } = string.Empty;

        [Range(1, 168)]
        public int ExpirationHours { get; init; } = 24;
    }
}
