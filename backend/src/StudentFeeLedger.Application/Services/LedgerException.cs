namespace StudentFeeLedger.Application.Services;

public sealed class LedgerException(int statusCode, string message, string? fieldName = null) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string? FieldName { get; } = fieldName;
}
