using Microsoft.AspNetCore.Mvc;

namespace StudentFeeLedger.Api.Middleware;

/// <summary>Replaces the framework's English model-binding errors with field errors a cashier can read.</summary>
public static class InvalidInputResponse
{
    public static IActionResult Create(ActionContext context)
    {
        var fields = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => entry.Key.StartsWith("$.", StringComparison.Ordinal) ? entry.Key[2..] : entry.Key)
            .ToList();

        // A body that fails to parse also reports the whole "request" parameter; keep only the specific field.
        var specific = fields.Where(field => field is not ("" or "$" or "request")).ToList();
        var errors = specific.Count > 0
            ? specific.ToDictionary(field => field, field => new[] { MessageFor(field) })
            : new Dictionary<string, string[]> { ["request"] = ["পাঠানো তথ্য পড়া যায়নি। আবার চেষ্টা করুন।"] };

        return new UnprocessableEntityObjectResult(new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = "ইনপুট যাচাই করুন"
        });
    }

    private static string MessageFor(string field) => field.Split('.')[^1].ToLowerInvariant() switch
    {
        "amount" or "fee" => "পূর্ণ টাকায় সঠিক সংখ্যা দিন (দশমিক বা অতিরিক্ত বড় সংখ্যা নয়)।",
        "discountpercent" => "ছাড় ০ থেকে ১০০-এর মধ্যে একটি সংখ্যা দিন।",
        "date" or "receivedat" => "সঠিক তারিখ ও সময় দিন।",
        _ => "এই তথ্যটি সঠিকভাবে দিন।"
    };
}
