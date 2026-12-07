using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;
using StudentFeeLedger.Infrastructure.Caching;
using StudentFeeLedger.Infrastructure.Persistence;

namespace StudentFeeLedger.Tests;

public sealed record LedgerServices(
    CatalogService Catalog,
    StudentService Students,
    PaymentService Payments,
    ReportService Reports);

/// <summary>A throwaway database. Every call gets its own context, as separate HTTP requests would.</summary>
public sealed class LedgerDatabase : IAsyncLifetime
{
    private readonly IDistributedCache cache =
        new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

    private DbContextOptions<AppDbContext>? options;

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable);
        if (string.IsNullOrWhiteSpace(server))
        {
            return;
        }

        var connection = new NpgsqlConnectionStringBuilder(server)
        {
            Database = $"ledger_test_{Guid.NewGuid():N}",
            MaxPoolSize = 20,
            Timeout = 60
        };
        options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection.ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (options is null)
        {
            return;
        }

        await using var db = new AppDbContext(options);
        await db.Database.EnsureDeletedAsync();
    }

    public async Task<T> Run<T>(Func<LedgerServices, Task<T>> work)
    {
        await using var db = new AppDbContext(options!);
        var store = new EfLedgerStore(db);
        return await work(new LedgerServices(
            new CatalogService(store, new RedisCatalogCache(cache, NullLogger<RedisCatalogCache>.Instance)),
            new StudentService(store),
            new PaymentService(store),
            new ReportService(store)));
    }

    public async Task<(BranchResponse Branch, ProgramResponse Program)> CreateCatalog(int fee)
    {
        var branch = await Run(x => x.Catalog.CreateBranchAsync(new CreateBranchRequest("Branch"), default));
        var program = await Run(x => x.Catalog.CreateProgramAsync(
            new CreateProgramRequest("Program", [new CreateCourseRequest("Course", fee)]), default));
        return (branch, program);
    }

    public Task<EnrollStudentResponse> Enroll(BranchResponse branch, ProgramResponse program) =>
        Run(x => x.Students.EnrollAsync(
            new EnrollStudentRequest("Student", "01700000000", branch.Id, program.Id, [program.Courses[0].Id], 0),
            default));

    public Task<PaymentResponse> Pay(Guid studentId, Guid branchId, int amount, DateTimeOffset? at = null) =>
        Run(x => x.Payments.CreateAsync(studentId, new CreatePaymentRequest(branchId, amount, at), default));

    /// <summary>The HTTP status the API would return for the operation.</summary>
    public static async Task<int> StatusOf(Task operation)
    {
        try
        {
            await operation;
            return 200;
        }
        catch (LedgerException exception)
        {
            return exception.StatusCode;
        }
    }
}
