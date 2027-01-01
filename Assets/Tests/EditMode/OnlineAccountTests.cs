using NUnit.Framework;

public class OnlineAccountTests
{
    // The example of RFC 7636.
    [Test]
    public void TheChallengeMatchesTheStandard() =>
        Assert.That(OnlineAccount.GetChallenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"), Is.EqualTo("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM"));
}
