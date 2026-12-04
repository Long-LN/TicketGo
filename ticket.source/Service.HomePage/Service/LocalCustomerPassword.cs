using System.Globalization;
using System.Security.Cryptography;

namespace Service.HomePage.Service;

// Same versioned format as the independent CMS repository; no staff/Library credentials.
public static class LocalCustomerPassword
{
    public static string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var salt = RandomNumberGenerator.GetBytes(16);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);
        return string.Join('$', "pbkdf2-sha256", "v1", "600000", Convert.ToBase64String(salt), Convert.ToBase64String(key));
    }

    public static bool Verify(string password, string encoded)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(encoded) || encoded.Length > 255)
        {
            return false;
        }
        var parts = encoded.Split('$');
        if (parts.Length != 5 || parts[0] != "pbkdf2-sha256" || parts[1] != "v1")
        {
            return false;
        }
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) || iterations != 600000)
        {
            return false;
        }
        try
        {
            var salt = Convert.FromBase64String(parts[3]);
            var expected = Convert.FromBase64String(parts[4]);
            if (salt.Length != 16 || expected.Length != 32 || Convert.ToBase64String(salt) != parts[3] || Convert.ToBase64String(expected) != parts[4])
            {
                return false;
            }
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
