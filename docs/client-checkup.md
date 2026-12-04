# Client checkup

Scope: `Core.Client/` at `development` (fast-forwarded to `dfdb50c` first; the branch started 84 commits behind it). Skills run in order: build-ops, arch-audit, security-audit (focused review, not the full six-phase audit), api-client-sync, docs-sync. Findings were fixed in this run unless listed under Open.

## Verification (after all fixes)

| Check | Result |
|---|---|
| `npx tsc --noEmit -p tsconfig.json` | exit 0 |
| `npm run prettier` | All matched files use Prettier code style |
| `npm run lint` | 0 errors, 0 warnings (was 0 errors, 35 `jsx-sort-props` warnings) |
| `npm run build` | built, `build/index.html` present (only the usual chunk-size notice) |
| `npm audit --omit=dev` | 0 vulnerabilities (was 5: react-router high, i18next, websocket-driver, ws) |
| Mock guard | `enableMock: false`, no `MockApiClient`, no `domain/mock` |

Not done: nothing was run in a browser, so the lazy settings tabs, the roles dialog change and the hook extractions are checked by types, lint and build only.

## Fixed

**api-client-sync**
- Stale call: `GET /roles/{id}/permissions` does not exist (the role list carries no permissions), so the Assign Permissions dialog 404ed on open. New `roleCurrentPermissions` coming-soon flag: no request, the dialog opens empty with a badge saying a save replaces the whole set. `DELETE /roles/{id}` was already flagged (`roleDelete`).
- Removed `CommonService.ts` (dead; called `/notification/count`, `/notification/list`, `/search/query`, none of which exist).
- Everything else matches: all other client routes and verbs exist on the controllers, and the DTOs for jobs, webhooks, API keys, push devices, phone numbers (`isVerified`), sessions (`isSuspicious`, `anomalyReasons`), MFA status, app settings and capabilities were compared field by field. Other domains were checked at route and verb level only.

**arch-audit**
- Rule 1/14: dropped unreferenced packages (axios-mock-adapter, d3-*, firebase, html-react-parser, react-markdown, react-scroll, react-simple-maps, react-tooltip, their types and the react-simple-maps override). `firebase.config.ts` stays (env names only); re-add the SDK with the push-registration work.
- Rule 8: removed every `any` outside `kit/` and `core/` (AuthProvider, HandleResponse, BaseService, dead `paginate`).
- Rule 12: http layer imports use `@/`.
- Rule 7: users form sections export their props from `users/form/interfaces`.
- Rule 10: `AcceptInvite`, `users/edit` and `workspace-switcher` index files held state and API calls; they now use feature hooks with State interfaces.
- Rule 16: account settings fired four fetches on every mount, including integrations (platform admin only, so a 403 for everyone else). Only the profile loads up front; other tabs load on first open.
- Dead code: finance/PMS enums and format helpers, sign-in error helper, `useToken` and `cookiesStorage` (token persistence helpers that contradicted the memory-only token).

**security-audit**
- Sign-in `redirectUrl` now only follows an in-app absolute path (no `//host`, backslash, scheme or control characters).
- `window.open` for social links used the feature string `rel=noopener noreferrer`, which browsers ignore; now `noopener,noreferrer` and a scheme is stripped before `https://` is added.
- Removed `console.log('otp', ...)` from the demo OTP form.
- `Core.Client/bruno/environments/local.bru` held a committed access token and a personal email; both blanked, port set to 5121. The token (expired, dev signing key) remains in git history.
- Access token stays in memory only; no `dangerouslySetInnerHTML`, no tokens in URLs apart from the SignalR `access_token` query string, which is by design.

**docs-sync**
- Ports corrected in `Core.Client/README.md` and `Core.Client/CLAUDE.md` (5173 to 5273, 7025 to 7125). Stack, components, hooks lists updated, removed `domain/mock` note, coming-soon table: two stale rows removed (username sign-in, invite by email), two added (role permissions, phone confirmation). The CLAUDE.md trimming proposal was not touched.

**i18n**
- ar/es/zh gained the keys `en.json` had and they lacked (invites, webhooks, API keys, MFA setup/verify, push, phone, jobs, members, revoke-all, nav): 606 / 591 / 587 keys. Plural forms follow each language (ar six, es one/other, zh other only). A script confirmed no missing keys, no empty values and identical `{{placeholders}}`. Translations are machine-written and unreviewed by a native speaker.

## Open

1. `profilePhoto` is still flagged coming soon with the reason "Local provider doesn't serve files". The backend now serves local uploads (`LocalUploadsHosting`, Vite proxies `/uploads`). Flip it only after a real upload shows up in the browser.
2. `Core.Client/bruno/` (91 files, tenant-era duplicate of the maintained root `bruno/`) was deleted on 2026-12-04; it stays in git history.
3. Bulk delete in the users list sends one `DELETE` per selected user (`Promise.all`); needs a backend bulk endpoint.
4. Pages under `features/auth/*` (ForgotPassword, MfaVerify, ResetPassword, OtpVerification), `changelog` and `jobs/JobDetail` use `Name.tsx` plus `components/` rather than `hooks/` + `interfaces/`. Left as is; they hold no API calls in the shell.
5. Backend endpoints with no client use (informational): webhook get-by-id, `account/export`, `account/deactivate`, `account/social-links`, `api-key/me` (key auth only), tickets, changelog writes, integration icon, activity by user/entity (functions exist, unused), `apiGetSetupStatus`, `apiGetMyPermissions`.
6. `npm audit` including dev dependencies still lists advisories in build tooling; nothing there ships in the bundle.
7. `docs/superpowers/` and `plan.md` under `Core.Client/` still mention the old ports; they are historical notes.
