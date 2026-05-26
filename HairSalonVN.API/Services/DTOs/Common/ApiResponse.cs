namespace HairSalonVN.API.Services.DTOs.Common;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ApiResponse<T> Ok(T? data, string msg = "Success")
        => new() { Success = true, Message = msg, Data = data };

    public static ApiResponse<T> Fail(string error, string msg = "Failed")
        => new()
        {
            Success = false,
            Message = msg,
            Errors = new List<string> { error }
        };

    public static ApiResponse<T> Fail(List<string> errors, string msg = "Validation Failed")
        => new() { Success = false, Message = msg, Errors = errors };
}

// DTOs/Common/PagedResult.cs
public class PagedResult<T>
{
    public IEnumerable<T> Items { get; set; } = Enumerable.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNext => Page < TotalPages;
    public bool HasPrev => Page > 1;
}
