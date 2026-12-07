using StudentFeeLedger.Application.Contracts;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Tests;

public sealed class LedgerRequestValidatorTests
{
    [Fact]
    public void Validate_TrimsProgramAndCourseNames()
    {
        var result = LedgerRequestValidator.ValidateProgram(
            new CreateProgramRequest("  Spring Batch  ", [new CreateCourseRequest("  Backend  ", 100)]));

        Assert.Equal("Spring Batch", result.Name);
        Assert.Equal("Backend", result.Courses[0].Name);
    }

    [Theory]
    [InlineData("", "প্রশিক্ষণ কর্মসূচির নাম দিতে হবে।")]
    [InlineData("  ", "প্রশিক্ষণ কর্মসূচির নাম দিতে হবে।")]
    public void Validate_RejectsBlankProgramName(string name, string expectedMessage)
    {
        var exception = Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateProgram(new CreateProgramRequest(name, [new CreateCourseRequest("Course", 100)])));

        Assert.Equal(422, exception.StatusCode);
        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public void Validate_RejectsEmptyCourseList()
    {
        Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateProgram(new CreateProgramRequest("Program", [])));
    }

    [Fact]
    public void Validate_RejectsNullCourseEntry()
    {
        var courses = new List<CreateCourseRequest> { null! };

        Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateProgram(new CreateProgramRequest("Program", courses)));
    }

    [Fact]
    public void Validate_RejectsNegativeCourseFee()
    {
        Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateProgram(new CreateProgramRequest("Program", [new CreateCourseRequest("Course", -1)])));
    }

    [Fact]
    public void Validate_RejectsMissingCourseFee()
    {
        var exception = Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateProgram(new CreateProgramRequest("Program", [new CreateCourseRequest("Course", null)])));

        Assert.Equal("courses[0].fee", exception.FieldName);
    }

    [Fact]
    public void ValidateCourseFee_RejectsMissingValue()
    {
        var exception = Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateCourseFee(new UpdateCourseRequest(null)));

        Assert.Equal("fee", exception.FieldName);
    }

    [Fact]
    public void ValidateBranch_TrimsName()
    {
        Assert.Equal("Dhaka", LedgerRequestValidator.ValidateBranch(new CreateBranchRequest(" Dhaka ")));
    }

    [Fact]
    public void ValidateCourseFee_RejectsNegativeValue()
    {
        Assert.Throws<LedgerException>(() => LedgerRequestValidator.ValidateCourseFee(new UpdateCourseRequest(-1)));
    }

    [Fact]
    public void ValidateEnrollment_RejectsDiscountAboveOneHundred()
    {
        var request = new EnrollStudentRequest(
            "Student", "01700000000", Guid.NewGuid(), Guid.NewGuid(), [Guid.NewGuid()], 100.01m);

        Assert.Throws<LedgerException>(() => LedgerRequestValidator.ValidateEnrollment(request));
    }

    [Fact]
    public void ValidatePayment_RejectsZeroAmount()
    {
        var request = new CreatePaymentRequest(Guid.NewGuid(), 0, null);

        var exception = Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidatePayment(request, DateTimeOffset.UtcNow));
        Assert.Equal("amount", exception.FieldName);
    }

    [Fact]
    public void ValidatePayment_RejectsFutureReceivedAt()
    {
        var now = new DateTimeOffset(2026, 12, 7, 0, 0, 0, TimeSpan.Zero);
        var request = new CreatePaymentRequest(Guid.NewGuid(), 100, now.AddMinutes(1));

        Assert.Throws<LedgerException>(() => LedgerRequestValidator.ValidatePayment(request, now));
    }

    [Fact]
    public void ValidateReportDate_RejectsMissingOrOutOfRangeDate()
    {
        Assert.Throws<LedgerException>(() => LedgerRequestValidator.ValidateReportDate(null));
        Assert.Throws<LedgerException>(() => LedgerRequestValidator.ValidateReportDate(DateOnly.MinValue));
        Assert.Throws<LedgerException>(() => LedgerRequestValidator.ValidateReportDate(DateOnly.MaxValue));
        Assert.Equal(new DateOnly(2026, 12, 7),
            LedgerRequestValidator.ValidateReportDate(new DateOnly(2026, 12, 7)));
    }

    [Fact]
    public void ValidateReversal_RejectsBlankReason()
    {
        Assert.Throws<LedgerException>(() =>
            LedgerRequestValidator.ValidateReversal(new ReversePaymentRequest("  ")));
    }
}
