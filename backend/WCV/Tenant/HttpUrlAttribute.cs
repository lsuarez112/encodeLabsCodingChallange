using System.ComponentModel.DataAnnotations;

namespace WCV.Tenant;

// URL absoluta con esquema http o https (decisión 8). [Url] de .NET acepta también ftp.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class HttpUrlAttribute() : ValidationAttribute("Debe ser una URL absoluta http o https.")
{
    public override bool IsValid(object? value)
        => value is null // de la ausencia se ocupa [Required]
           || (value is string s
               && Uri.TryCreate(s, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));
}
