# Compatibility checks

[Back to Mattermost.NET](../README.md) · [API coverage](../API_COVERAGE.md)

These checks describe observed server behavior for the versions named below. Availability also depends on server settings, permissions, licenses and configured services.

## Send an ephemeral message

[Usage](messaging.md#send-an-ephemeral-message)

Live checks on Mattermost 12.0.0 passed channel-level and thread messages with attachments, exact recipient WebSocket readback, normal post lookup returning HTTP 404, absence from persistent channel history, and non-administrator permission rejection.

## Replace a post's editable fields

[Usage](messaging.md#replace-a-posts-editable-fields)

Live checks on Mattermost 12.0.0 passed replacement with a real reaction, preservation and clearing of pin/reaction flags, property replacement, null preservation and empty clearing of properties/files, and explicit empty text. Independent native reads confirmed the stored values and unchanged author, channel and creation time. The server preserved its protected `from_bot` property; changing the reaction flag did not delete the reaction. Another author's post was rejected with HTTP 403 and remained unchanged.

## Bot accounts

[Usage](users.md#bot-accounts)

Live verification passed for both conversions on a dedicated account: preserved identifiers and profile fields, revoked pre-conversion session, login with the new password, replaced and omitted email, administrator-role readback and permission denial for a non-administrator. The account was retained without administrator privileges.

## Current session device properties

[Usage](users.md#current-session-device-properties)

Live checks on Mattermost 12.0.0 passed both device identifiers, mobile expiry, independent native metadata readback, notification-only and version-only updates, preservation of omitted fields and rejected invalid versions without mutation. These checks used the built-in transport and a separate session retained with notifications disabled. Push delivery and actual device registration were not tested; existing sessions and server settings were unchanged.

## Count users with administrator filters

[Usage](users.md#count-users-with-administrator-filters)

Live checks on Mattermost 12.0.0 passed all eight inclusion-flag combinations against native responses, actual bot inclusion in a known team, positive team/channel user-role filters and system-administrator exclusion.

## Mark all direct messages or a team read

[Usage](users.md#mark-all-direct-messages-or-a-team-read)

Live checks on Mattermost 12.0.0 with the feature enabled passed actual DM/GM unread clearing, team channel and followed-thread unread clearing, exact native membership view times and preservation of other scopes. Both methods returned HTTP 403 for an ordinary bot attempting another user's read state. Server configuration remained unchanged. Disabled-feature responses and push notification delivery were not tested live.

## Manage user multi-factor authentication

[Usage](users.md#manage-user-multi-factor-authentication)

Live checks on Mattermost 12.0.0 with a separate email/password account passed secret and PNG generation, inactive state after generation, invalid-code rejection, TOTP activation, password-only login rejection, login with a fresh TOTP, deactivation and restored password-only login. The original server configuration was restored and verified unchanged. LDAP, OAuth rejection and MFA-change email delivery were not tested live.

## Replace a complete user profile

[Usage](users.md#replace-a-complete-user-profile)

Live checks on Mattermost 12.0.0 passed administrator and own-account replacement, exact native notification maps including keys absent from the existing response model, replacement rather than merging of profile properties, clearing optional text/timezone/properties and resetting notification defaults. Identity, roles, creation time and password login were preserved. An ordinary bot received HTTP 403 and invalid email received HTTP 400; independent profile reads remained unchanged. Accepted email changes and external provider/profile-lock conflicts were not tested live.

## Replace a complete user profile

[Usage](users.md#replace-a-complete-user-profile)

Live checks on Mattermost 12.0.0 passed all ten methods on a separate account: profile clearing preserved other fields, map replacement persisted, role replacement was restored, both password-change flows authenticated, reset removed an actual login lockout, verification persisted in the account's own profile, session revocation invalidated old sessions, and deactivation/reactivation retained a working account.

## Rotate or revoke access tokens

[Usage](users.md#rotate-or-revoke-access-tokens)

Live checks on Mattermost 12.0.0 passed revocation with metadata/list removal and independent authentication rejection, repeated-revocation HTTP 404, rotation with future and zero expiry, stable metadata, old-secret rejection/new-secret authentication, disabled-token HTTP 400 and unauthorized HTTP 403.

## Administrative user reports

[Usage](users.md#administrative-user-reports)

Live checks on Mattermost 12.0.0 passed list/count comparisons against a two-user fixture, both cursor directions with ascending/descending order and empty final pages, all seven sort columns, all four native statistics periods, positive team/role/activity filters, no-team precedence, bot exclusion and permission rejection. Guest-only filters excluded known non-guests and matched native responses; a nonempty guest cohort was not tested.

## Manage user authentication metadata

[Usage](users.md#manage-user-authentication-metadata)

Live checks on Mattermost 12.0.0 passed switching a separate account to SAML metadata, exact Unicode/reserved-character identifier lookup with independent native equality, preservation of profile fields and revocation of its previous session. Both methods rejected an ordinary bot with HTTP 403. Returning to email cleared the identifier and produced a subsequent lookup HTTP 404; a separately set password allowed successful login. Server configuration remained unchanged. Login through an external identity provider was not tested live.

## Check direct-message eligibility

[Usage](users.md#check-direct-message-eligibility)

Live checks on Mattermost 12.0.0 passed local-user checks in both directions and a self-check for an administrator and ordinary bot, matching independent native responses. Remote-cluster connection and restricted-visibility results were not tested live.

## Role permissions and account emails

[Usage](users.md#role-permissions-and-account-emails)

Live checks on Mattermost 12.0.0 passed role permission replacement with independent readback, an effective action rejection after removal, exact restoration and successful action afterward, plus administrator permission rejection. Team invitations were accepted without creating memberships; an ordinary non-member bot was rejected. Anonymous verification and unknown-account recovery returned HTTP 200. Existing-account recovery returned an SMTP-related HTTP 500 matching an independent native request; the original password remained usable. Email delivery and token consumption were not tested.

## Discover channels as an administrator

[Usage](teams-and-channels.md#discover-channels-as-an-administrator)

Live checks on Mattermost 12.0.0 passed native field/total comparisons, empty pages, actual private and archived public channel filtering, team/type/default filters, paging, no-match search and non-administrator permission errors.

## Move and convert channels

[Usage](teams-and-channels.md#move-and-convert-channels)

Live checks on Mattermost 12.0.0 passed conversion with preserved identity, creation time, participants and an existing message; private-channel movement without forced removal; public-channel movement with forced removal; native metadata readback; non-administrator move rejection; and rejection of conversion on a non-group channel.

## Manage team lifecycle and memberships

[Usage](teams-and-channels.md#manage-team-lifecycle-and-memberships)

Live checks on Mattermost 12.0.0 passed reusable invitation acceptance by a previously non-member account, independent membership/team-list readback and the invalid-invitation error. Email-token request construction is covered by tests; accepting an actual email invitation was not live-tested.

## Replace channel membership

[Usage](teams-and-channels.md#replace-channel-membership)

Live checks on Mattermost 12.0.0 passed two separate addition batches, removals, administrator inclusion/promotion/demotion, preserved roles with null administrators, cleared roles with an empty list and an unchanged repeat returning no batches. Independent native membership reads matched each successful state. A missing-user error was preserved without losing existing members; ordinary-bot and empty-private-channel requests were rejected without changing membership. Unrelated channel metadata remained unchanged. Long-running cancellation and terminal stream failures were not tested live.

## OAuth applications

[Usage](integrations.md#oauth-applications)

Live verification passed for confidential registration, nonempty paged reads, full updates with server-owned fields preserved, secret regeneration and readback, information-only reads by a non-administrator, authorized-app metadata after consent by a dedicated account, and deletion of a separate application with subsequent HTTP 404.

## Plugin metadata

[Usage](integrations.md#plugin-metadata)

Live checks on Mattermost 12.0.0 passed all five reads with nonempty installed/webapp/status and local/remote Marketplace metadata, manifest/default/runtime-state comparison with direct HTTP, search filtering and unchanged visit state. A non-administrator bot could read webapp and remote-only Marketplace metadata; installed manifests, runtime states, local Marketplace metadata and the administrator visit flag returned the native HTTP 403.

## Log download and permission dependencies

[Usage](administration.md#log-download-and-permission-dependencies)

Live checks on Mattermost 12.0.0 passed a log download containing a newly recorded marker and matching the native file bytes. Permission expansion returned the actual `read_other_users_teams` dependency, retained unknown names and matched native responses for both an administrator and ordinary bot without changing role metadata. The bot's log download was rejected with HTTP 403. Rotated log files and logging-disabled failures were not tested live.

## Resolve a first redirect

[Usage](administration.md#resolve-a-first-redirect)

Live checks on Mattermost 12.0.0 passed two actual first-hop redirects, cached repeats and a non-redirect returning an empty string, with independent native response equality. Server configuration was unchanged.

## Custom brand image

[Usage](administration.md#custom-brand-image)

Live checks on Mattermost 12.0.0 passed upload, independent anonymous PNG download with matching dimensions, ordinary-bot HTTP 403 without image mutation, deletion and repeated-delete HTTP 404. The image was absent before and after the checks and the complete server configuration remained unchanged. Replacing an existing image and backup creation were not tested live.

## Server busy flag

[Usage](administration.md#server-busy-flag)

Live checks on Mattermost 12.0.0 passed busy activation with a future expiry, independent native metadata comparison, explicit and repeated clearing, native one-second automatic expiry and ordinary-bot permission rejection for both writes. The test server was idle before and after the checks. Effects on each non-critical service and cluster propagation were not inspected.

## Server maintenance

[Usage](administration.md#server-maintenance)

Live checks on Mattermost 12.0.0 passed all three operations with administrator credentials and preserved ordinary-bot HTTP 403 responses. Configuration, authentication and fixture user metadata remained unchanged; database/file-store health and database-backed reads passed after each operation and after the recycling request completed. Configuration changes from external storage, cluster-wide propagation and individual connection replacement were not inspected.

## Enterprise upgrade reads

[Usage](administration.md#enterprise-upgrade-reads)

Live checks on Mattermost 12.0.0 passed eligibility, exact native idle-status field/value comparison and permission rejection for an ordinary bot. An actual upgrade and live failure/progress states were not tested.

## Server limits and usage

[Usage](administration.md#server-limits-and-usage)

Live checks on Mattermost 12.0.0 passed native field/value comparisons for all four reads, exact active-team increment after creating a test team, all usage reads by an ordinary bot and native non-administrator user/guest-field masking.

## Test server connections and query structured logs

[Usage](administration.md#test-server-connections-and-query-structured-logs)

Live checks on Mattermost 12.0.0 passed both connection tests, client-message prefix/whitespace and server truncation, actual error-log readback through the structured query, level/node/date filters, empty matches, paging and administrative permission errors. An ordinary authenticated bot could submit a client log but not query server logs.

## Patch server configuration

[Usage](administration.md#patch-server-configuration)

Live checks on Mattermost 12.0.0 passed changing and independently reading back one field, preserving every other section and team setting, restoring the original value and rejecting a non-administrator.

## Replace server configuration

[Usage](administration.md#replace-server-configuration)

Live checks on Mattermost 12.0.0 passed a full snapshot update changing only the selected name, independent persisted-config readback, restoration of the original complete snapshot, native validation rejection with HTTP 400 and a non-administrator rejection with HTTP 403. Rejected requests left configuration unchanged.

## Server configuration and release metadata

[Usage](administration.md#server-configuration-and-release-metadata)

Live checks on Mattermost 12.0.0 passed all five operations: all four configuration-filter combinations, nonempty environment overrides and migration lists, setup status and all release fields matched direct native responses. Non-administrator requests preserved four permission errors and the native empty environment result. No server settings were changed.

## Background jobs

[Usage](files-and-data.md#background-jobs)

Live checks on Mattermost 12.0.0 passed nonempty pages, single-job retrieval, type/status filtering, paging and native field/data comparison. A team filter returned an empty matching list; nonempty team-scoped job data was not tested.

## Job management

[Usage](files-and-data.md#job-management)

Live checks on Mattermost 12.0.0 passed creation with exact string-map preservation and native metadata, pending cancellation, status-update cancellation, rejection of an unforced invalid transition, explicit forced pending/canceled updates and permission rejection for all three methods, including forced status updates. Separate `active_users` jobs were used with their metrics worker disabled; both remained canceled. Running-worker cancellation and execution of other job types were not tested.

## Export archives

[Usage](files-and-data.md#export-archives)

Live checks on Mattermost 12.0.0 passed empty and nonempty listing matched against native HTTP, exact ZIP byte comparison, deletion with independent readback, repeated absent deletion, absent download rejection and non-administrator rejection for all three methods. Exports were limited to a separate test team without attachments; its team, completed jobs and a separate archive remained available afterward. Cloud presigned downloads are not covered by these methods.

## Import archives

[Usage](files-and-data.md#import-archives)

Live checks on Mattermost 12.0.0 passed nonempty native-equal listing, deletion/readback using a filename with spaces and Unicode, repeated absent deletion and permission rejection for both methods. A separate test archive remained available afterward; no import-processing job was created.

## File search

[Usage](files-and-data.md#file-search)

Live verification passed for nonempty team/global searches, native order/map/cursors, independent file metadata readback, channel and extension filters, unmatched searches and AND/OR behavior. Optional pagination and search settings matched the native backend response.
