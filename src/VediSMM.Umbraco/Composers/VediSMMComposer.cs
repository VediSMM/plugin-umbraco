using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using VediSMM.Umbraco.Services;

namespace VediSMM.Umbraco.Composers;

public sealed class VediSMMComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddSingleton<SettingsStore>();
        builder.Services.AddSingleton<ContentMapper>();
        builder.Services.AddScoped<SubmissionService>();
        builder.Services.AddHttpClient<VediSMMGateway>((serviceProvider, client) =>
        {
            var settings = serviceProvider.GetRequiredService<SettingsStore>();
            client.BaseAddress = new Uri(settings.ApiBaseUrl);
        });
    }
}
