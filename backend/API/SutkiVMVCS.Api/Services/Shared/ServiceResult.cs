namespace SutkiVMVCS.Services.Shared
{
    public sealed record ServiceResult<T>(T? Value, string? Error, int StatusCode = 200)
    {
        public bool IsSuccess => Error is null;

        public static ServiceResult<T> Ok(T value, int statusCode = 200) => new(value, null, statusCode);
        public static ServiceResult<T> Fail(string error, int statusCode = 400) => new(default, error, statusCode);
    }
}
