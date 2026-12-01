namespace WCV.Issuer;

public class IssuerOptions
{
    public const string SectionName = "Issuer";

    public string Did { get; set; } = string.Empty;
    public string KeyId { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}