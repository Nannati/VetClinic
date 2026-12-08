namespace VetClinic.Services
{
    // Returned by service methods that can fail because of a business rule.
    // Controllers, the API and MCP tools all read the same Error message.
    public class ServiceResult
    {
        public bool Succeeded { get; private init; }
        public string? Error { get; private init; }

        // True when the failure means "this does not exist (for you)".
        // The REST API answers 404 for these and 400 for other failures.
        public bool IsNotFound { get; private init; }

        public static ServiceResult Success() => new() { Succeeded = true };
        public static ServiceResult Fail(string error) => new() { Succeeded = false, Error = error };
        public static ServiceResult NotFound(string error) => new() { Succeeded = false, Error = error, IsNotFound = true };
    }
}
