using System.ComponentModel.DataAnnotations;

namespace GameNight.Api.Auth;

public class JwtOptions
{
    /// <summary>
    /// The secret that signs every token. Anyone who knows it can log in as anyone, so it only comes from
    /// the environment. HMAC-SHA256 needs at least 256 bits, which is 32 characters.
    /// </summary>
    [Required, MinLength(32, ErrorMessage = "Jwt:Key must be at least 32 characters. Set Jwt__Key.")]
    public string Key { get; set; } = "";

    [Required] public string Issuer { get; set; } = "";
    [Required] public string Audience { get; set; } = "";
    [Range(1, 60 * 24 * 7)] public int ExpiryMinutes { get; set; } = 480;
}
