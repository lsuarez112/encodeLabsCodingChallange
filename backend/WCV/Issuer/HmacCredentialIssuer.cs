using Microsoft.Extensions.Options;
using WCV.Models;

using System.Security.Cryptography;
using System.Text;
using WCV.Serialization;

namespace WCV.Issuer;

public class HmacCredentialIssuer(IOptions<IssuerOptions> options, TimeProvider timeProvider) : ICredentialIssuer
{

    private static readonly string[] CredentialTypes = ["VerifiableCredential", "SocioCredential"];

    public VerifiableCredential Issue(CredentialSubject subject, CredentialStatus status = CredentialStatus.Active)
    {
        var config = options.Value;
        var validFrom = TruncateToSeconds(timeProvider.GetUtcNow());

        var unsigned = new UnsignedCredential
        {
            CredentialStatus = status,
            CredentialSubject = subject,
            Id = $"{config.BaseUrl}/{Guid.NewGuid()}",
            Issuer = config.Did,
            Type = CredentialTypes,
            ValidFrom = validFrom,
            ValidUntil = validFrom.AddYears(1)
        };

        var canonical = CanonicalJson.Serialize(unsigned);
        var signature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(config.SecretKey),
            Encoding.UTF8.GetBytes(canonical));

        return new VerifiableCredential
        {
            CredentialStatus = unsigned.CredentialStatus,
            CredentialSubject = unsigned.CredentialSubject,
            Id = unsigned.Id,
            Issuer = unsigned.Issuer,
            Type = unsigned.Type,
            ValidFrom = unsigned.ValidFrom,
            ValidUntil = unsigned.ValidUntil,
            Proof = new Proof
            {
                Type = "HMAC-SHA256",
                Created = validFrom,
                VerificationMethod = config.KeyId,
                ProofValue = Convert.ToBase64String(signature)
            }
        };
    }

    private static DateTimeOffset TruncateToSeconds(DateTimeOffset value)
        => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
}