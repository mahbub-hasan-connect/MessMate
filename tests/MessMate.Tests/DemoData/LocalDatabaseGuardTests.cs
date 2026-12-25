using MessMate.DemoData;

namespace MessMate.Tests.DemoData;

public class LocalDatabaseGuardTests
{
    [Theory]
    [InlineData(@"Server=.;Database=MessMateDb;Trusted_Connection=True")]
    [InlineData(@"Server=.\SQLEXPRESS;Database=MessMateDb")]
    [InlineData(@"Data Source=(localdb)\MSSQLLocalDB;Database=MessMateDb")]
    [InlineData("Server=tcp:localhost,1433;Database=MessMateDb")]
    [InlineData(@"Server=my-pc\SQLEXPRESS;Database=MessMateDb")]
    [InlineData("Host=127.0.0.1;Database=messmate")]
    public void This_computer_is_allowed(string connectionString) =>
        Assert.True(LocalDatabaseGuard.IsLocal(connectionString, "MY-PC"));

    [Theory]
    [InlineData("Server=tcp:messmate.database.windows.net,1433;Database=MessMateDb")]
    [InlineData("Host=ep-demo.neon.tech;Database=messmate")]
    [InlineData("Server=localhost.example.com;Database=MessMateDb")]
    [InlineData(@"Server=OTHER-PC\SQLEXPRESS;Database=MessMateDb")]
    [InlineData("Database=MessMateDb")]
    public void Any_other_server_is_refused(string connectionString) =>
        Assert.False(LocalDatabaseGuard.IsLocal(connectionString, "MY-PC"));
}
