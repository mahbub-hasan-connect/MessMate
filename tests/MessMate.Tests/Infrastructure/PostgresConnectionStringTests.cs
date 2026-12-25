using MessMate.Infrastructure.Persistence;
using Npgsql;

namespace MessMate.Tests.Infrastructure;

public class PostgresConnectionStringTests
{
    [Fact]
    public void A_link_from_a_cloud_database_is_translated()
    {
        var result = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Parse(
            "postgresql://owner:p%40ss%3Aword@ep-cool-1.ap-southeast-1.aws.neon.tech/neondb?sslmode=verify-full&channel_binding=require"));

        Assert.Equal("ep-cool-1.ap-southeast-1.aws.neon.tech", result.Host);
        Assert.Equal(5432, result.Port);
        Assert.Equal("neondb", result.Database);
        Assert.Equal("owner", result.Username);
        Assert.Equal("p@ss:word", result.Password);
        Assert.Equal(SslMode.VerifyFull, result.SslMode);
        Assert.Equal(ChannelBinding.Require, result.ChannelBinding);
    }

    [Fact]
    public void The_normal_form_still_works()
    {
        var result = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Parse(
            "Host=localhost;Port=5433;Database=messmate;Username=postgres;Password=secret"));

        Assert.Equal("localhost", result.Host);
        Assert.Equal(5433, result.Port);
        Assert.Equal("secret", result.Password);
    }

    [Theory]
    [InlineData(@"Server=.\SQLEXPRESS;Database=MessMateDb;Trusted_Connection=True;TrustServerCertificate=True")]
    [InlineData("postgresql://")]
    [InlineData("just some text")]
    public void Anything_else_is_refused_without_repeating_it(string value)
    {
        var error = Assert.Throws<InvalidOperationException>(() => PostgresConnectionString.Parse(value));

        Assert.Contains("not a PostgreSQL one", error.Message);
        Assert.DoesNotContain("SQLEXPRESS", error.Message);
    }
}
