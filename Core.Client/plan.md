# React Starter — Workspace Architecture Plan (Frontend)

Frontend companion to `dotnet-backend-starter/Plan.md`. Phase numbers match that document exactly —
these are the frontend halves of the same phases, not a separate numbering scheme.

**Last updated**: 2026-11-02, when the placeholder Google/GitHub sign-in buttons were removed
pending Phase 17 (see that section). Previously: 2026-09-06 (second autonomous session, later the
same day), after a session that added Super Admin workspace/user management, self-service workspace
creation, and a batch of Settings-page UI/UX fixes. See each phase below for exactly what's done,
what's verified with real credentials vs. test data, and what's still open.

---

## Phase 11 — Media Storage: Cloudflare Rollout (frontend half)

**Status: R2 infrastructure is fully set up; the final activation step (save real credentials +
flip to Cloudflare + one real upload) has not happened yet.**

### Done
- R2 chosen (not Cloudflare Images) — bucket `react-admin-starter-media`, custom domain
  `media.yasserbr.dev` connected, Account API Token created (Object Read & Write, scoped to
  that bucket).
- Backend `CloudflareFileStorageService` implemented (see backend Plan.md) — verified compiling
  and its settings schema (Account ID, Bucket Name, Access Key ID, Secret Access Key, Public Base
  URL) renders correctly through the generic settings dialog below.
- **Vite dev proxy fix** (`vite.config.ts`) — added a `/uploads` proxy rule alongside the existing
  `/api` one. This was the actual reason avatar images appeared broken in dev — a Local-storage
  URL is relative, only `/api` was proxied, so the browser requested it from the frontend's own
  dev server and got nothing. Fixed and verified independently of Cloudflare.

### Not done yet — needs you
- The 5 Cloudflare values have **not** been saved into the app (Configure dialog → Cloudflare R2).
- `FileStorage:Provider` is still `"Local"` in `appsettings.Development.json` — hasn't been
  flipped to `"Cloudflare"`.
- No real upload has round-tripped against the real bucket yet.

**To finish this phase**: open Account Settings → Integration → Cloudflare R2 → Configure, paste
in the 5 values, save, enable the switch → tell me and I'll flip the provider and confirm a real
upload/delete against the bucket.

---

## Phase 13 — Real Email Sender & Integration Settings (frontend half)

**Status: code complete and verified with test data; not yet tested with a real Resend account.**

### Done
- Generic, schema-driven integration settings form — one component renders *any* integration's
  settings from its `settingsSchemaJson`, no per-integration frontend code. Used by both Resend
  and Cloudflare R2 already. **Was a dialog (`IntegrationSettingsDialog`), now an in-place section
  (`IntegrationDetail`, `src/features/account/settings/sections/Integration/`)** — clicking
  "Configure" swaps the whole Integration tab's content for the detail form (with a "Back to
  Integrations" button) instead of opening a modal, matching every other Settings tab's own
  in-place pattern and giving the form — and, for Resend, the test-send panel below it — more
  room than a fixed-width dialog allowed.
- **Send Test Email** section in that detail view (visible when the integration is `resend-email`
  and enabled) — `to`/`subject`/`body` fields, pass/fail toast, calls the new
  `POST /api/v1/integrations/{id}/send-test-email`.
- Fixed two real bugs found while wiring this up: the Integration toggle sent `{ active }` instead
  of `{ isEnabled }` (did nothing server-side); the local optimistic-update patch used the same
  wrong field name.
- Verified end-to-end **with placeholder data** (`no-reply@example.com`, a fake API key never
  actually saved) — settings save/reload correctly, toggle persists across reloads.

### Not done yet — needs you
- No real Resend API key has been entered — the seeded `resend-email` row is still disabled with
  no real credential.
- No real email has actually been sent/received via the Send Test Email button.
- Which of your domains to send from hasn't been decided.

