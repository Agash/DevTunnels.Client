namespace DevTunnels.Client.Account;

/// <summary>A certificate in the Windows certificate store.</summary>
/// <param name="storePath">The store, such as <c>CurrentUser/My</c>.</param>
/// <param name="subjectName">The certificate's subject.</param>
public sealed class StoredCertificate(string storePath, string subjectName)
    : ServicePrincipalCredential
{
    /// <summary>Gets the store.</summary>
    public string StorePath { get; } = storePath;

    /// <summary>Gets the certificate's subject.</summary>
    public string SubjectName { get; } = subjectName;
}
