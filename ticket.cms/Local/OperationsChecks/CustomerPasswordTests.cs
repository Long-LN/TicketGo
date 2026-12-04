using Service.Admin.Helper;
using Xunit;

namespace OperationsChecks;

public class CustomerPasswordTests
{
    [Fact]
    public void HashUsesIndependentSaltAndPreservesExactPasswordCharacters()
    {
        const string password = " Local fixture password! ";
        var first = LocalCustomerPassword.Hash(password);
        var second = LocalCustomerPassword.Hash(password);
        Assert.NotEqual(first, second);
        Assert.InRange(first.Length, 1, 255);
        Assert.StartsWith("pbkdf2-sha256$v1$600000$", first);
        Assert.True(LocalCustomerPassword.Verify(password, first));
        Assert.True(LocalCustomerPassword.Verify(password, second));
        Assert.False(LocalCustomerPassword.Verify(password.Trim(), first));
        Assert.False(LocalCustomerPassword.Verify("wrong password", first));
    }

    [Fact]
    public void VerifyMatchesIndependentPythonPbkdf2Vector()
    {
        var salt = Convert.ToBase64String(Enumerable.Range(0, 16).Select(value => (byte)value).ToArray());
        var key = Convert.ToBase64String(Convert.FromHexString("6d01336052e5ef808c21a484a366b2510916017a7dbf3d1a372716d77eeb5c83"));
        Assert.True(LocalCustomerPassword.Verify("Local fixture password!", "pbkdf2-sha256$v1$600000$" + salt + "$" + key));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plaintext")]
    [InlineData("5f4dcc3b5aa765d61d8327deb882cf99")]
    [InlineData("pbkdf2-sha256$v2$600000$invalid$invalid")]
    [InlineData("pbkdf2-sha256$v1$1$invalid$invalid")]
    [InlineData("pbkdf2-sha256$v1$2147483647$invalid$invalid")]
    [InlineData("pbkdf2-sha256$v1$600000$invalid$invalid")]
    public void VerifyRejectsMalformedUnsupportedOrDowngradedFormats(string encoded)
    {
        Assert.False(LocalCustomerPassword.Verify("Local fixture password!", encoded));
    }
}