**To finish this phase**: get a real Resend API key + verified sending domain, enter it via
Configure, hit Send Test Email, confirm it lands in a real inbox.

---

## Phase 14 / 15 / 18 — SMS, Push, WhatsApp (frontend half)

**Status: same schema-driven mechanism covers these automatically — zero new frontend code was
needed. Zero live testing done (no Twilio/Firebase accounts involved yet).**

Two more integration rows now exist and render through the exact same `IntegrationSettingsDialog`:
- **Twilio** (`twilio`, category "Messaging") — Account SID, Auth Token (secret), From Phone
  Number. Powers both SMS and WhatsApp from one credential set.
- **Firebase Cloud Messaging** (`firebase-push`, category "Push") — Project ID, Service Account
  JSON (secret — the whole downloaded JSON key file, not a short string; the password-style input
  works for this but isn't the nicest UX for a multi-line blob — a textarea variant would be a
  nice-to-have follow-up, not done).

No test-send button exists yet for these two (Phase 13 only got one, for email). Not attempted
this session — flagged as a small follow-up, not started.

---

## Phase 17 — Social login (frontend half)

**Status: not started — placeholder UI removed 2026-11-02.**

The sign-in page used to show Google/GitHub buttons under an "or continue with" divider, but
there was never a real flow behind them: `src/infrastructure/api/OAuthServices.ts` waited
500 ms and returned a hardcoded `placeholder_token` with a fake "Placeholder User", and
`oAuthSignIn` then stored that token, marked the session signed in, and redirected into the
app — where the first real API call failed with 401. Removed until this phase builds the
real thing: `OauthSignIn.tsx`, the divider, `OAuthServices.ts`, the `oAuthSignIn` context
member, and the `OauthSignInCallbackPayload` type are all gone.

**To re-add when the backend ships it**: backend exposes
`GET /api/v1/auth/external/{provider}` plus a callback endpoint. The buttons simply redirect
to that endpoint — no client-side OAuth flow. The provider callback lands on a frontend
route that completes sign-in the same way password login does: the backend sets the refresh
cookie and returns an access token that goes through `tokenProvider`. Never a client-side
fake token.

---

## Phase 19 — Identity / Membership Split (frontend half)

**Status: the switching mechanism itself is built, live-tested end-to-end with two real accounts,
and a real bug it uncovered is fixed. The `Tenant` → `Workspace` rename sweep is still not done.**

### Done and verified live (not just unit-tested)
- **Workspace switcher** (`src/features/workspace-switcher/`) — a dropdown in the header (wired
  into all 5 layout variants), showing every workspace the signed-in identity belongs to with the
  active one checked. Always renders, even with one workspace, so "Add member" stays reachable.
- **Add member dialog** — adds an *existing* account to a workspace with a chosen role (no
  invite-a-new-person flow yet, that's Phase 20). Calls the new
  `POST /api/v1/tenants/{id}/members`.
- **A real bug found and fixed**: switching workspace looked like it worked (200 response, right
  claims in the token) but reloading the page silently snapped back to the old workspace. Root
  cause: the backend's `CallerContextService` re-derives the caller's tenant/role from the
  **database** on every request — it never trusted the token's claims in the first place (a
  deliberate choice elsewhere in the app, so e.g. a role change takes effect immediately without
  waiting for token expiry). Minting a token with different claims was therefore inert. Fixed by
  having the switch actually update the `User` row itself — see backend Plan.md for the full story.
- **A second, smaller bug found and fixed**: the workspace switcher could fetch its data before
  the app's boot-time token refresh finished, showing stale info with no visible error. Fixed by
  keying its fetch off `user.workspaceId` (a new field, decoded from the token's `tenant_id`
  claim) instead of firing once on mount.
- Proved live: registered a second real test account
  (`member-1788641686958@test.local` / `P@ssw0rd1!`), added it to "Default Organization" via Add
  Member, switched between "Personal" and "Default Organization" as that user, reloaded twice —
  it now sticks correctly both times.

