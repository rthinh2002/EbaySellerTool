using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace EbaySellerTool.Storage;

/// <summary>Encrypts secrets such as API keys with Windows DPAPI, so only the current Windows user can read them back.</summary>
[SupportedOSPlatform("windows")]
public static class ProtectedSecrets
{
    public static string Protect(string secret) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), optionalEntropy: null, DataProtectionScope.CurrentUser));

    public static string Unprotect(string protectedSecret) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedSecret), optionalEntropy: null, DataProtectionScope.CurrentUser));
}
