using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ArmaFit.Web;

public class ApiException(string message) : Exception(message);

/// <summary>HTTP client for the ArmaFit API plus the logged-in session (kept in localStorage).</summary>
public class Api(HttpClient http, IJSRuntime js, NavigationManager nav)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    private Session? session;
    private Task<bool>? refreshing;

    public User? User => session?.User;
    public Uri BaseAddress => http.BaseAddress!;
    public event Action? Changed;

    public async Task LoadAsync()
    {
        var raw = await js.InvokeAsync<string?>("localStorage.getItem", "session");
        try { session = raw is null ? null : JsonSerializer.Deserialize<Session>(raw, Json); }
        catch (JsonException) { session = null; }
    }

    public async Task Login(LoginForm form) => await Save(await Post<Session>("api/auth/login", form));

    public async Task Logout()
    {
        try { if (session != null) await Post("api/auth/logout", new { session.RefreshToken }); }
        catch (ApiException) { /* the local session is dropped either way */ }
        await Save(null);
        nav.NavigateTo("");
    }

    public async Task<T> Get<T>(string url) => await Read<T>(await Send(HttpMethod.Get, url));
    public async Task<T> Post<T>(string url, object body) => await Read<T>(await Send(HttpMethod.Post, url, body));
    public Task Post(string url, object? body = null) => Send(HttpMethod.Post, url, body);
    public Task Put(string url, object body) => Send(HttpMethod.Put, url, body);
    public Task Patch(string url, object body) => Send(HttpMethod.Patch, url, body);
    public Task Delete(string url) => Send(HttpMethod.Delete, url);

    /// <summary>A trainer's accepted athletes.</summary>
    // ponytail: first 100 only, page through if a trainer ever has more.
    public async Task<List<Invitation>> ActiveAthletes() =>
        (await Get<Paged<Invitation>>("api/invitations?status=active&pageSize=100")).Items;

    private static async Task<T> Read<T>(HttpResponseMessage res) => (await res.Content.ReadFromJsonAsync<T>(Json))!;

    private async Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null)
    {
        var token = session?.AccessToken;
        var res = await Raw(method, url, body, token);

        // The access token lives 15 minutes: refresh once and repeat the request.
        if (res.StatusCode == HttpStatusCode.Unauthorized && token != null && !url.StartsWith("api/auth/"))
        {
            bool refreshed;
            // Parallel requests share one refresh, because each refresh token works only once.
            try { refreshed = await (refreshing ??= Refresh(token)); }
            finally { refreshing = null; }

            if (!refreshed)
            {
                nav.NavigateTo("login");
                throw new ApiException("Your session has ended. Please log in again.");
            }
            res = await Raw(method, url, body, session?.AccessToken);
        }

        if (!res.IsSuccessStatusCode) throw new ApiException(await ErrorMessage(res));
        return res;
    }

    private async Task<bool> Refresh(string staleToken)
    {
        await LoadAsync(); // another tab may have rotated the tokens already
        if (session is null) { Changed?.Invoke(); return false; }
        if (session.AccessToken != staleToken) return true;

        var res = await Raw(HttpMethod.Post, "api/auth/refresh", new { session.RefreshToken }, null);
        if (res.IsSuccessStatusCode) { await Save(await Read<Session>(res)); return true; }
        if (res.StatusCode != HttpStatusCode.Unauthorized) throw new ApiException(await ErrorMessage(res));
        await Save(null);
        return false;
    }

    private async Task<HttpResponseMessage> Raw(HttpMethod method, string url, object? body, string? token)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null) request.Content = JsonContent.Create(body, options: Json);
        if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try { return await http.SendAsync(request); }
        catch (HttpRequestException) { throw new ApiException("Cannot reach the server. Check your connection and that the API is running."); }
    }

    private record Problem(string? Title, string? Detail, Dictionary<string, string[]>? Errors);

    private static async Task<string> ErrorMessage(HttpResponseMessage res)
    {
        var fallback = $"Request failed ({(int)res.StatusCode}).";
        try
        {
            var problem = await res.Content.ReadFromJsonAsync<Problem>(Json);
            if (problem?.Errors is { Count: > 0 } errors) return string.Join(" ", errors.Values.SelectMany(e => e));
            return problem?.Detail ?? problem?.Title ?? fallback;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException) { return fallback; }
    }

    private async Task Save(Session? value)
    {
        session = value;
        if (value is null) await js.InvokeVoidAsync("localStorage.removeItem", "session");
        else await js.InvokeVoidAsync("localStorage.setItem", "session", JsonSerializer.Serialize(value, Json));
        Changed?.Invoke();
    }
}
