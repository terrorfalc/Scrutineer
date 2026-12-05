namespace Scrutineer.Web.Tests.Infrastructure;

public class IdentitySetupTests
{
    [Test]
    public void Test_database_has_both_users()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();
        Assert.That(ctx.Users.Select(u => u.Id).ToList(), Is.EquivalentTo(new[] { TestDatabase.UserA, TestDatabase.UserB }));
    }
}
