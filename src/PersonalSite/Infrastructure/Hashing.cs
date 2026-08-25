using System.Security.Cryptography;
using System.Text;

namespace PersonalSite.Infrastructure;

/// <summary>Privacy helpers: raw identifiers are never stored, only their salted hashes.</summary>
public static class Hashing
{
    public static string Sha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value ?? string.Empty));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
