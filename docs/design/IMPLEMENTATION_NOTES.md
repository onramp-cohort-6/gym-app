# Implementation notes — business rules override mock data

Known differences between the mockups and the product, and questions that are still open. The authority for data and
statuses is [docs/gym/er-diagrams.md](../gym/er-diagrams.md), then the API. If this file disagrees with them, they win;
fix this file. The V1 scope is decided by the team, not by this list.

## Cross-cutting

- Atlantis Gym, Foundry Athletic, GYMHIVE, Alex Kareem, names, photos, dates, prices, balances, rankings, level thresholds and schedules in the HTML are mock data. Never hardcode these into reusable widgets or production state. GYMHIVE is working platform branding, not a final registered brand.
- Scope every gym-owned feature and cache to the active workspace; clear/invalidate gym-scoped state on switching. Backend membership and permission checks are authoritative. Global user identity/security are separate from gym-specific preferences.
- Use backend enums and status-specific views; do not render alternative states simultaneously or expose mock state-toggle controls. Auth, errors, loading, empty, offline and disabled states are not independent navigation destinations.
- The original DESIGN.md says every screen has a fixed top/bottom bar. Override that wording: the five main destinations use the shared shell; authentication, viewers, secondary screens and modal sheets may omit the bar. Maintain safe areas.
- Some controls/links are decorative or broken in exported HTML. No production implementation should depend on HTML scripts, Tailwind, absolute URLs, or assumed routes.
- Localize every user-facing string; Arabic sample 56 declares `lang=ar` and `dir=rtl`, but actual mirroring, text wrapping, icon direction, font loading and accessibility must be tested on Flutter.
- Existing feature rules: no follows, personal post ownership, V2 content camera, image comments, user blocking, typing indicators, message editing or per-gym message retention settings. No playlist, wearable metrics, online payment or delivery.
- Feature switches and permissions are authoritative. For unimplemented backend features use the project's coming-soon pattern with no API call.

## Screen-specific notes

| IDs | Required implementation decision / correction |
|---|---|
| 01, 12–18 | No verified PRs, points for posts, live occupancy or follow actions. Posts belong to gym. One image or video (max 60s); gallery only for content creation in V1, but QR scanner uses camera. Comments text-only, one reply level. Stories expire after 24h, views only; reply via DM if permitted. Delete only authorized own content; report posts/comments/messages; no blocking. Media visible only when Ready. Screen 14 suggests locally saved drafts; not confirmed, do not assume. |
| 02 | Change AI Coach subtitle from “Workouts & form tips” to planning gym services and sessions; no form analysis. |
| 03, 19–20 | Scan printed gym QR, then backend-confirmed location check. No personal QR or turnstile. One accepted check-in per gym-local day; location radius configurable (150m default). Already checked in is informational. Only backend awards points. |
| 05, 21–23 | Distinguish available and lifetime points. Streak is consecutive qualifying weeks (3+ visits); 4/5 visits can earn additional rewards. Eight badges: First Step, Regular, Iron Habit, Comeback, Training Buddy, Recruiter, Challenger, Podium. No invented unlock thresholds. |
| 08 | Mock form includes “Prefer not to say”; ER currently lists Male/Female. Confirm supported gender enum and required registration fields. Password rules come from the API (`PasswordPolicy`, minimum 12 by default), not from the mock (8). |
| 09 | Reset request and email confirmation are shown; complete reset/verification/forced credential flows must follow actual auth contract. No separate reset-token screen was exported. |
| 22 | Mock “Coach Tariq” awarded staff points. Only Manager and Admin may grant staff points. Ledger read-only, backend owns amounts and reasons. |
| 24 | Monthly/all-time ranking, top ten plus own rank; ties share rank. Exclude former, inactive, staff, coaches and opted-out members as specified. Opted-out state must not expose a rank. |
| 25–26 | Challenge metric is check-ins, points or sessions; automatic scoring. Top three rewards >30 points; Podium badge optional per reward, not guaranteed as mock text implies. Joined/ended states should not show incompatible actions. |
| 27–28 | General channel and DMs text only, 2,000 chars. Seen from last-read timestamp, mute, report and delete own message. Screen 28 includes an enabled composer alongside a read-only banner: disable/remove composer when partnership ends; retain history. |
| 29–33 | Respect gym visibility and DM permissions; public profile only, no private contact or accounting info. Flexible schedule allowed. Request expiry defaults to 7 days (suggested); decline cooldown defaults to 14 days, configurable. Either partner may end partnership; same-day accepted check-ins can earn buddy bonus (not workout tracking). |
| 34–37, 47 | Use actual available sessions/coach/space, backend capacity and per-service approval. Requested is not Approved. Eight booking statuses: Requested, Approved, Rejected, CancellationRequested, CancelledByStaff, Withdrawn, Attended, NoShow. Pending requests can be withdrawn; approved bookings use cancellation requests. Attendance based on accepted check-in that gym-local day, staff correction exception. No payment form or personal booking QR. |
| 38–41 | Reserve only, collect at front desk; pay at counter or eligible points. No online money payments/pickup slots. Screen 39 invents max 3 units; do not enforce unless API specifies. Availability, validity, cancel permission and quantity constraints come from backend. Points deducted at successful reservation, refunded on cancel/expiry. Statuses: Reserved, Collected, Cancelled, Expired. |
| 42–44 | RAG must cite actual gym-scoped authorized sources. Avoid “Verified Club Document” unless verification is supported; low-confidence response escalates, staff answer labeled separately, no promised response time. No internal scores/tokens or staff drafts. Assistant history access requested but not a separate exported screen; use reusable list/sheet if needed. |
| 45–47 | AI coach recommends available services, plan statuses Draft/Accepted/Declined. Member review/confirmation before submitting suggested bookings is proposed UX safeguard, not finalized product requirement. Do not silently confirm bookings or bypass approval. |
| 48 | Match on goals, experience and preferred times; mock adds attendance frequency, not in agreed matching factors. Marcus appears as coach and training partner; use real eligibility and visibility policy, not sample roles. No fabricated compatibility scores. |
| 49–53 | Use API-supported fields/preferences only. Mock notification category toggles require confirmation of supported settings. Active sessions and password actions follow starter/auth contract. Never expose tokens. |
| 54 | Member or gym can request hiding existing content; mock text mentions posts/comments only, plan also covers chats/content. Clarify actual policy and avoid promising deletion. Preserve history per backend rules. Leaving is not deleting global account. |
| 55 | Membership accounting is provisional; keep feature gated until confirmed. Read-only dues/receipts, pay/renew at front desk, no online checkout. |
| 56–57 | RTL reference and shared states are implementation examples, not independent features. Don't expose the component board as a member destination. |

## Open questions for the team

- Coach and member visibility, level thresholds, badge rules and notification settings need confirmation.
- Membership accounting (55) is provisional. Keep it behind coming soon until it is confirmed.
- The platform name, the navigation grouping and the routes in `SCREEN_MAP.md` are design proposals.
