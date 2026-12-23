# VediSMM for Umbraco 1.5.1

Create drafts from published Umbraco pages using a title, text and link. A separate action queues publication. Requires Umbraco 13 from 13.16.6, .NET 8 and a VediSMM account. This dashboard uses the Umbraco 13 AngularJS backoffice.

1. Add the directory containing `VediSMM.Umbraco.1.5.1.nupkg` as a local NuGet source. Run `dotnet add package VediSMM.Umbraco --version 1.5.1` in the web project.
2. Store an [API token](https://vedismm.ru/app/api) with `posts:write` under `VediSMM:ApiToken` in a secret provider. Only enable `posts:publish` if all backoffice users are trusted to publish. Set `VediSMM:InstallId` to a unique site identifier. The default API endpoint is `https://vedismm.ru/api/v1`.
3. Rebuild and restart. In Content → VediSMM enter a published page ID. Select **Create draft in VediSMM**, then open the draft.
4. To publish, expand **Publish through VediSMM**, enter one connected account ID, confirm and select **Queue publication**. Saving content never sends it.

Extension directory — [Umbraco Marketplace](https://marketplace.umbraco.com/).
