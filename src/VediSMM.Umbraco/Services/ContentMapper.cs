using System.Net;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.Models.PublishedContent;
using VediSMM.Umbraco.Models;

namespace VediSMM.Umbraco.Services;

public sealed class ContentMapper
{
    public DraftInput FromPublishedContent(IPublishedContent content, SubmitSelection selection, string? absoluteUrl)
    {
        var body = content.Value<string>("bodyText") ?? content.Value<string>("body") ?? content.Name;
        return new DraftInput(
            Title: Normalize(content.Name),
            Content: Normalize(body),
            Link: absoluteUrl,
            AccountIds: selection.AccountIds.Distinct().Where(id => id > 0).ToArray(),
            GroupIds: selection.GroupIds.Distinct().Where(id => id > 0).ToArray(),
            MediaIds: selection.MediaIds.Distinct().Where(id => id > 0).ToArray(),
            Metadata: new Dictionary<string, string?>
            {
                ["cms"] = "umbraco",
                ["source_type"] = "content",
                ["source_id"] = content.Id.ToString(),
                ["source_key"] = content.Key.ToString(),
                ["source_version"] = content.VersionId.ToString()
            }
        );
    }

    private static string Normalize(string? value)
    {
        return WebUtility.HtmlDecode(StripHtml(value ?? string.Empty)).Trim();
    }

    private static string StripHtml(string value)
    {
        return Regex.Replace(value, "<.*?>", " ").Replace("\u00A0", " ");
    }
}
