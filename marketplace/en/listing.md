# VediSMM — Umbraco content to social media drafts

VediSMM adds a backoffice dashboard for sending Umbraco content into a social media publishing workflow. The package maps content name, body text and absolute URL to VediSMM draft input; the version remains in the idempotency key.

## Highlights

- Create VediSMM drafts from Umbraco content.
- Publish through VediSMM with idempotency keys based on content ID and version ID.
- Backoffice-only API protected by Umbraco authorization and anti-forgery validation.
- App_Plugins dashboard for editors.
- NuGet package metadata for Umbraco Marketplace discovery.

## Requirements

This package requires a VediSMM account and a personal access token. VediSMM is an external service used to schedule and publish social media content.

Marketplace URL: [Umbraco Marketplace](https://marketplace.umbraco.com/).
