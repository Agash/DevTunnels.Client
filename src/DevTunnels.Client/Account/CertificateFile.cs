namespace DevTunnels.Client.Account;

/// <summary>A certificate in a file.</summary>
/// <param name="path">The file.</param>
/// <param name="password">Its password, if it has one.</param>
public sealed class CertificateFile(string path, string? password = null)
    : ServicePrincipalCredential
{
    /// <summary>Gets the file.</summary>
    public string Path { get; } = path;

    /// <summary>Gets its password, if it has one.</summary>
    public string? Password { get; } = password;
}
