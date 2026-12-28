# VediSMM for Umbraco 1.6.0

Create drafts from published Umbraco pages using a title, text and link. A separate action queues publication. Requires Umbraco 13 from 13.16.6, .NET 8 and a VediSMM account. This dashboard uses the Umbraco 13 AngularJS backoffice.

## Setup

1. Add the directory containing `VediSMM.Umbraco.1.6.0.nupkg` as a local NuGet source. Run `dotnet add package VediSMM.Umbraco --version 1.6.0` in the web project.
2. Store an [API token](https://vedismm.ru/app/api) with `posts:write` under `VediSMM:ApiToken` in a secret provider. Only enable `posts:publish` if all backoffice users are trusted to publish. Set `VediSMM:InstallId` to a unique site identifier. The default API endpoint is `https://vedismm.ru/api/v1`.
3. Rebuild and restart. In Content → VediSMM enter a published page ID. Select **Create draft in VediSMM**, then open the draft.
4. To publish, expand **Publish through VediSMM**, enter one connected account ID, confirm and select **Queue publication**. Saving content never sends it.

Extension directory — [Umbraco Marketplace](https://marketplace.umbraco.com/).

## Links and UTM tags

Both options start off. Turning off shortening also clears source attribution. The plugin sends URLs unchanged. With both options enabled, VediSMM creates a separate short link for each network. If `utm_source` is absent or empty, VediSMM adds `utm_source=<network>` and preserves the existing `utm_term`. If `utm_source` has a value, VediSMM keeps it and replaces all existing `utm_term` values with the network name or adds one if missing.

## Calendar readiness and CSV import

Use the [VediSMM calendar](https://vedismm.ru/app/calendar) to review which scheduled destinations may need attention. Use [CSV import](https://vedismm.ru/app/calendar/import) for full content plans. This integration continues to send individual CMS entries.

If VediSMM reports an inactive social account, open [Connected accounts](https://vedismm.ru/app/accounts), confirm the affected destination, and reconnect it if requested. Then recheck the calendar or recover only copies that VediSMM confirmed were skipped. An invalid integration API token or missing API scope is corrected in the CMS configuration, while a temporary social-network outage should be checked again later. The integration does not retry already delivered posts.

For a custom batch integration, use the [REST API reference](https://vedismm.ru/docs/api) to preview the calendar import and confirm the validated plan separately.

## VK “Message community” button

Opt in when creating a draft. Choose a VK ID community with messages enabled and add 1–10 photos to the draft in VediSMM. The button opens the chat of the publishing community. The top-level `vk_message_button` flag is off by default and independent of link tracking. Check the VK preview before publishing.

## Audience

Choose “View audience report” in the VediSMM panel and sign in to your [workspace](https://vedismm.ru/app/audience). Review followers or members by network and account, 1/7/30-day changes, history and Excel export. Opening the link requires no token changes.

For server integrations, use `GetAudienceReportAsync` with `days` (7, 30 or 90), optional `accountId` and `page` (starting at 1). `GET /api/v1/analytics/audience-report` requires `analytics:read`. Keep the token on the server and restrict report access to the workspace owner. Request the next page when `has_more` is true. `null` means a measurement is unavailable.

<!-- vedismm:begin -->
## Agency client sites

Ask the owner to enable ChatGPT and API under agency access. In the agency client list choose Site token. Use it as the server-side Bearer token for this site only. Isolate configuration per client. Check destinations and start with a draft. Reset stored destination, project and post IDs when switching clients. Stop queued retries after revocation and obtain a new token after renewed consent. Never send credentials to chat or browser code.

## Drafts for one VK community

Create a community-scoped VediSMM token in [API settings](https://vedismm.ru/app/api). Set `VediSMM:VkAccountId` on the CMS server to the VediSMM connection ID shown there, for example `42`. Restart the CMS process. Keep the VK community key in VediSMM. Use only the VediSMM token in this plugin.

Create a draft and check its destination in VediSMM. This setting fills an empty selection for drafts only. A conflicting account, an account group or an invalid ID stops the request. Change both the ID and the token when switching communities. For multiple networks, remove the setting and use a suitable workspace token. A community token cannot read analytics.

All integration sessions and tokens in a workspace share 120 requests per minute and 3000 per hour. On HTTP 429, wait for `Retry-After`. [Access rules and examples](https://vedismm.ru/docs/api#vk-community-token)

For Threads, check the individual destination in VediSMM. If sign-in has expired, reconnect through OAuth. Verify uncertain delivery in the profile before retrying.
<!-- vedismm:end -->
