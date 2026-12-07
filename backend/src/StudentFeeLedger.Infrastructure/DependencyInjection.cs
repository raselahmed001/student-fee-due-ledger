using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StackExchange.Redis;
using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Infrastructure.Caching;
using StudentFeeLedger.Infrastructure.Persistence;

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
            // Redis is only a cache, so give up quickly when it is unreachable.
            var redis = ConfigurationOptions.Parse(redisConnection);
            redis.AbortOnConnectFail = false;
            redis.ConnectTimeout = 1000;
            redis.AsyncTimeout = 1000;
            redis.BacklogPolicy = BacklogPolicy.FailFast;
            options.ConfigurationOptions = redis;
            options.InstanceName = "StudentFeeLedger:";
        });
        services.AddScoped<ILedgerStore, EfLedgerStore>();
        services.AddScoped<ICatalogCache, RedisCatalogCache>();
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
        var creator = db.GetService<IRelationalDatabaseCreator>();
        if (!await creator.ExistsAsync(ct))
        {
            try
            {
                await creator.CreateAsync(ct);
            }
            catch (PostgresException exception) when (
                exception.SqlState is PostgresErrorCodes.DuplicateDatabase or PostgresErrorCodes.UniqueViolation)
            {
                // Another instance created the database first.
            }
        }

        // Several instances may start together; the advisory lock lets only one migrate at a time.
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock(727274)", ct);
            await db.Database.MigrateAsync(ct);
        }
        finally
        {
            // Closing alone returns the connection to the pool, so release the lock explicitly.
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock_all()", CancellationToken.None);
            await db.Database.CloseConnectionAsync();
        }
    }
}
