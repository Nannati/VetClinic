namespace VetClinic.Services
{
    // Returned by service methods that can fail because of a business rule.
    // Controllers, the API and MCP tools all read the same Error message.
    public class ServiceResult
    {
        public bool Succeeded { get; private init; }
        public string? Error { get; private init; }

        public static ServiceResult Success() => new() { Succeeded = true };
        public static ServiceResult Fail(string error) => new() { Succeeded = false, Error = error };
    }
}
