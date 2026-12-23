using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Umbraco.Cms.Web.BackOffice.Filters;
using VediSMM.Umbraco.Controllers;
using VediSMM.Umbraco.Models;
using VediSMM.Umbraco.Services;
using Xunit;

namespace VediSMM.Umbraco.Tests;

public sealed class TrackingSubmissionTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task CommunityDraftUsesOnlyItsConfiguredConnection()
    {
        var handler = new RecordingHandler();
        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["VediSMM:ApiToken"] = "configured-test-token";
        config["VediSMM:VkAccountId"] = "42";
        var settings = new SettingsStore(config);
        var gateway = new VediSMMGateway(new HttpClient(handler) { BaseAddress = settings.ApiBaseUri }, settings);
        var mapper = new ContentMapper();
        var service = new SubmissionService(mapper, gateway, settings, request => new SubmissionDraft(
            mapper.FromSource(1, 7, "source", "Title", "Body", "https://example.com/", request.Selection), 1, 7));
        var request = new SubmitContentRequest(1, "draft", new SubmitSelection([], [], []));
        await service.SubmitContentAsync(request, CancellationToken.None);
        var key = handler.IdempotencyKey;
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal("[42]", body.RootElement.GetProperty("account_ids").GetRawText());
        config["VediSMM:VkAccountId"] = "43";
        await service.SubmitContentAsync(request, CancellationToken.None);
        Assert.NotEqual(key, handler.IdempotencyKey);
        await Assert.ThrowsAsync<VediSMMApiException>(() => service.SubmitContentAsync(
            request with { Selection = new SubmitSelection([42], [], []) }, CancellationToken.None));
        config["VediSMM:VkAccountId"] = "42x";
        await Assert.ThrowsAsync<VediSMMApiException>(() => service.SubmitContentAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task AudienceReadsNeverSendAPostBody()
    {
        var handler = new RecordingHandler();
        var settings = new SettingsStore(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["VediSMM:ApiToken"] = "configured-test-token",
            ["VediSMM:ApiBaseUrl"] = "https://configured.example/api/v1",
        }).Build());
        var gateway = new VediSMMGateway(new HttpClient(handler) { BaseAddress = settings.ApiBaseUri }, settings);
        var report = await gateway.GetAudienceReportAsync(7, 42, 2);
        Assert.Equal(0, report.GetProperty("data").GetProperty("total").GetInt32());
        Assert.Equal("/api/v1/analytics/audience-report?days=7&page=2&account_id=42", handler.RequestUri!.PathAndQuery);
        Assert.Equal("configured-test-token", handler.AuthorizationParameter);
    }

    [Fact]
    public void UmbracoBackOfficeCanReadDashboardSelection()
    {
        const string json = """{"contentId":42,"action":"draft","selection":{"accountIds":[],"groupIds":[],"mediaIds":[],"shortenLinks":true,"vkMessageButton":true}}""";
        var request = Newtonsoft.Json.JsonConvert.DeserializeObject<SubmitContentRequest>(json);
        Assert.NotNull(request);
        Assert.True(ContentMapper.NormalizeEnabled(request.Selection.ShortenLinks));
        Assert.Empty(request.Selection.AccountIds);
        var draft = new ContentMapper().FromSource(42, 7, "key", "Title", "Body", null, request.Selection);
        using var payload = JsonDocument.Parse(JsonSerializer.Serialize(draft, WebJson));
        Assert.True(payload.RootElement.GetProperty("vk_message_button").GetBoolean());
    }

    [Fact]
    public void ExistingConstructorSerializesNestedDisabledTrackingWithoutTopLevelDrift()
    {
        var draft = new DraftInput("Title", "Body", "https://example.com/path?x=1#fragment", [3], [4], [5], new Dictionary<string, string?> { ["cms"] = "umbraco" });

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(draft, WebJson));
        var root = json.RootElement;

        Assert.Equal(["title", "content", "link", "account_ids", "group_ids", "media_ids", "options"], root.EnumerateObject().Select(property => property.Name));
        Assert.False(root.TryGetProperty("shortenLinks", out _));
        Assert.False(root.TryGetProperty("addSource", out _));
        Assert.Equal("https://example.com/path?x=1#fragment", root.GetProperty("link").GetString());
        Assert.Equal([3], root.GetProperty("account_ids").EnumerateArray().Select(value => value.GetInt32()));
        Assert.Equal([4], root.GetProperty("group_ids").EnumerateArray().Select(value => value.GetInt32()));
        Assert.Equal([5], root.GetProperty("media_ids").EnumerateArray().Select(value => value.GetInt32()));
        Assert.False(root.GetProperty("options").GetProperty("tracking").GetProperty("shorten_links").GetBoolean());
        Assert.False(root.GetProperty("options").GetProperty("tracking").GetProperty("add_source").GetBoolean());

        var constructor = typeof(DraftInput).GetConstructor([
            typeof(string),
            typeof(string),
            typeof(string),
            typeof(IReadOnlyList<int>),
            typeof(IReadOnlyList<int>),
            typeof(IReadOnlyList<int>),
            typeof(IReadOnlyDictionary<string, string?>),
        ]);
        Assert.NotNull(constructor);
        draft.Deconstruct(out var title, out var content, out var link, out var accountIds, out var groupIds, out var mediaIds, out var metadata);
        Assert.Equal(("Title", "Body", "https://example.com/path?x=1#fragment", 3, 4, 5, "umbraco"),
            (title, content, link, accountIds.Single(), groupIds.Single(), mediaIds.Single(), metadata["cms"]));

        var selection = new SubmitSelection([3], [4], [5]);
        selection.Deconstruct(out var selectedAccounts, out var selectedGroups, out var selectedMedia);
        Assert.Equal((3, 4, 5), (selectedAccounts.Single(), selectedGroups.Single(), selectedMedia.Single()));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(1, true)]
    [InlineData("1", true)]
    [InlineData(false, false)]
    [InlineData(0, false)]
    [InlineData("0", false)]
    [InlineData("true", false)]
    [InlineData("on", false)]
    [InlineData(null, false)]
    public void ServerNormalizerAcceptsOnlyExplicitCmsEnabledValues(object? raw, bool expected)
    {
        Assert.Equal(expected, ContentMapper.NormalizeEnabled(raw));
    }

    [Fact]
    public void MapperClampsSourceAndLeavesTheOriginalUrlUnchanged()
    {
        var mapper = new ContentMapper();
        var selection = new SubmitSelection([3], [4], [5], false, true);

        var draft = mapper.FromSource(42, 7, "source-key", "Title", "Body", "https://example.com/path?utm_source=kept#fragment", selection);

        Assert.False(draft.Options.Tracking.ShortenLinks);
        Assert.False(draft.Options.Tracking.AddSource);
        Assert.Equal("https://example.com/path?utm_source=kept#fragment", draft.Link);
    }

    [Fact]
    public async Task ControllerSubmissionReachesMapperAndConfiguredAuthenticatedHttpRequest()
    {
        var handler = new RecordingHandler();
        var settings = new SettingsStore(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["VediSMM:ApiToken"] = "configured-test-token",
            ["VediSMM:ApiBaseUrl"] = "https://configured.example/api/v1",
            ["VediSMM:InstallId"] = "install-7",
        }).Build());
        var gateway = new VediSMMGateway(new HttpClient(handler) { BaseAddress = settings.ApiBaseUri }, settings);
        var mapper = new ContentMapper();
        var service = new SubmissionService(
            mapper,
            gateway,
            settings,
            request => new SubmissionDraft(
                mapper.FromSource(request.ContentId, 7, "source-key", "Title", "Body", "https://example.com/original?x=1#frag", request.Selection),
                request.ContentId,
                7));
        var controller = new VediSMMController(service);
        var request = new SubmitContentRequest(42, "draft", new SubmitSelection([3], [4], [5], "1", true));

        var response = await controller.Submit(request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        Assert.Equal(301, Assert.IsType<SubmitResult>(ok.Value).PostId);
        Assert.Equal(new Uri("https://configured.example/api/v1/posts"), handler.RequestUri);
        Assert.Equal("Bearer", handler.AuthorizationScheme);
        Assert.Equal("configured-test-token", handler.AuthorizationParameter);
        Assert.StartsWith("cms:install-7:umbracoContent:42:7:draft", handler.IdempotencyKey, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.True(body.RootElement.GetProperty("options").GetProperty("tracking").GetProperty("shorten_links").GetBoolean());
        Assert.True(body.RootElement.GetProperty("options").GetProperty("tracking").GetProperty("add_source").GetBoolean());
        Assert.Equal("https://example.com/original?x=1#frag", body.RootElement.GetProperty("link").GetString());

        var authorize = typeof(VediSMMController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Cast<AuthorizeAttribute>();
        Assert.Contains(authorize, attribute => attribute.Policy == "BackOfficeAccess");
        var submit = typeof(VediSMMController).GetMethod(nameof(VediSMMController.Submit))!;
        Assert.Single(submit.GetCustomAttributes(typeof(ValidateAngularAntiForgeryTokenAttribute), inherit: true));
        Assert.Equal("submit", Assert.Single(submit.GetCustomAttributes(typeof(HttpPostAttribute), inherit: true).Cast<HttpPostAttribute>()).Template);
    }

    [Fact]
    public void DashboardPayloadBindsToTheSubmissionModel()
    {
        var input = JsonSerializer.Deserialize<SubmitContentRequest>(
            """{"contentId":42,"action":"draft","selection":{"accountIds":[],"groupIds":[],"mediaIds":[],"shortenLinks":true,"addSource":false}}""", WebJson);
        Assert.Equal(42, input!.ContentId);
        Assert.True(ContentMapper.NormalizeEnabled(input.Selection.ShortenLinks));
    }

    [Fact]
    public async Task ConfiguredBasePathAlsoReachesTheExistingPublishEndpoint()
    {
        var handler = new RecordingHandler();
        var settings = new SettingsStore(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["VediSMM:ApiToken"] = "configured-test-token",
            ["VediSMM:ApiBaseUrl"] = "https://configured.example/api/v1/",
        }).Build());
        var gateway = new VediSMMGateway(new HttpClient(handler) { BaseAddress = settings.ApiBaseUri }, settings);

        var job = await gateway.PublishJobAsync(301, 4, "publish-key", CancellationToken.None);
        Assert.Equal("job_test", job.JobId);

        Assert.Equal(new Uri("https://configured.example/api/v1/posts/301/publish"), handler.RequestUri);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal(4, body.RootElement.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task InvalidAccountProblemPreservesTheActionCodeAndHidesUpstreamDetails()
    {
        var settings = new SettingsStore(new ConfigurationBuilder().Build());
        var gateway = new VediSMMGateway(new HttpClient(new ReconnectHandler()) { BaseAddress = settings.ApiBaseUri }, settings);

        var error = await Assert.ThrowsAsync<VediSMMApiException>(() =>
            gateway.PublishAsync(301, 2, "test-publish", CancellationToken.None));

        Assert.Equal("inactive_account", error.ProblemCode);
        Assert.DoesNotContain("private account detail", error.Message);
    }

    private sealed class ReconnectHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.UnprocessableEntity)
            {
                Content = new StringContent("""{"code":"inactive_account","detail":"private account detail"}""", Encoding.UTF8, "application/problem+json")
            });
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string? AuthorizationScheme { get; private set; }
        public string? AuthorizationParameter { get; private set; }
        public string? IdempotencyKey { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            AuthorizationScheme = request.Headers.Authorization?.Scheme;
            AuthorizationParameter = request.Headers.Authorization?.Parameter;
            Assert.Equal("plugin-umbraco", request.Headers.GetValues("X-VediSMM-Client").Single());
            if (request.Method == HttpMethod.Get)
            {
                Assert.Null(request.Content);
                Assert.False(request.Headers.Contains("Idempotency-Key"));
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"data":{"total":0}}""", Encoding.UTF8, "application/json") };
            }
            IdempotencyKey = request.Headers.GetValues("Idempotency-Key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            var responseBody = request.RequestUri?.AbsolutePath.EndsWith("/publish", StringComparison.Ordinal) == true
                ? "{\"data\":{\"id\":\"job_test\",\"version\":4,\"status\":\"queued\"}}"
                : "{\"data\":{\"id\":301,\"version\":1,\"status\":\"draft\"}}";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json"),
            };
        }
    }
}
