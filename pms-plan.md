# PMS — Finance Vertical Plan

Project-specific plan for the personal/organizational finance features built **on top of** the
reusable backend starter documented in `Plan.md`. Nothing in this file belongs in the starter —
if you fork the starter for a different project, delete this file.

Architecture, layer rules, CQRS conventions, Result pattern, tenant scoping, and the docs-sync /
`api-collection-sync` standing rule all carry over unchanged from `Plan.md` — this file only adds
the finance-domain phases.

---

## Phase summary

| Phase | Name | Status |
|-------|------|--------|
| 1 | Expenses Vertical Slice | ⬜ |
| 2 | Personal Subscriptions Tracking | ⬜ |
| 3 | Income + Categories + Payment Methods | ⬜ |
| 4 | CSV Export / Import | ⬜ |
| 5 | Finance Notification Triggers | ⬜ |

> **Do not confuse with `Plan.md` 8.6 "SaaS Workspace & Subscriptions"** — that is the tenant's
> subscription to *this platform* (Free/Pro/Team/Enterprise). Phase 2 here is the end user
> tracking *their own* recurring bills (Netflix, Spotify, rent). Also distinct from the
> `Customer.Subscriptions` in the generic Customers/CRM module (`Plan.md` 8.8) — that's a tenant's
> own customer's subscription to the tenant's product. Three different concepts, same word.

---

## Phase 1 — Expenses Vertical Slice ⬜

### Steps
1. Domain: `Category`, `PaymentMethod`, `Expense`, `ExpensePayment`, `Money` value object
2. EF Core configs + DbSets + seed default categories/payment methods
3. CQRS: `CreateExpense`, `GetExpenses`, `GetExpenseById`, `MarkExpensePaid` + validators
4. AutoMapper profiles
5. `ExpensesController` with permission policies (`expenses.read/create/manage` — already seeded in `PermissionCatalog`)
6. Activity log entries for every mutation
7. Migration + tests

### Exit criteria
- Full expense CRUD via API
- `MarkExpensePaid` creates payment record + updates status
- Permission policies protect endpoints
- `docs-sync` run (README.md + CLAUDE.md updated), `api-collection-sync` run (Bruno + Postman updated)

---

## Phase 2 — Personal Subscriptions Tracking ⬜

*(Renamed from "Subscriptions Vertical Slice" — this is the user's own recurring bills, not the
platform's billing plan.)*

### Steps
1. Domain: `SubscriptionTemplate`, `PersonalSubscription`, `PersonalSubscriptionPayment`
2. EF Core configs + migration
3. CQRS: `CreateTemplate`, `GetTemplates`, `SnoozeSubscription`, `ApplyPromo`, `LogPayment`
4. `PersonalSubscriptionsController`
5. Activity log entries

### Exit criteria
- Subscription CRUD + snooze + promo works
- Next billing date updates after payment logged
- `docs-sync` + `api-collection-sync` run

---

## Phase 3 — Income + Categories + Payment Methods ⬜

### Steps
1. Domain: `Income` entity
2. CQRS for Income, Categories, PaymentMethods
3. Controllers + migration

### Exit criteria
- Income CRUD + category/payment method admin endpoints work
- `docs-sync` + `api-collection-sync` run

---

## Phase 4 — CSV Export / Import ⬜

### Steps
1. CQRS: `ExportExpensesCsv`, `ExportIncomeCsv`, `ImportExpensesCsvCommand`
2. API endpoints returning `text/csv`
3. Row-level validation with aggregated error response
4. Test with real CSV files

### Exit criteria
- Exports are deterministic and versioned
- Import validates each row, returns per-row errors on failure
- `docs-sync` + `api-collection-sync` run

---

## Phase 5 — Finance Notification Triggers ⬜

*(Reinterpreted from the original "Notification Preferences" phase — the generic notification
system with per-channel preferences already exists in the starter's Account/Notifications
features, `Plan.md` 8.8. This phase only adds finance-specific *triggers* that feed into that
existing system, it does not rebuild preference plumbing.)*

### Steps
1. Background job (or MediatR post-processor) that raises a `Notification` when:
   - A `PersonalSubscription` payment is due within N days ("bill due soon")
   - Monthly spending in a `Category` exceeds a user-defined budget threshold
   - An `Expense` is marked overdue
2. Each trigger reuses the existing `SendNotificationCommand` — no new delivery infrastructure
3. Respect the user's existing per-channel preferences (`Account.UpdateMyNotifications`) —
   finance triggers do not bypass channel opt-outs

### Exit criteria
- Bill-due and budget-exceeded notifications fire correctly and respect user channel preferences
- `docs-sync` + `api-collection-sync` run
