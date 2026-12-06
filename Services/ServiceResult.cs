namespace VetClinicSystem.Services;

public class ServiceResult
{
    public bool Success { get; init; }
    public bool NotFound { get; init; }
    public string? Message { get; init; }

    public static ServiceResult Ok(string? message = null) => new() { Success = true, Message = message };
    public static ServiceResult Fail(string error) => new() { Message = error };
    public static ServiceResult NotFoundResult(string error) => new() { NotFound = true, Message = error };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; init; }

    public static ServiceResult<T> Ok(T data, string? message = null) => new() { Success = true, Data = data, Message = message };
    public new static ServiceResult<T> Fail(string error) => new() { Message = error };
    public new static ServiceResult<T> NotFoundResult(string error) => new() { NotFound = true, Message = error };
}