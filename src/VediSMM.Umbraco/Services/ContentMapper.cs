using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Extensions;
using VediSMM.Umbraco.Models;

namespace VediSMM.Umbraco.Services;

public sealed class ContentMapper
{
    private readonly IPublishedUrlProvider? publishedUrlProvider;

    public ContentMapper(IPublishedUrlProvider? publishedUrlProvider = null)
    {
        this.publishedUrlProvider = publishedUrlProvider;
    }

    public DraftInput FromPublishedContent(IPublishedContent content, SubmitSelection selection, string? absoluteUrl)
    {
        var body = content.GetProperty("bodyText")?.GetValue()?.ToString()
            ?? content.GetProperty("body")?.GetValue()?.ToString()
            ?? content.Name;
        absoluteUrl ??= publishedUrlProvider is null
            ? null
            : content.Url(publishedUrlProvider, mode: UrlMode.Absolute);
        return FromSource(
            content.Id,
            content.UpdateDate.Ticks,
            content.Key.ToString(),
            content.Name,
            body,
            absoluteUrl,
            selection);
    }

    public DraftInput FromSource(int sourceId, long sourceVersion, string sourceKey, string title, string body, string? absoluteUrl, SubmitSelection selection)
    {
        var shortenLinks = NormalizeEnabled(selection.ShortenLinks);
        return new DraftInput(
            Title: Normalize(title),
            Content: Normalize(body),
            Link: absoluteUrl,
            AccountIds: selection.AccountIds.Distinct().Where(id => id > 0).ToArray(),
            GroupIds: selection.GroupIds.Distinct().Where(id => id > 0).ToArray(),
            MediaIds: selection.MediaIds.Distinct().Where(id => id > 0).ToArray(),
            Metadata: new Dictionary<string, string?>
            {
                ["cms"] = "umbraco",
                ["source_type"] = "content",
                ["source_id"] = sourceId.ToString(),
                ["source_key"] = sourceKey,
                ["source_version"] = sourceVersion.ToString()
            },
            ShortenLinks: shortenLinks,
            AddSource: shortenLinks && NormalizeEnabled(selection.AddSource),
            VkMessageButton: NormalizeEnabled(selection.VkMessageButton));
    }

    public static bool NormalizeEnabled(object? value)
    {
        return value switch
        {
            true => true,
            1 => true,
            "1" => true,
            JsonElement { ValueKind: JsonValueKind.True } => true,
            JsonElement { ValueKind: JsonValueKind.Number } element when element.TryGetInt32(out var number) && number == 1 => true,
            JsonElement { ValueKind: JsonValueKind.String } element when element.GetString() == "1" => true,
            _ => false,
        };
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
