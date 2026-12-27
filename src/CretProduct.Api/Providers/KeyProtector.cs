using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Api.Providers;

internal sealed class KeyProtector(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector _protector = dataProtection.CreateProtector("ProviderKeys");

    public string Protect(string key) => _protector.Protect(key);

    public string Unprotect(string protectedKey)
    {
        try
        {
            return _protector.Unprotect(protectedKey);
        }
        catch (CryptographicException exception)
        {
            throw new ProviderException("The stored key cannot be read any more. Enter it again.", exception);
        }
    }
}
