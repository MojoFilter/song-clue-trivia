using Npgsql;
using SongClue.Core.Data;

namespace SongClue.Core.Tests;

public class PostgresConnectionStringTests
{
    [Fact]
    public void Standard_ado_net_connection_string_passes_through_unchanged()
    {
        const string input = "Host=localhost;Database=songclue;Username=postgres;Password=postgres";

        Assert.Equal(input, PostgresConnectionString.Normalize(input));
    }

    [Fact]
    public void Neon_uri_with_sslmode_and_channel_binding_converts_cleanly()
    {
        const string neonUri =
            "postgresql://neondb_owner:secret123@ep-example-12345.us-east-2.aws.neon.tech/neondb?sslmode=require&channel_binding=require";

        var normalized = PostgresConnectionString.Normalize(neonUri);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal("ep-example-12345.us-east-2.aws.neon.tech", builder.Host);
        Assert.Equal("neondb", builder.Database);
        Assert.Equal("neondb_owner", builder.Username);
        Assert.Equal("secret123", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void Url_encoded_credentials_are_decoded()
    {
        const string uri = "postgresql://user%2B1:p%40ss%3Aword@db.example.com/trivia";

        var builder = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Normalize(uri));

        Assert.Equal("user+1", builder.Username);
        Assert.Equal("p@ss:word", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void Postgres_scheme_and_explicit_port_are_preserved()
    {
        const string uri = "postgres://admin:pw@db.example.com:6543/songclue?sslmode=verify-full";

        var builder = new NpgsqlConnectionStringBuilder(PostgresConnectionString.Normalize(uri));

        Assert.Equal("db.example.com", builder.Host);
        Assert.Equal(6543, builder.Port);
        Assert.Equal("songclue", builder.Database);
        Assert.Equal(SslMode.VerifyFull, builder.SslMode);
    }
}
