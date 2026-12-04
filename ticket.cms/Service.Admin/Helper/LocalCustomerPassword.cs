using System.Globalization;
using System.Security.Cryptography;

namespace Service.Admin.Helper;

// Local customer credentials are independent of staff authentication and Library API.
public static class LocalCustomerPassword
{
    private const int Iterations = 600000;
    private const int SaltLength = 16;
    private const int KeyLength = 32;

    public static string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeyLength);
        return string.Join('$', "pbkdf2-sha256", "v1", Iterations.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(salt), Convert.ToBase64String(key));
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
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) || iterations != Iterations)
        {
            return false;
        }
        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[3]);
            expected = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            return false;
        }
        if (salt.Length != SaltLength || expected.Length != KeyLength)
        {
            return false;
        }
        if (Convert.ToBase64String(salt) != parts[3] || Convert.ToBase64String(expected) != parts[4])
        {
            return false;
        }
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, KeyLength);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
