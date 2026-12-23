using Microsoft.Extensions.Configuration;

namespace VediSMM.Umbraco.Services;

public sealed class SettingsStore
{
    private readonly IConfiguration configuration;

    public SettingsStore(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

    public string? VkAccountId => configuration["VediSMM:VkAccountId"];

    public string ApiToken => configuration["VediSMM:ApiToken"] ?? string.Empty;

    public string ApiBaseUrl => configuration["VediSMM:ApiBaseUrl"] ?? "https://vedismm.ru/api/v1";

    public Uri ApiBaseUri => new($"{ApiBaseUrl.TrimEnd('/')}/", UriKind.Absolute);

    public string InstallId => configuration["VediSMM:InstallId"] ?? "umbraco";

    public Task SaveApiTokenAsync(string token, CancellationToken cancellationToken)
    {
        // In production this should be persisted through Umbraco's secret/config provider.
        return Task.CompletedTask;
    }

    public IDictionary<string, string?> RedactTokenForExport(IDictionary<string, string?> settings)
    {
        settings.Remove("VediSMM:ApiToken");
        settings.Remove("ApiToken");
        settings.Remove("token");
        return settings;
    }
}
