using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Infrastructure.Persistence;
using StudentFeeLedger.Infrastructure.Services;

namespace StudentFeeLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var postgresConnection = configuration.GetConnectionString("Postgres")
            ?? "Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres";
        var redisConnection = configuration["Redis:ConnectionString"] ?? "localhost:6379";

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(LimitPoolSize(postgresConnection)));
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "StudentFeeLedger:";
        });
        services.AddScoped<ILedgerService, StudentFeeLedgerService>();
        return services;
    }

    // PostgreSQL allows 100 connections by default, which Npgsql's default pool (also 100) lets a single
    // instance use up. A smaller pool makes extra requests wait for a connection instead of failing.
    private static string LimitPoolSize(string connectionString)
    {
        var supplied = new DbConnectionStringBuilder { ConnectionString = connectionString };
        if (supplied.ContainsKey("Maximum Pool Size") || supplied.ContainsKey("Max Pool Size"))
        {
            return connectionString;
        }

        return new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = 30, Timeout = 60 }.ConnectionString;
    }

    public static async Task MigrateInfrastructureAsync(
        this IServiceProvider services,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(ct);
    }
}
