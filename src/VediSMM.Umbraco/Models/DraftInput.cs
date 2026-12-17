using System.Text.Json.Serialization;

namespace VediSMM.Umbraco.Models;

public sealed record DraftInput(
    string Title,
    string Content,
    string? Link,
    [property: JsonPropertyName("account_ids")] IReadOnlyList<int> AccountIds,
    [property: JsonPropertyName("group_ids")] IReadOnlyList<int> GroupIds,
    [property: JsonPropertyName("media_ids")] IReadOnlyList<int> MediaIds,
    [property: JsonIgnore] IReadOnlyDictionary<string, string?> Metadata,
    [property: JsonIgnore] bool ShortenLinks = false,
    [property: JsonIgnore] bool AddSource = false,
    [property: JsonPropertyName("vk_message_button"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool VkMessageButton = false
)
{
    public DraftInput(
        string title,
        string content,
        string? link,
        IReadOnlyList<int> accountIds,
        IReadOnlyList<int> groupIds,
        IReadOnlyList<int> mediaIds,
        IReadOnlyDictionary<string, string?> metadata)
        : this(title, content, link, accountIds, groupIds, mediaIds, metadata, false, false)
    {
    }

    [JsonPropertyName("options")]
    public DraftOptions Options { get; } = new(
        new TrackingOptions(ShortenLinks, ShortenLinks && AddSource));

    public void Deconstruct(
        out string title,
        out string content,
        out string? link,
        out IReadOnlyList<int> accountIds,
        out IReadOnlyList<int> groupIds,
        out IReadOnlyList<int> mediaIds,
        out IReadOnlyDictionary<string, string?> metadata)
    {
        title = Title;
        content = Content;
        link = Link;
        accountIds = AccountIds;
        groupIds = GroupIds;
        mediaIds = MediaIds;
        metadata = Metadata;
    }
}

public sealed record DraftOptions(
    [property: JsonPropertyName("tracking")] TrackingOptions Tracking
);

public sealed record TrackingOptions(
    [property: JsonPropertyName("shorten_links")] bool ShortenLinks = false,
    [property: JsonPropertyName("add_source")] bool AddSource = false
);

[method: JsonConstructor, Newtonsoft.Json.JsonConstructor]
public sealed record SubmitSelection(
    IReadOnlyList<int> AccountIds,
    IReadOnlyList<int> GroupIds,
    IReadOnlyList<int> MediaIds,
    object? ShortenLinks = null,
    object? AddSource = null,
    object? VkMessageButton = null
)
{
    public SubmitSelection(
        IReadOnlyList<int> accountIds,
        IReadOnlyList<int> groupIds,
        IReadOnlyList<int> mediaIds)
        : this(accountIds, groupIds, mediaIds, null, null)
    {
    }

    public void Deconstruct(
        out IReadOnlyList<int> accountIds,
        out IReadOnlyList<int> groupIds,
        out IReadOnlyList<int> mediaIds)
    {
        accountIds = AccountIds;
        groupIds = GroupIds;
        mediaIds = MediaIds;
    }
}

public sealed record SubmitContentRequest(
    int ContentId,
    string Action,
    SubmitSelection Selection
);

public sealed record SubmitResult(
    int PostId,
    int? JobId,
    string Status,
    string? RequestId
)
{
    public string? PublicJobId { get; init; }
}
