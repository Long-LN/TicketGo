using APIs.AppCheckIn.Helpers;
using Xunit;

namespace WebSecurityChecks;

public sealed class LocalGateRateTests
{
    [Fact]
    public void Successful_staff_logins_do_not_exhaust_the_failure_budget()
    {
        var limiter = new LocalGateLoginLimiter();
        for (var i = 0; i < 12; i++)
        {
            Assert.True(limiter.Allow("staff", "127.0.0.1"));
            limiter.Succeeded("staff", "127.0.0.1");
        }
        for (var i = 0; i < 5; i++) Assert.True(limiter.Allow("staff", "127.0.0.1"));
        Assert.False(limiter.Allow("staff", "127.0.0.1"));
    }
    [Fact]
    public void Account_budget_cannot_be_bypassed_by_varying_source_address_or_case()
    {
        var limiter = new LocalGateLoginLimiter();
        for (var i = 0; i < 5; i++) Assert.True(limiter.Allow("staff", "address" + i));
        Assert.False(limiter.Allow("STAFF", "other-address"));
    }
    [Fact]
    public void IP_failure_budget_is_retained_when_another_account_logs_in_successfully()
    {
        var limiter = new LocalGateLoginLimiter();
        for (var i = 0; i < 4; i++) Assert.True(limiter.Allow("bad" + i, "same-address"));
        Assert.True(limiter.Allow("good", "same-address"));
        limiter.Succeeded("good", "same-address");
        Assert.True(limiter.Allow("one-more", "same-address"));
        Assert.False(limiter.Allow("another", "same-address"));
    }
}
