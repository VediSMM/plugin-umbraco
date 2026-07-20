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

Official marketplace: [Umbraco Marketplace](https://marketplace.umbraco.com/).

## Local packaging

Run `bash scripts/package.sh --check`. If the .NET SDK is available, it creates a NuGet package. Without `dotnet`, it creates a source verification artifact so CI and review can still validate the package layout.
