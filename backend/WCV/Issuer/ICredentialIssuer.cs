using WCV.Models;

namespace WCV.Issuer;

public interface ICredentialIssuer
{
    VerifiableCredential Issue(CredentialSubject subject, CredentialStatus status = CredentialStatus.Active);
}