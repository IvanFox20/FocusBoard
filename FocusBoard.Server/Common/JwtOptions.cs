namespace FocusBoard.Server.Common;

public class JwtOptions
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "FocusBoard";
    public string Audience { get; set; } = "FocusBoard";
    public int ExpirationMinutes { get; set; } = 60 * 24 * 7; // 7 дней
}