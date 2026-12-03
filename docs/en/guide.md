# VediSMM for Umbraco

VediSMM for Umbraco sends published content items to VediSMM as social media drafts. Editors can open the VediSMM dashboard in the Content section and create a draft or publish through VediSMM.

## Requirements

- Umbraco 13 or 14.
- .NET 8 SDK for building the NuGet package.
- A VediSMM account and a personal access token with `posts:write`, `posts:publish`, `accounts:read`, and `groups:read` scopes.

## Installation

1. Install the NuGet package `VediSMM.Umbraco`.
2. Configure `VediSMM:ApiBaseUrl` as `https://vedismm.ru/api/v1`.
3. Store `VediSMM:ApiToken` using your production secret provider.
4. Rebuild and restart Umbraco.

## Link tracking

The VediSMM Content dashboard has two unchecked controls. **Shorten links**
asks VediSMM to create a separate short link for each target network. **Add
network source** is enabled only while shortening is selected. Turning
shortening off clears source attribution before persistence and again on the
server before the draft request is created.

The plugin sends only `options.tracking.shorten_links` and
`options.tracking.add_source`. It does not rewrite content or URLs and does not
store generated-link state. An unfinished control choice is session-scoped to
the current Umbraco user and content item and is cleared after successful
submission.

UTM precedence is server-owned: when non-empty `utm_source` is absent, VediSMM
adds `utm_source=<network>` and preserves existing `utm_term`. When
`utm_source` exists, VediSMM preserves it and replaces all existing
`utm_term` values (or adds one) with exactly one `utm_term=<network>`. Every
other query parameter, encoded value, its order, and the fragment remains
unchanged.

The dashboard POST uses the authenticated Umbraco backoffice route and native
Angular anti-forgery token. The outgoing VediSMM request uses the configured
server-side `VediSMM:ApiBaseUrl` and Bearer `VediSMM:ApiToken`; neither value is
accepted from browser input.

Official marketplace: [Umbraco Marketplace](https://marketplace.umbraco.com/).

## Local packaging

Run `bash scripts/package.sh --check`. If the .NET SDK is available, it creates a NuGet package. Without `dotnet`, it creates a source verification artifact so CI and review can still validate the package layout.

## Calendar readiness and CSV import

Use the [VediSMM calendar](https://vedismm.ru/app/calendar) to review which scheduled destinations may need attention. Use [CSV import](https://vedismm.ru/app/calendar/import) for full content plans. This integration continues to send individual CMS entries.

If VediSMM reports an inactive social account, open [Connected accounts](https://vedismm.ru/app/accounts), confirm the affected destination, and reconnect it if requested. Then recheck the calendar or recover only copies that VediSMM confirmed were skipped. An invalid integration API token or missing API scope is corrected in the CMS configuration, while a temporary social-network outage should be checked again later. The integration does not retry already delivered posts.

For a custom batch integration, use the [REST API reference](https://vedismm.ru/docs/api) to preview the calendar import and confirm the validated plan separately.
