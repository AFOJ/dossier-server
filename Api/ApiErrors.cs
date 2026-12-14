namespace Dossier.Api;

public sealed record ApiError(string Code, string Message, IReadOnlyList<object> Details);

public sealed record ErrorEnvelope(ApiError Error);

public static class ApiErrors
{
    public static ErrorEnvelope Validation(IReadOnlyList<object>? details = null) =>
        new(new("VALIDATION_ERROR", "Invalid request", details ?? []));

    public static ErrorEnvelope MalformedRequest() =>
        new(new("MALFORMED_REQUEST", "Malformed request body", []));

    public static ErrorEnvelope RequestTooLarge() =>
        new(new("REQUEST_TOO_LARGE", "Document exceeds the 1 MiB request limit", []));

    public static ErrorEnvelope NotFound() => new(new("NOT_FOUND", "Route not found", []));

    public static ErrorEnvelope Compile() =>
        new(new("COMPILE_ERROR", "Could not generate the PDF. Please try again.", []));

    public static ErrorEnvelope CompileBusy() =>
        new(new("COMPILE_BUSY", "PDF generation is busy. Please try again shortly.", []));

    public static ErrorEnvelope Internal() =>
        new(new("INTERNAL_ERROR", "Unexpected server error", []));
}
