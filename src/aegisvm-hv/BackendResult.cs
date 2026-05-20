namespace AegisVM.Backends;

public sealed class BackendResult
{
    private BackendResult(bool succeeded, string message)
    {
        Succeeded = succeeded;
        Message = message;
    }

    public bool Succeeded { get; }
    public string Message { get; }

    public static BackendResult Ok(string message = "OK") => new(true, message);
    public static BackendResult Fail(string message) => new(false, message);
}

public sealed class BackendResult<T>
{
    private BackendResult(bool succeeded, string message, T? value)
    {
        Succeeded = succeeded;
        Message = message;
        Value = value;
    }

    public bool Succeeded { get; }
    public string Message { get; }
    public T? Value { get; }

    public static BackendResult<T> Ok(T value, string message = "OK") => new(true, message, value);
    public static BackendResult<T> Fail(string message) => new(false, message, default);
}

