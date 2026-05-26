using HairSalonVN.API.Services.DTOs.Common;

namespace HairSalonVN.API.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(
            RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        { _next = next; _logger = logger; }

        public async Task InvokeAsync(HttpContext ctx)
        {
            try { await _next(ctx); }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Unauthorized");
                await Write(ctx, 401,
                    ApiResponse<object>.Fail("Không có quyền truy cập"));
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Not found");
                await Write(ctx, 404,
                    ApiResponse<object>.Fail("Không tìm thấy dữ liệu"));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Bad request");
                await Write(ctx, 400,
                    ApiResponse<object>.Fail(ex.Message));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception");
                await Write(ctx, 500,
                    ApiResponse<object>.Fail(
                        "Lỗi máy chủ nội bộ. Vui lòng thử lại sau."));
            }
        }

        private static Task Write<T>(HttpContext ctx, int status, ApiResponse<T> body)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json";
            return ctx.Response.WriteAsJsonAsync(body);
        }
    }

}
