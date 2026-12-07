using StudentFeeLedger.Application.Abstractions;
using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Domain.Entities;

namespace StudentFeeLedger.Application.Services;

/// <summary>Branches, programs and course fees.</summary>
public sealed class CatalogService(ILedgerStore store, ICatalogCache cache)
{
    private const string BranchesKey = "branches";
    private const string ProgramsKey = "programs";

    public async Task<BranchResponse> CreateBranchAsync(CreateBranchRequest request, CancellationToken ct)
    {
        var name = LedgerRequestValidator.ValidateBranch(request);
        var branch = new Branch { Id = Guid.NewGuid(), Name = name };
        store.Add(branch);
        await store.SaveChangesAsync(ct);
        await cache.InvalidateAsync(BranchesKey);
        return new BranchResponse(branch.Id, branch.Name, branch.BranchCode);
    }

    public Task<IReadOnlyList<BranchResponse>> GetBranchesAsync(CancellationToken ct) =>
        cache.GetOrCreateAsync<IReadOnlyList<BranchResponse>>(BranchesKey, async () =>
            (await store.GetBranchesAsync(ct))
                .Select(x => new BranchResponse(x.Id, x.Name, x.BranchCode)).ToList(), ct);

    public async Task<ProgramResponse> CreateProgramAsync(CreateProgramRequest request, CancellationToken ct)
    {
        var validated = LedgerRequestValidator.ValidateProgram(request);
        var program = new TrainingProgram
        {
            Id = Guid.NewGuid(),
            Name = validated.Name,
            Courses = validated.Courses
                .Select(x => new Course { Id = Guid.NewGuid(), Name = x.Name, Fee = x.Fee!.Value })
                .ToList()
        };
        store.Add(program);
        await store.SaveChangesAsync(ct);
        await cache.InvalidateAsync(ProgramsKey);
        return ToResponse(program);
    }

    public Task<IReadOnlyList<ProgramResponse>> GetProgramsAsync(CancellationToken ct) =>
        cache.GetOrCreateAsync<IReadOnlyList<ProgramResponse>>(ProgramsKey, async () =>
            (await store.GetProgramsAsync(ct)).Select(ToResponse).ToList(), ct);

    public async Task<CourseResponse> UpdateCourseFeeAsync(
        Guid courseId,
        UpdateCourseRequest request,
        CancellationToken ct)
    {
        var fee = LedgerRequestValidator.ValidateCourseFee(request, $"fee-{courseId}");
        await using var transaction = await store.BeginTransactionAsync(ct);
        var course = await store.LockCourseAsync(courseId, ct)
            ?? throw new LedgerException(404, "কোর্সটি পাওয়া যায়নি।");

        course.Fee = fee;
        await store.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await cache.InvalidateAsync(ProgramsKey);
        return new CourseResponse(course.Id, course.Name, course.Fee);
    }

    private static ProgramResponse ToResponse(TrainingProgram program) =>
        new(program.Id, program.Name,
            program.Courses.Select(x => new CourseResponse(x.Id, x.Name, x.Fee)).ToList());
}
