# Auth System — Open Questions & Future Considerations (RESOLVED)

Originally: working notes from a deep-dive Q&A on the auth/session/MFA/email-verification system
built in Phase 8.7.

**Status (2026-08-23): all 18 items below have been decided and folded into `Plan.md`.** See
`Plan.md`'s **"Resolved Decisions Log (2026-08-23)"** section (right after the Phase summary
table) for the decision made on each item and which phase implements it. This file is kept only
as the historical record of the original Q&A — `Plan.md` is the source of truth for what's
actually going to be built and when.

Quick index of what was asked (decisions are in `Plan.md`, not here):

1. MFA phone-channel verification gap
2. MFA code delivery — automatic vs. explicit "send code"
3. Lost-phone / MFA recovery options
4. Testing with real (sandboxed) notification providers
5. Gap: revoked-token cascade doesn't distinguish *why* it was revoked
6. Device/IP binding on refresh
7. Gap: no proactive "new device logged in" notification
8. Frontend requirement — must dedupe concurrent token refreshes
9. Session rotation history — already available, just not surfaced
10. Docs task — `docs/auth.md` write-up
11. Phone number as a second unique identifier + login-by-phone
12. Lock phone number while phone-based MFA is enabled
13. Registration flow — verify-before-create vs. create-then-verify
14. Admin-created accounts — forced password reset + auto-verified email
15. Admin "add user" must be an invite, not a direct create
16. The big one: multi-tenant identity vs. membership split
17. Simple/internal deployments (e.g. cinema cashier/waiter accounts)
18. Dynamic SuperAdmin-level policy engine

*Next step: none — this file's job is done. New open questions should be raised directly in a
`Plan.md` phase (or a new one) rather than accumulated here again.*
