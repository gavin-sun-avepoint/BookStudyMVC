namespace BookSystemMVC.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "BookSystemMVC";

    public string Audience { get; set; } = "BookSystemMVC.Client";

    public string SigningKey { get; set; } = "BookSystemMVC.Jwt.Signing.Key.2026.Safe.Length";

    public int ExpirationMinutes { get; set; } = 180;
}