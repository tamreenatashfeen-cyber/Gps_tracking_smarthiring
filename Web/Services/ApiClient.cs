using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SmartAttendance.Web.Services;

public class ApiClient
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContext;

    public ApiClient(HttpClient http, IConfiguration config, IHttpContextAccessor httpContext)
    {
        _http = http;
        _http.BaseAddress = new Uri(config["ApiBaseUrl"]!);
        _httpContext = httpContext;
    }

    private void AttachToken()
    {
        var token = _httpContext.HttpContext?.Session.GetString("JwtToken");
        if (!string.IsNullOrEmpty(token))
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task<(bool Success, string RawBody, int StatusCode)> PostAsync<T>(string url, T payload)
    {
        AttachToken();
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var res = await _http.PostAsync(url, content);
        var body = await res.Content.ReadAsStringAsync();
        return (res.IsSuccessStatusCode, body, (int)res.StatusCode);
    }

    public async Task<(bool Success, string RawBody, int StatusCode)> GetAsync(string url)
    {
        AttachToken();
        var res = await _http.GetAsync(url);
        var body = await res.Content.ReadAsStringAsync();
        return (res.IsSuccessStatusCode, body, (int)res.StatusCode);
    }

    public async Task<(bool Success, byte[] Bytes)> GetBytesAsync(string url)
    {
        AttachToken();
        var res = await _http.GetAsync(url);
        if (!res.IsSuccessStatusCode) return (false, Array.Empty<byte>());
        var bytes = await res.Content.ReadAsByteArrayAsync();
        return (true, bytes);
    }
}
