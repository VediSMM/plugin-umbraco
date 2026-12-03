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
        return (body?.Data?.Id ?? 0, body?.Data?.Version ?? 1, body?.Data?.Status ?? "draft", RequestId(response));
    }

    public async Task<(int JobId, string Status, string? RequestId)> PublishAsync(int postId, int version, string idempotencyKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"posts/{postId}/publish")
        {
            Content = JsonContent.Create(new { version })
        };
        ApplyHeaders(request, idempotencyKey);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await RequireSuccessAsync(response, cancellationToken);
        var body = await response.Content.ReadFromJsonAsync<VediSMMPostResponse>(cancellationToken: cancellationToken);
        return (body?.Data?.Id ?? 0, body?.Data?.Status ?? "queued", RequestId(response));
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
            (_, 403) => "insufficient_scope",
            _ => "vedismm_http_error",
        };
        throw new VediSMMApiException(status, code);
    }

    private sealed record VediSMMProblem(string? Code);

    private void ApplyHeaders(HttpRequestMessage request, string idempotencyKey)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settingsStore.ApiToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("Idempotency-Key", idempotencyKey);
    }

    private static string? RequestId(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Request-Id", out var values) ? values.FirstOrDefault() : null;
    }

    private sealed record VediSMMPostResponse(VediSMMPostData? Data);

    private sealed record VediSMMPostData(int Id, int Version, string Status);
}
