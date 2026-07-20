using Umbraco.Cms.Core.Web;
using VediSMM.Umbraco.Models;

namespace VediSMM.Umbraco.Services;

public sealed class SubmissionService
{
    private readonly IUmbracoContextFactory contextFactory;
    private readonly ContentMapper contentMapper;
    private readonly VediSMMGateway gateway;
    private readonly SettingsStore settingsStore;

    public SubmissionService(IUmbracoContextFactory contextFactory, ContentMapper contentMapper, VediSMMGateway gateway, SettingsStore settingsStore)
    {
        this.contextFactory = contextFactory;
        this.contentMapper = contentMapper;
        this.gateway = gateway;
        this.settingsStore = settingsStore;
    }

    public async Task<SubmitResult> SubmitContentAsync(SubmitContentRequest request, CancellationToken cancellationToken)
    {
        using var reference = contextFactory.EnsureUmbracoContext();
        var content = reference.UmbracoContext.Content?.GetById(request.ContentId)
            ?? throw new InvalidOperationException("vedismm_content_not_found");
        var draft = contentMapper.FromPublishedContent(content, request.Selection, content.Url(mode: UrlMode.Absolute));
        var draftKey = Idempotency.ForAction(settingsStore.InstallId, content.Id, content.VersionId, "draft");
        var draftResponse = await gateway.CreateDraftAsync(draft, draftKey, cancellationToken);

        if (request.Action.Equals("publish", StringComparison.OrdinalIgnoreCase))
        {
            var publishKey = Idempotency.ForAction(settingsStore.InstallId, content.Id, content.VersionId, "publish");
            var publishResponse = await gateway.PublishAsync(draftResponse.PostId, draftResponse.Version, publishKey, cancellationToken);
            return new SubmitResult(draftResponse.PostId, publishResponse.JobId, publishResponse.Status, publishResponse.RequestId ?? draftResponse.RequestId);
        }

        return new SubmitResult(draftResponse.PostId, null, draftResponse.Status, draftResponse.RequestId);
    }
}