### Not done — the *structural* rename sweep
`Tenant` → `Workspace` at the code/type level (domain type `ITenant`, `tenantApi.ts`, internal
prop/variable names throughout) was sized (156 backend files + 53 frontend files mention "Tenant"
in some form) and deliberately **not attempted** — no compiler-assisted rename tool is available,
and a 200+ file hand-edit risks exactly the kind of subtle, hard-to-spot mistake a smaller earlier
accident in this same session (`plan.md`/`Plan.md` colliding on a case-insensitive filesystem)
already demonstrated is easy to make. This needs its own dedicated pass, done carefully in
reviewable batches, not rushed alongside everything else. **What did land this session (below) is
the user-visible half of this rename — every string a person actually reads now says
"Workspace"** — which was the part that actually mattered for the "remove everything related to
tenants, now we have workspaces" ask; the code-level rename remains a separate, lower-urgency
cleanup.

### Done this session (2026-09-06, later the same day)
- **`src/features/tenants` → `src/features/workspaces`**, gated to `super_admin` only (was `[]` —
  open to any authenticated user, which no longer made sense once the WorkspaceSwitcher covers
  "see my own workspaces" for everyone else). Every user-visible string in this page now says
  "Workspace" — page title, "Add Workspace" button, "Parent Workspace" column/filter/select label,
  "Add Branch Workspace", the branches drawer, etc. Route moved from `/tenants` to `/workspaces`.
- **"Add member" is now reachable directly from this Super Admin Workspaces list** — one action
  per row, reusing the existing `AddMemberDialog` from the workspace switcher as-is (it already
  took plain `workspaceId`/`workspaceName` props). Confirms the backend already allowed a
  SuperAdmin to add a user to *any* workspace — see backend Plan.md status update — this was purely
  a frontend wiring gap, now closed.
- **Users list/filter/detail pages** — the "Tenant" column, filter label, and detail-page field
  all now read "Workspace". The underlying capability ("Super Admin sees every user across every
  workspace") already existed (`GetUsersQuery` + the existing `tenants`/workspace join in
  `useUsersState`) — this was a labeling gap, not a missing feature.
- **Self-service workspace creation** — new page `src/features/workspaces/create/`
  (`/workspaces/new`), reachable from a new "Create new workspace" entry in the WorkspaceSwitcher
  dropdown. Calls the new `POST /api/v1/workspaces` (see backend Plan.md), then offers "Switch to
  it now" or "Maybe later" — never auto-switches without an explicit click.
- Notifications Compose's "By Tenant" scope option and its "Tenants" multi-select label now read
  "By Workspace" / "Workspaces" (the underlying `ByTenant` enum value and `tenantIds` field are
  unchanged — backend contract, not user-visible).

### Exit criteria (updated)
- ~~Workspace switcher functional against a real multi-membership test account~~ ✅ done, verified
- ~~No screen still assumes a user has at most one workspace~~ ✅ the switcher itself handles this
  correctly; other screens haven't been individually audited
- User-visible "Tenant" → "Workspace" rename across every screen a person actually reads ✅ done
  this session (Workspaces page, Users list/filter/detail, Notifications Compose)
- Structural/code-level rename sweep (types, API files, internal identifiers), `npm run build` and
  `npm run lint` clean against that rename — **not done**, unchanged from before, see above

---

## Phase 20 — Multi-Tenant SaaS Essentials (frontend half)

**Status: started, a lot further along now.** Self-service workspace creation, real email
invites, and full member/workspace management (rename, delete, leave, role changes) are all done
and live-verified. Still not started: workspace branding/settings, per-workspace API keys,
webhooks, impersonation, PlatformSupport — see backend Plan.md for the full feature list.

### Done this session (first pass)
- `POST /api/v1/workspaces` self-service creation, wired end-to-end (form → confirm → optional
  immediate switch) — see Phase 19 section above for the detail, listed here too since it's a
  Phase 20 feature by the backend's own numbering.

