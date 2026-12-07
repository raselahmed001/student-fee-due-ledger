namespace StudentFeeLedger.Tests;

/// <summary>A test that needs a real PostgreSQL server; skipped unless one is configured.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to a PostgreSQL connection string to run this test.";
        }
    }
}
