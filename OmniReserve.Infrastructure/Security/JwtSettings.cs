namespace OmniReserve.Infrastructure.Security;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";
    public string Secret { get; init; } = null!;

}