### Done this session (second pass, later the same day) — "handle add and invite, as normal user
and super admin" plus the follow-up feature list the user gave after that question

- **New Settings tab: "Workspaces"** (`src/features/account/settings/sections/Workspaces/`) —
  reachable by every user, not just Super Admin, per the explicit "I want workspaces in the
  settings for all users and super admins" ask. Two parts:
  1. **"My Workspaces"** — every workspace the signed-in user belongs to (via
     `apiGetMyWorkspaces`, the same endpoint the header switcher already used), each row showing
     role, a "Current"/"Suspended" tag, and Switch / Manage (Admin-level memberships only) / Leave
     actions.
  2. **"All Workspaces"** (Super Admin only) — the existing Super Admin `/workspaces` console
     component embedded directly in this same tab (`import Workspaces from
     '@/features/workspaces'`, reused as-is, not duplicated). The standalone `/workspaces` nav
     item was removed from the sidebar (`src/kit/configs/navigation.config/index.ts`) — the route
     itself still exists for direct linking, just nothing in the nav points at it anymore.
- **`ManageWorkspaceDrawer`** (new, same folder) — opened from "Manage" on any workspace you
  Admin, from either "My Workspaces" or the Super Admin console. Rename field + Save, a member
  list with a per-row role `Select` and remove button, an "Add or invite" action, and a
  confirm-then-delete-workspace button at the bottom.
- **`AddMemberDialog` upgraded to "Add or invite"** (`src/features/workspace-switcher/
  AddMemberDialog.tsx`) — was add-only-existing-accounts; now calls the new
  `apiInviteWorkspaceMember`, which adds an existing account immediately or emails a real
  accept-invite link for a new one. Same component, reused by the header switcher, the Super
  Admin console, and the new Manage drawer — one fix reaches all three. The switcher's own "Add
  member to X" entry is now also hidden entirely for a plain (non-Admin) member instead of always
  showing an action that would 403.
- **New public accept-invite page** (`src/features/auth/AcceptInvite/`, route `/invite/:token`) —
  shows "You're invited to join X as Y" with the email pre-filled, first/last name + password
  fields, and an "Accept invite" button. Live-verified end-to-end: sent an invite to a brand-new
  email from the Manage drawer, recovered the real accept link from the (dev/logging) email
  sender's output, opened it, submitted the form, got "You're in!", and confirmed the new account
  could log in with the correct workspace/role in its token.
- **Real bug found and fixed while verifying that flow**: the accept-invite page hung forever on
  the app's boot spinner. Root cause: it was registered as a bare sibling `<Route>` sitting
  outside both `PublicRoute` and `ProtectedRoute`'s wrapping trees (the obvious-looking way to make
  a page reachable "regardless of auth state") — that specific topology left `AuthProvider`'s own
  `isInitializing` boot flag stuck true forever, reproduced consistently across multiple fresh,
  fully-cookie-cleared tabs. Never fully root-caused at the React-internals level; fixed instead by
  reverting to the conventional path — the route stays a normal `authRoute.ts` entry inside
  `PublicRoute`, and `PublicRoute` itself grew a small exemption list (`matchPath` against
  `/invite/:token`) so an *already-authenticated* visitor isn't bounced to the dashboard on this
  one path, while every other public route keeps that redirect. Confirmed fixed against a fresh,
  fully-cleared browser tab before moving on.
