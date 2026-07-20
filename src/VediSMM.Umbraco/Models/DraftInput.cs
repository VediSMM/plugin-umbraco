namespace VediSMM.Umbraco.Models;

public sealed record DraftInput(
    string Title,
    string Content,
    string? Link,
    IReadOnlyList<int> AccountIds,
    IReadOnlyList<int> GroupIds,
    IReadOnlyList<int> MediaIds,
    IReadOnlyDictionary<string, string?> Metadata
);

public sealed record SubmitSelection(
    IReadOnlyList<int> AccountIds,
    IReadOnlyList<int> GroupIds,
    IReadOnlyList<int> MediaIds
);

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
);
