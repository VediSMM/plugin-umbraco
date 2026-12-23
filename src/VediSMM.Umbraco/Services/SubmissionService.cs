using Umbraco.Cms.Core.Web;
using VediSMM.Umbraco.Models;

namespace VediSMM.Umbraco.Services;

public sealed class SubmissionService
{
    private readonly Func<SubmitContentRequest, SubmissionDraft> resolveDraft;
    private readonly VediSMMGateway gateway;
    private readonly SettingsStore settingsStore;

    public SubmissionService(IUmbracoContextFactory contextFactory, ContentMapper contentMapper, VediSMMGateway gateway, SettingsStore settingsStore)
    {
        this.gateway = gateway;
        this.settingsStore = settingsStore;
        resolveDraft = request =>
        {
            using var reference = contextFactory.EnsureUmbracoContext();
            var content = reference.UmbracoContext.Content?.GetById(request.ContentId)
                ?? throw new InvalidOperationException("vedismm_content_not_found");
            var draft = contentMapper.FromPublishedContent(content, request.Selection, absoluteUrl: null);
            return new SubmissionDraft(draft, content.Id, content.UpdateDate.Ticks);
        };
    }

    public SubmissionService(ContentMapper contentMapper, VediSMMGateway gateway, SettingsStore settingsStore, Func<SubmitContentRequest, SubmissionDraft> resolveDraft)
    {
        _ = contentMapper ?? throw new ArgumentNullException(nameof(contentMapper));
        this.gateway = gateway;
        this.settingsStore = settingsStore;
        this.resolveDraft = resolveDraft ?? throw new ArgumentNullException(nameof(resolveDraft));
    }

    public async Task<SubmitResult> SubmitContentAsync(SubmitContentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(settingsStore.ApiToken))
        {
            throw new VediSMMApiException(401, "invalid_token");
        }
        var submission = resolveDraft(request);
        if (settingsStore.VkAccountId is { Length: > 0 } configured)
        {
            var ids = request.Selection.AccountIds;
            var unassignedDraft = ids.Count == 0 && request.Action == "draft";
            if (!int.TryParse(configured, out var id) || id <= 0 || id.ToString(System.Globalization.CultureInfo.InvariantCulture) != configured
                || request.Selection.GroupIds.Count != 0 || submission.Draft.GroupIds.Count != 0
                || submission.Draft.AccountIds.Any(target => target != id) || (!unassignedDraft && (ids.Count != 1 || ids[0] != id)))
            {
                throw new VediSMMApiException(403, "community_token_restricted");
            }
            submission = submission with { Draft = submission.Draft with { AccountIds = [id] } };
        }
        var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(submission.Draft)))[..16];
        var draftKey = Idempotency.ForAction(settingsStore.InstallId, submission.ContentId, submission.SourceVersion, "draft") + ":" + digest;
        var draftResponse = await gateway.CreateDraftAsync(submission.Draft, draftKey, cancellationToken);

        if (request.Action.Equals("publish", StringComparison.OrdinalIgnoreCase))
        {
            var publishKey = Idempotency.ForAction(settingsStore.InstallId, submission.ContentId, submission.SourceVersion, "publish") + ":" + digest;
            var publishResponse = await gateway.PublishJobAsync(draftResponse.PostId, draftResponse.Version, publishKey, cancellationToken);
            return new SubmitResult(draftResponse.PostId, int.TryParse(publishResponse.JobId, out var id) ? id : null,
                publishResponse.Status, publishResponse.RequestId ?? draftResponse.RequestId)
            {
                PublicJobId = publishResponse.JobId
            };
        }

        return new SubmitResult(draftResponse.PostId, null, draftResponse.Status, draftResponse.RequestId);
    }
}

public sealed record SubmissionDraft(DraftInput Draft, int ContentId, long SourceVersion);
