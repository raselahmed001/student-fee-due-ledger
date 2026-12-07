using StudentFeeLedger.Application.Contracts;

namespace StudentFeeLedger.Application.Services;

public static class LedgerRequestValidator
{
    public static string ValidateBranch(CreateBranchRequest? request)
    {
        if (request is null)
        {
            throw new LedgerException(422, "শাখার তথ্য দিতে হবে।");
        }

        return RequiredText(request.Name, "শাখার নাম দিতে হবে।", 120, "branchName");
    }

    public static CreateProgramRequest ValidateProgram(CreateProgramRequest? request)
    {
        if (request is null)
        {
            throw new LedgerException(422, "প্রশিক্ষণ কর্মসূচির তথ্য দিতে হবে।");
        }

        var name = RequiredText(request.Name, "প্রশিক্ষণ কর্মসূচির নাম দিতে হবে।", 160, "programName");
        if (request.Courses is null || request.Courses.Count == 0)
        {
            throw new LedgerException(422, "প্রশিক্ষণ কর্মসূচিতে অন্তত একটি কোর্স যোগ করুন।", "courses");
        }

        var courses = new List<CreateCourseRequest>(request.Courses.Count);
        for (var index = 0; index < request.Courses.Count; index++)
        {
            var course = request.Courses[index];
            if (course is null)
            {
                throw new LedgerException(422, "প্রতিটি কোর্সের তথ্য দিতে হবে।", $"courses[{index}]");
            }

            var courseName = RequiredText(course.Name, "প্রতিটি কোর্সের নাম দিতে হবে।", 120, $"courses[{index}].name");
            if (course.Fee is null)
            {
                throw new LedgerException(422, "কোর্সের ফি দিতে হবে।", $"courses[{index}].fee");
            }

            if (course.Fee.Value < 0)
            {
                throw new LedgerException(422, "কোর্সের ফি ঋণাত্মক হতে পারবে না।", $"courses[{index}].fee");
            }

            courses.Add(new CreateCourseRequest(courseName, course.Fee));
        }

        return new CreateProgramRequest(name, courses);
    }

    public static int ValidateCourseFee(UpdateCourseRequest? request, string fieldName = "fee")
    {
        if (request is null)
        {
            throw new LedgerException(422, "কোর্সের ফি দিতে হবে।", fieldName);
        }

        if (request.Fee is null)
        {
            throw new LedgerException(422, "কোর্সের ফি দিতে হবে।", fieldName);
        }

        if (request.Fee.Value < 0)
        {
            throw new LedgerException(422, "কোর্সের ফি ঋণাত্মক হতে পারবে না।", fieldName);
        }

        return request.Fee.Value;
    }

    public static EnrollStudentRequest ValidateEnrollment(EnrollStudentRequest? request)
    {
        if (request is null)
        {
            throw new LedgerException(422, "ভর্তির তথ্য দিতে হবে।");
        }

        var name = RequiredText(request.Name, "শিক্ষার্থীর নাম দিতে হবে।", 160, "name");
        var mobile = RequiredText(request.Mobile, "শিক্ষার্থীর মোবাইল নম্বর দিতে হবে।", 32, "mobile");
        if (request.BranchId == Guid.Empty)
        {
            throw new LedgerException(422, "শাখা নির্বাচন করুন।", "branchId");
        }

        if (request.ProgramId == Guid.Empty)
        {
            throw new LedgerException(422, "প্রশিক্ষণ কর্মসূচি নির্বাচন করুন।", "programId");
        }

        if (request.CourseIds is null || request.CourseIds.Count == 0 ||
            request.CourseIds.Any(x => x == Guid.Empty) ||
            request.CourseIds.Distinct().Count() != request.CourseIds.Count)
        {
            throw new LedgerException(422, "এক বা একাধিক আলাদা কোর্স নির্বাচন করুন।", "courseIds");
        }

        if (request.DiscountPercent is < 0 or > 100 ||
            decimal.Round(request.DiscountPercent, 2) != request.DiscountPercent)
        {
            throw new LedgerException(422, "ছাড় ০ থেকে ১০০-এর মধ্যে, সর্বোচ্চ দুই দশমিকসহ দিন।", "discountPercent");
        }

        return request with { Name = name, Mobile = mobile };
    }

    public static DateTimeOffset ValidatePayment(CreatePaymentRequest? request, DateTimeOffset now)
    {
        if (request is null)
        {
            throw new LedgerException(422, "জমার তথ্য দিতে হবে।");
        }

        if (request.Amount <= 0)
        {
            throw new LedgerException(422, "জমার অঙ্ক ০ টাকার বেশি হতে হবে।", "amount");
        }

        if (request.BranchId == Guid.Empty)
        {
            throw new LedgerException(422, "যে শাখায় টাকা জমা নেওয়া হয়েছে সেটি নির্বাচন করুন।", "branchId");
        }

        var receivedAt = request.ReceivedAt?.ToUniversalTime() ?? now;
        if (receivedAt > now)
        {
            throw new LedgerException(422, "ভবিষ্যতের সময়ে টাকা জমা নেওয়া যাবে না।", "receivedAt");
        }

        return receivedAt;
    }

    public static string ValidateReversal(ReversePaymentRequest? request)
    {
        if (request is null)
        {
            throw new LedgerException(422, "জমা বাতিলের কারণ লিখুন।");
        }

        return RequiredText(request.Reason, "জমা বাতিলের কারণ লিখুন।", 500, "reason");
    }

    private static string RequiredText(string? value, string error, int maxLength, string fieldName)
    {
        var result = value?.Trim();
        if (string.IsNullOrWhiteSpace(result) || result.Length > maxLength)
        {
            throw new LedgerException(422, error, fieldName);
        }

        return result;
    }
}
