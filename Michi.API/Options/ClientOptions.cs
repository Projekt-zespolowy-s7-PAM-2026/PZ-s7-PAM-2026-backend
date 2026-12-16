using System.ComponentModel.DataAnnotations;

namespace Michi.API.Options
{
    public sealed class ClientOptions
    {
        public const string SectionName = "Client";

        [Required]
        [Url]
        public string BaseUrl { get; init; } = string.Empty;
    }
}
