using Microsoft.AspNetCore.Diagnostics;
using StudentFeeLedger.Application.Services;

namespace StudentFeeLedger.Api.Middleware;

public sealed class LedgerExceptionHandler(
    ILogger<LedgerExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not LedgerException ledgerException)
        {
            logger.LogError(exception, "Unhandled request failure.");
            await Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "সার্ভারে সমস্যা হয়েছে",
                detail: "অনুরোধটি সম্পন্ন হয়নি। কিছুক্ষণ পরে আবার চেষ্টা করুন।").ExecuteAsync(httpContext);
            return true;
        }

        logger.LogInformation(
            "Request rejected with {StatusCode}: {Message}",
            ledgerException.StatusCode,
            ledgerException.Message);

        if (ledgerException.StatusCode == StatusCodes.Status422UnprocessableEntity &&
            ledgerException.FieldName is { Length: > 0 } fieldName)
        {
            await Results.ValidationProblem(
                new Dictionary<string, string[]> { [fieldName] = [ledgerException.Message] },
                statusCode: ledgerException.StatusCode,
                title: "ইনপুট যাচাই করুন").ExecuteAsync(httpContext);
            return true;
        }

        await Results.Problem(
            statusCode: ledgerException.StatusCode,
            title: "অনুরোধটি সম্পন্ন করা যায়নি",
            detail: ledgerException.Message).ExecuteAsync(httpContext);
        return true;
    }
}
