using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using VediSMM.Umbraco.Models;

namespace VediSMM.Umbraco.Services;

public sealed class VediSMMGateway
{
    private readonly HttpClient httpClient;
    private readonly SettingsStore settingsStore;

    public VediSMMGateway(HttpClient httpClient, SettingsStore settingsStore)
    {
        this.httpClient = httpClient;
        this.settingsStore = settingsStore;
    }

    public async Task<JsonElement> GetAudienceReportAsync(int days = 30, long? accountId = null,
        int page = 1, CancellationToken cancellationToken = default)
    {
        if (days is not (7 or 30 or 90)) throw new ArgumentOutOfRangeException(nameof(days));
        if (accountId is < 1 or > 9999999999L) throw new ArgumentOutOfRangeException(nameof(accountId));
        if (page is < 1 or > 1000000) throw new ArgumentOutOfRangeException(nameof(page));
        var path = $"analytics/audience-report?days={days}&page={page}";
        if (accountId.HasValue) path += $"&account_id={accountId}";
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        ApplyHeaders(request, null);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await RequireSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
    }

    public async Task<(int PostId, int Version, string Status, string? RequestId)> CreateDraftAsync(DraftInput draftInput, string idempotencyKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "posts")
        {
            Content = JsonContent.Create(draftInput)
        };
        ApplyHeaders(request, idempotencyKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await RequireSuccessAsync(response, cancellationToken);
        var body = await response.Content.ReadFromJsonAsync<VediSMMPostResponse>(cancellationToken: cancellationToken);
        if (body?.Data is not { Id: > 0, Status: "draft" } data)
        {
            throw new VediSMMApiException(502, "invalid_response");
        }
        return (data.Id, data.Version, data.Status, RequestId(response));
    }

    // Preserve the numeric SDK entry point for consumers of the original plugin.
    public async Task<(int JobId, string Status, string? RequestId)> PublishAsync(int postId, int version, string idempotencyKey, CancellationToken cancellationToken)
    {
        var job = await PublishJobAsync(postId, version, idempotencyKey, cancellationToken);
        return (int.TryParse(job.JobId, out var id) ? id : 0, job.Status, job.RequestId);
    }

    public async Task<(string JobId, string Status, string? RequestId)> PublishJobAsync(int postId, int version, string idempotencyKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"posts/{postId}/publish")
        {
            Content = JsonContent.Create(new { version })
        };
        ApplyHeaders(request, idempotencyKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await RequireSuccessAsync(response, cancellationToken);
        var job = await response.Content.ReadFromJsonAsync<VediSMMJobResponse>(cancellationToken: cancellationToken);
        if (job?.Data is not { } data || data.Id.ValueKind is not (JsonValueKind.String or JsonValueKind.Number)
            || string.IsNullOrWhiteSpace(data.Id.ToString()))
        {
            throw new VediSMMApiException(502, "invalid_response");
        }
        return (data.Id.ToString(), data.Status, RequestId(response));
    }

    private static async Task RequireSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        VediSMMProblem? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<VediSMMProblem>(cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            // Keep HTTP status and a safe generic message for a non-JSON error response.
        }

        var status = (int)response.StatusCode;
        var code = (problem?.Code, status) switch
        {
            ("inactive_account", _) => "inactive_account",
            ("provider_unavailable", _) => "provider_unavailable",
            (_, 401) => "invalid_token",
            (_, 429) => "rate_limit_exceeded",
            (_, 403) => "insufficient_scope",
            _ => "vedismm_http_error",
        };
        throw new VediSMMApiException(status, code);
    }

    private sealed record VediSMMJobResponse(VediSMMJobData? Data);
    private sealed record VediSMMJobData(JsonElement Id, string Status);

    private sealed record VediSMMProblem(string? Code);

    private void ApplyHeaders(HttpRequestMessage request, string? idempotencyKey)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settingsStore.ApiToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("X-VediSMM-Client", "plugin-umbraco");
        if (idempotencyKey != null) request.Headers.Add("Idempotency-Key", idempotencyKey);
    }

    private static string? RequestId(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Request-Id", out var values) ? values.FirstOrDefault() : null;
    }

    private sealed record VediSMMPostResponse(VediSMMPostData? Data);

    private sealed record VediSMMPostData(int Id, int Version, string Status);
}
