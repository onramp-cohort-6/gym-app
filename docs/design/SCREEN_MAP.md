# Screen map

All 57 exported references. IDs 01–05 were assigned for the original five unnumbered folders; others match Stitch. Links are to unmodified HTML. Navigation destinations below are a proposed implementation map, not a confirmed router/API contract. A range means related references, not every screen must link directly. Module numbers come from the original project plan and are only a grouping.

## Foundation

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [01 — Home](screens/home/code.html) | Primary tab; active gym switcher, feed, stories, Reels, composer, notifications | 7, 1, 10 | 11, 12–18, 50 |
| [02 — Explore](screens/explore/code.html) | Primary tab; challenges, rankings, services, shop, AI, partners | 3–6, 8, 11 | 24–26, 29, 34–48 |
| [03 — QR Check-in](screens/qr_check_in/code.html) | Primary action/tab; printed QR scanner and location | 4 | 19, 20 |
| [04 — Chats](screens/chats/code.html) | Primary tab; General, DMs, partner discovery and requests | 8 | 27–33 |
| [05 — My Profile](screens/my_profile/code.html) | Primary tab; stats, badges, account shortcuts | 1, 4 | 21–23, 37, 41, 49, 51, 55 |

## Authentication and gyms

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [06 — Welcome & Language](screens/06_welcome_language/code.html) | Pre-auth entry; splash/loading uses same brand | 1 | 07, 08 |
| [07 — Sign In](screens/07_sign_in/code.html) | Email or username authentication | 1 | 08, 09, 10 or 01 |
| [08 — Create Account](screens/08_create_account/code.html) | Registration | 1 | 07, 10 |
| [09 — Forgot Password](screens/09_forgot_password/code.html) | Request reset and confirmation; actual reset flow per API | 1 | 07 |
| [10 — Join a Gym](screens/10_join_a_gym/code.html) | Join code, preview, confirmation, invalid code | 1 | 01, 11 |
| [11 — Gym Switcher](screens/11_gym_switcher/code.html) | Modal from header/settings | 1 | 01, 10 |

## Community

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [12 — Post Detail](screens/12_post_detail/code.html) | Post, comments, one reply level, likes | 7 | 18, 30 |
| [13 — Create Content](screens/13_create_content/code.html) | Post/reel/story composer and gallery selection | 7 | 14 |
| [14 — Media Upload](screens/14_media_upload/code.html) | Preview, processing, success, retry | 7 | 01, 13 |
| [15 — Reels Viewer](screens/15_reels_viewer/code.html) | Full-screen vertical reels | 7 | 12, 18, 30 |
| [16 — Story Viewer](screens/16_story_viewer/code.html) | Full-screen story, DM reply where allowed | 7, 8 | 17, 28 |
| [17 — Story Viewers](screens/17_story_viewers/code.html) | Own story viewer sheet | 7 | 16, 30 |
| [18 — Report Content](screens/18_report_content/code.html) | Post/comment/message report sheet | 9 | Return to origin |

## Gamification

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [19 — Check-in Success](screens/19_check_in_success/code.html) | Accepted check-in and points breakdown | 4 | 01, 21 |
| [20 — Check-in Refused](screens/20_check_in_refused/code.html) | QR/location errors and already checked in | 4 | 03, 01 |
| [21 — Points & Level](screens/21_points_level/code.html) | Balance vs lifetime, level, streak, progress | 4 | 22–24, 38 |
| [22 — Points History](screens/22_points_history/code.html) | Read-only transaction ledger | 4 | 21 |
| [23 — Badges](screens/23_badges/code.html) | Eight official badges and details | 4 | 05, 21 |
| [24 — Leaderboard](screens/24_leaderboard/code.html) | Monthly/all-time, top 10 plus own rank | 4 | 30, 52 |
| [25 — Challenges](screens/25_challenges/code.html) | Active/joined/ended challenges | 5 | 26 |
| [26 — Challenge Detail](screens/26_challenge_detail/code.html) | Join, score, standings, rewards | 5 | 25 |

