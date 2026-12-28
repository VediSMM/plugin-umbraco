# Changelog

## [1.6.0] - 2026-12-28

- Document client-bound agency credentials for server publishing.

## [1.5.1] - 2026-12-23

- Support draft creation with a VediSMM token scoped to one VK community. Reject conflicting selections before sending a request.

## [1.5.0] - 2026-12-20

- Open the VediSMM audience report and optionally read workspace audience data on the server with analytics:read.

## 1.4.1 - 2026-12-19

- The plugin identifies the CMS in authenticated requests and reports HTTP 429.

## 1.4.0 - 2026-12-17

- Add an optional VK community message button to new drafts.

## [1.3.0] - 2026-12-17

- Install the dashboard into App_Plugins through MSBuild. Support Umbraco 13 JSON binding, English and Russian controls, direct draft links and explicit confirmation for a single social account.

## [1.2.0] - 2026-12-03

- Link to the VediSMM calendar, CSV import and connected accounts in the CMS documentation.
- Explain inactive social connections, API token problems, and transient provider failures without exposing raw upstream error bodies.

## 1.1.0 - 2026-08-15

- Add opt-in link shortening and dependent per-network attribution controls.
- Send strict nested `options.tracking` booleans without client-side URL rewriting or generated-link state.
- Use native Umbraco backoffice authorization/Angular anti-forgery and verify configured authenticated HTTP submission.
- Initialize the independent Umbraco plugin repository boundary.
- Add distribution, contribution, and security documents.
