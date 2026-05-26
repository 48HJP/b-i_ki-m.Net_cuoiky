
using HairSalonVN.Web.Models.Shared;
using System.Text.Json;

namespace HairSalonVN.Web.Services;

public abstract class ApiClientBase
{
    protected readonly HttpClient _http;
    protected readonly IHttpContextAccessor _ctx;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string BaseUrl => _http.BaseAddress?.ToString().TrimEnd('/') ?? "";

    protected ApiClientBase(HttpClient http, IHttpContextAccessor ctx)
    { _http = http; _ctx = ctx; }

    // ── Đính kèm Bearer token từ Session ─────────────────────
    protected void AttachToken()
    {
        var token = _ctx.HttpContext?.Session.GetString("AccessToken");
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token)
            ? null
            : new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    // ── GET ──────────────────────────────────────────────────
    protected async Task<ApiResponse<T>?> GetAsync<T>(string url)
    {
        AttachToken();
        try
        {
            var res = await _http.GetAsync(url);
            var data = await res.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOpts);
            return data;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Error] GET {url}: {ex.Message}");
            return null;
        }
    }

    // ── POST ─────────────────────────────────────────────────
    protected async Task<ApiResponse<T>?> PostAsync<T>(
        string url, object body)
    {
        AttachToken();
        try
        {
            var res = await _http.PostAsJsonAsync(url, body);
            return await res.Content.ReadFromJsonAsync<ApiResponse<T>>(JsonOpts);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Error] POST {url}: {ex.Message}");
            return null;
        }
    }

    // ── PUT ──────────────────────────────────────────────────
    protected async Task<ApiResponse<T>?> PutAsync<T>(
        string url, object body)
    {
        AttachToken();
        try
        {
            var res = await _http.PutAsJsonAsync(url, body);
            return await res.Content
                .ReadFromJsonAsync<ApiResponse<T>>(JsonOpts);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Error] PUT {url}: {ex.Message}");
            return null;
        }
    }

    // ── DELETE ───────────────────────────────────────────────
    protected async Task<ApiResponse<T>?> DeleteAsync<T>(string url)
    {
        AttachToken();
        try
        {
            var res = await _http.DeleteAsync(url);
            return await res.Content
                .ReadFromJsonAsync<ApiResponse<T>>(JsonOpts);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[API Error] DELETE {url}: {ex.Message}");
            return null;
        }
    }
}