## Messaging and partners

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [27 — General Channel](screens/27_general_channel/code.html) | Gym-wide text chat | 8 | 18, 30 |
| [28 — Direct Chat](screens/28_direct_chat/code.html) | DMs, seen, deleted, read-only states | 8 | 18, 30, 33 |
| [29 — Find Training Partners](screens/29_find_training_partners/code.html) | Search/filter eligible members | 8, 1 | 30–32, 48 |
| [30 — Member Profile](screens/30_member_profile/code.html) | Other member public profile | 1, 8 | 28, 31 |
| [31 — Train Together Request](screens/31_train_together_request/code.html) | Modal with optional suggested time | 8 | 32 |
| [32 — Partner Requests](screens/32_partner_requests/code.html) | Incoming/outgoing and five statuses | 8 | 30, 33 |
| [33 — My Partnership](screens/33_my_partnership/code.html) | Active/ended partnership and chat | 8 | 28, 29 |

## Services and shop

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [34 — Services](screens/34_services/code.html) | Group and personal training catalog | 3 | 35, 37 |
| [35 — Service Detail](screens/35_service_detail/code.html) | Service, session, coach, capacity | 3 | 36 |
| [36 — Book a Session](screens/36_book_a_session/code.html) | Select available session and request | 3 | 37 |
| [37 — My Bookings](screens/37_my_bookings/code.html) | Eight statuses; withdraw/request cancellation | 3 | 35, 36 |
| [38 — Gym Shop](screens/38_gym_shop/code.html) | Catalog, categories and points prices | 6 | 39, 41 |
| [39 — Product Detail](screens/39_product_detail/code.html) | Quantity, price, stock, policy | 6 | 40 |
| [40 — Reserve Product](screens/40_reserve_product/code.html) | Counter or points, confirm reservation | 6, 4 | 41 |
| [41 — My Reservations](screens/41_my_reservations/code.html) | Four statuses, expiry, allowed cancel | 6 | 39 |

## AI

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [42 — AI Gym Assistant](screens/42_ai_gym_assistant/code.html) | RAG chat, source citations, staff escalation | 11 | 43, 44 |
| [43 — Source Citations](screens/43_source_citations/code.html) | Authorized source excerpts modal | 11 | 42 |
| [44 — Staff Escalation](screens/44_staff_escalation/code.html) | Awaiting/answered/closed states | 11 | 42 |
| [45 — AI Coach](screens/45_ai_coach/code.html) | Goal, experience, preferred schedule | 11 | 46 |
| [46 — AI Coach Plan](screens/46_ai_coach_plan/code.html) | Plan draft, acceptance, suggested services | 11 | 35, 47 |
| [47 — AI Booking Requests](screens/47_ai_booking_requests/code.html) | Confirm requests and review results | 11, 3 | 37, 46 |
| [48 — AI Buddy Suggestions](screens/48_ai_buddy_suggestions/code.html) | Explain matches and dismiss/request | 11, 8 | 30, 31, 49 |

## Account and polish

| ID / reference | Purpose | Module | Related references |
|---|---|---|---|
| [49 — Edit Profile](screens/49_edit_profile/code.html) | Global account vs per-gym profile fields | 1 | 05, 51 |
| [50 — Notifications](screens/50_notifications/code.html) | Gym-scoped alerts, read state, deep links | 10 | Related entity |
| [51 — App Settings](screens/51_app_settings/code.html) | Settings hub and language sheet | 1 | 10, 11, 49, 52–54 |
| [52 — Privacy & Preferences](screens/52_privacy_preferences/code.html) | Gym privacy and supported notification preferences | 1, 10 | 51 |
| [53 — Account & Security](screens/53_account_security/code.html) | Password, sessions and sign out | 1 | 51, 07 |
| [54 — Leave Gym](screens/54_leave_gym/code.html) | Confirm, request content hiding, post-departure | 1 | 10, 11 |
| [55 — Membership Overview](screens/55_membership_overview/code.html) | Provisional read-only plans, dues, receipts | 2 | 05, 51 |
| [56 — Arabic RTL Reference](screens/56_arabic_rtl_reference/code.html) | Localized Home variant, not a separate feature | 1, 7 | Same as 01 |
| [57 — Shared UI States](screens/57_shared_ui_states/code.html) | Gallery of conditional reusable widgets | All | Not a production destination |
