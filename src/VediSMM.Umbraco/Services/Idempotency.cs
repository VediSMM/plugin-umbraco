namespace VediSMM.Umbraco.Services;

public static class Idempotency
{
    public static string ForAction(string installId, int contentId, int versionId, string action)
    {
        return ForAction(installId, contentId, (long)versionId, action);
    }

    public static string ForAction(string installId, int contentId, long versionId, string action)
    {
        // CMS contract: cms:{installId}:umbracoContent:{contentId}:{versionId}:{action}
        return $"cms:{installId}:umbracoContent:{contentId}:{versionId}:{action}";
    }
}
