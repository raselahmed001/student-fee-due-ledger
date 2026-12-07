using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(postgresConnection));
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "StudentFeeLedger:";
        });
        services.AddScoped<ILedgerService, StudentFeeLedgerService>();
        return services;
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