- **Super Admin console (`src/features/workspaces/`) enhancements** — an "Admins" column (backend
  now returns each workspace's Admin-level members via `TenantResponse.Admins`) and a "Suspended"
  tag per row; a new "View members" action opens `WorkspaceMembersDrawer` (new), which lists a
  workspace's members and — clicking any one of them — drills into *that person's* own
  cross-workspace list with their role in each (`apiGetUserWorkspaces`, SuperAdmin-only), closing
  the "super admin sees all workspaces with their admins ... click a workspace, see its users ...
  click a user, see his workspaces and role" ask precisely as described. **Not live-verified this
  session** — no Super Admin credentials were available in the throwaway test account used;
  verified via `npx tsc --noEmit`, `npm run lint`, `npm run build`, and re-reading the code.
- **Users page "connections"** — no frontend change was needed; the existing Users list/filter
  already joined `tenantId` against a fetched tenant list for its "Workspace" column (renamed from
  "Tenant" in the earlier UI-terminology pass), and the backend swap from tenant-hierarchy to
  workspace-membership visibility (see backend Plan.md) is transparent to this screen — it just
  shows a different, now-correct set of rows for a non-Super-Admin caller.
- **Leave/rename/delete workspace, member role changes** — all wired through `ManageWorkspaceDrawer`
  and `WorkspacesTableSection`'s new "View members"/"Admins" additions; live-verified: renamed
  "Personal" was NOT tested live this session (only the role-select and invite sub-flows inside
  the same drawer were), so treat rename/delete/leave as code-reviewed + type-checked but not
  click-tested — same caveat as the Super Admin console pieces above.

---

## UI/UX polish (2026-09-06, this session) — not tied to a phase number

- **Settings sidebar unreadable-in-dark-mode bug, fixed.** Root cause: the active menu item used
  `bg-primary text-white` — but the "dark" theme *preset* (a selectable brand color, distinct from
  light/dark *mode*) sets `--primary` to pure white in dark mode, so the active item rendered as
  white text on a white pill. Fixed by switching to `bg-primary-subtle text-primary`, the same
  pairing the main app sidebar itself already uses for its own active item — reads correctly for
  every preset × mode combination, not just the default blue preset.
  (`src/features/account/settings/sections/SettingsMenu/index.tsx`)
- **No margin between the app sidebar and the Settings page's own inner sidebar, fixed.** The
  route is `pageContainerType: 'gutterless'`, so without explicit horizontal padding the Settings
  page (and its inner Profile/Security/.../Integration menu) sat flush against the main SideNav.
  Added `px-4 md:px-6` to the page's container. (`src/features/account/settings/index.tsx`)
- **Language moved from the header into Settings.** The header's globe-icon `LanguageSelector`
  dropdown (only ever showed "English" — implied more was live than actually was) is gone from
  `CollapsibleSide` (the layout actually in use); a new "Language" tab in Settings shows English as
  selected and four more languages (Arabic, French, Spanish, German) tagged "Coming soon", visibly
  disabled. (`src/features/account/settings/sections/Language/`)
- **Integration configuration: dialog → in-place section**, see Phase 13 above for the detail.
- **Profile dropdown icons changed** — "Settings" (was `PiUserGearDuotone`, easy to confuse with
  the header's old preferences icon) is now `PiSlidersHorizontalDuotone`; "Preferences" (opens the
  Theme Config drawer — appearance, not account settings) is now `PiPaletteDuotone`, a more honest
  icon for what it actually does. (`src/kit/template/UserProfileDropdown.tsx`)

**All of the above except two items were live-verified in a real browser this session** — started a
second dev server on port 5183 (`.claude/launch.json`'s new `dev-worktree-preview` config, so as
not to touch whatever's running on 5173) against a real, running backend, reused the existing
`member-1788641686958@test.local` test account:
- Switched dark mode **and** the "dark" color preset on together (the exact combination that was
  broken) and opened Settings — the active sidebar item now shows readable white text on a
  visibly-distinct dark pill, not white-on-white. Confirmed the sidebar/app-sidebar margin exists
  in the same screenshot.
- Language tab: English shown selected with a check mark, all four other languages shown
  correctly tagged "Coming soon".
- Profile dropdown: "Settings" and "Preferences" now render visually distinct icons.
- WorkspaceSwitcher: "Create new workspace" link opened `/workspaces/new`; filled in a name,
  submitted against the real backend, got the confirmation screen, clicked "Switch to it now", and
  the header updated to the new workspace after reload — the full self-service flow works
  end-to-end, not just in isolation.
- Users list: column header now reads "WORKSPACE" against real data.

**Not live-verified**: the Integration dialog→section conversion (this test account's new
workspace has no integrations seeded — nothing to click "Configure" on) and the Super Admin
Workspaces page (this test account isn't `super_admin` in any workspace it belongs to, so
`/workspaces` isn't reachable with it). Both were verified by `npx tsc --noEmit` + `npm run lint`
passing clean and by re-reading the changed code, not by a rendered screenshot — worth a quick
check on the other machine with a real super-admin account.

---

## What to test on the other machine before continuing

1. **Pull this branch** (`claude/react-starter-backend-sync-affdfc`, merged into `stage`) and run
   `npm run dev` **from this worktree path**, not the main checkout — that's the one mistake that
   already cost time once this session (running the old `main` checkout showed none of this work).
2. **Workspace switcher**: log in as the test account above, confirm the header shows "Personal"
   or "Default Organization" and that switching between them survives a reload.
3. **Add member**: try adding a third account (register one, then Add Member with its email) to
   either workspace, confirm it shows up for that account too.
4. **Integration settings**: open Cloudflare R2 → Configure, confirm it opens as a section in the
   Integration tab (not a dialog) with a "Back to Integrations" button, and the 5 fields render
   (values won't be there yet — see Phase 11 above for what's still needed). Not live-checked this
   session — the test account used had no integrations seeded.
5. **Create a new workspace**: WorkspaceSwitcher → "Create new workspace" → name it → "Switch to
   it now" — confirm the header updates to the new workspace. This one *was* verified live this
   session and worked end-to-end, but worth a second confirmation from a clean login.
6. **Super Admin → Settings → Workspaces tab** ("All Workspaces" section, was the standalone
   `/workspaces` nav page — nav item removed, route still works): log in as an actual
   `super_admin` account, confirm every workspace shows with an Admins column, "View members"
   opens a drawer listing that workspace's members, and clicking a member drills into *their own*
   cross-workspace list with role per workspace. Not live-checked this session — no super-admin
   credentials were available in the throwaway browser session used for verification.
7. **Dark mode + "dark" color preset together**: Preferences → pick the black theme swatch → flip
   Dark Mode on → open Settings. The active sidebar item (e.g. "Profile") should be clearly
   readable, not a white-on-white blank pill. This exact combination was the reported bug and was
   live-verified fixed this session, but confirming it again on your own machine/monitor is cheap
   insurance.
8. **Settings → Workspaces tab (everyone, not just Super Admin)**: confirm "My Workspaces" lists
   every workspace you belong to with Switch/Manage/Leave actions, "Manage" opens a drawer with a
   working rename field, a member list with a working role dropdown (this one hid a real 403 bug,
   fixed this session — see status update above), and a "Delete workspace" confirm button.
9. **Invite a brand-new email**: from that same Manage drawer, "Add or invite" → an email with no
   existing account → confirm a toast says "Invite sent", then (since Resend isn't configured yet)
   check the backend console log for `[DEV EMAIL]` output containing an `/invite/{token}` link,
   open it in a fresh/incognito tab, fill in the form, confirm "You're in!", and that the new
   account can log in. This full loop *was* live-verified this session, including a real bug found
   and fixed along the way (the accept-invite page hanging forever when visited while already
   logged in as someone else) — worth repeating once on a clean machine as extra insurance.
10. Whatever you do, **do not run `npm run dev` from `C:\workbench\projects\react-admin-starter`
    directly on `main` or `stage`** and expect to see this work reflected live-edited — always work
    from a checkout of this branch, or wait for it to land on `stage` (it now has).
