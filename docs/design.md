# Project 3 — Subscription-Based Service Marketplace MVP
### Design & Scope Document

A two-sided service marketplace where providers list bookable services, customers reserve a slot and pay, and the platform takes a percentage cut. Includes provider onboarding via Stripe Connect, availability calendars with concurrency-safe booking, **three payment surfaces** (per-booking transactional charges, a provider→platform commission subscription, and customer→provider memberships), reviews, and a platform/admin console. The demo vertical is **local tutoring/lessons** (expandable to home/trade services later).

This document is the complete blueprint: every feature, entity, flow, endpoint, and architectural decision, with the reasoning behind each. It is the third of three portfolio projects (Project 2 — Workflow Automation Dashboard — and Project 1 — AI-Powered Support Agent — are complete and live) and the payments/marketplace stretch build. All Stripe behaviours below were verified against Stripe's current documentation rather than assumed.

---

## 1. Purpose & goals

This project closes the last of the three portfolio gaps: **production-SaaS patterns**, specifically the dimension Projects 1 and 2 didn't touch — **moving other people's money**. Where P2 proved multi-provider OAuth and background processing, and P1 proved RAG and multi-tenancy, P3 proves the cluster a large, well-paying slice of the freelance market hires for and almost nobody's public portfolio can show: a two-sided marketplace with real Stripe Connect — split payments, connected-account onboarding with KYC, payouts, refunds, and disputes.

**Four capability clusters demonstrated**
- **Two-sided marketplace domain modelling** — three actors with genuinely different trust postures and an economy between them.
- **Payments & Stripe Connect** — the scarce, high-value proof point. Test mode is fine; the integration code is identical to live.
- **Concurrency-safe booking** — availability/slot allocation where two customers can never win the same slot. The systems-correctness proof point.
- **Platform/admin operations** — fee configuration, moderation, payout and dispute oversight; the marketplace operator's control surface.

Of the three projects, Stripe Connect is the one that makes a hiring client stop scrolling. It is also genuinely the hardest, which is why §5 is the most detailed section and why the difficulty and liability are stated honestly throughout.

**Goals** (unchanged across the three projects)
- A substantial, publicly visible project on GitHub with a strong README and a live deployed demo.
- The four clusters demonstrated end-to-end.
- Zero monthly running cost — every service on a sustainable free tier.
- Clean monolith architecture with clear domain boundaries; no microservices, no over-engineering.
- Quality and depth over speed; the author writes all code, one chunk at a time, backend before associated frontend, with a verify gate between chunks.

**Audience for the deliverable:** hiring clients (often semi-technical) evaluating "can this person build my thing?", and technical reviewers who read deeper.

---

## 2. The product & its three actors

**Three actors.** The **provider** (sell side) onboards through Stripe Connect KYC, lists services, sets availability and each service's booking mode, approves/declines requests, marks delivery, and receives payouts. The **customer** (buy side) browses and searches, books a slot, pays, attends, reviews, and cancels under policy. The **platform/admin** (operator) configures the platform fee, moderates providers/services/reviews, oversees bookings, payments, payouts and disputes, and reads marketplace-wide metrics.

**Identity model.** One `User` carrying a **role set** `{Customer, Provider, Admin}`. Everyone signs up a Customer; *becoming* a provider attaches a `ProviderProfile` and a Stripe connected account — the Airbnb host/guest model. Admin is platform-internal and seeded, never self-serve.

**Mental model — four verbs: list → book → pay → settle.** A provider lists a bookable service with availability; a customer reserves a slot; payment authorizes and later captures with the platform's cut skimmed via Connect's application fee; funds settle to the provider's connected account, the platform keeps its fee. Reviews close the loop once a booking is delivered.

**"Pay" has three modes.** Per-booking (transactional), redeem-a-credit (customer membership), and the recurring membership/subscription billing itself. There is also a **provider→platform money relationship** — the commission-tier subscription — so the platform has its own recurring revenue line, not only per-booking application fees. Each actor gains a subscriber facet: a provider can subscribe *to the platform*; a customer can subscribe *to a provider*.

**Trust postures — five, one of them new to this portfolio.** A marketplace must be discoverable, so browsing and searching providers/services is a **public, anonymous read surface** (auth is required only to book). Then: authenticated **customer** actions, scoped to self; authenticated **provider** actions, scoped by provider-role + ownership; **admin**, cross-cutting read/write; and **Stripe webhooks**, no JWT, signature-verified. The public-read surface is the wrinkle P1 and P2 didn't have — and it's the right call here.

**Tenancy contrast.** Unlike P1, this is *not* multi-tenant isolation — it's a single shared marketplace with role-based ownership scoping. Same shared schema, but the enforcement model is "you own these rows," not "your tenant is invisible to other tenants." The README states the contrast deliberately: knowing *when* multi-tenancy is and isn't the right tool is itself a signal.

**Demo narrative.** A seeded tutoring marketplace: a few tutors (Maths, guitar, Angular mentoring) with real availability and Stripe test-mode connected accounts pre-onboarded; a couple of completed bookings with reviews; one pending request-to-book. The live demo has three doors — browse-and-book as a customer (Stripe test card), explore a provider dashboard (earnings, availability, a pending request to approve), and explore the admin dashboard (fee config, payouts, metrics). Read-only/test wherever a visitor could otherwise break things.

---

## 3. Scope — in / deliberately out for v1

### In scope (v1)

**Auth & identity**
- Magic-link + JWT; one `User` with role set `{Customer, Provider, Admin}`; become-a-provider flow. Admin seeded, not self-serve.

**Provider onboarding & profile**
- Stripe Connect **Express** onboarding: account create → hosted onboarding → return/refresh → `account.updated` gating (no listing or receiving until `charges_enabled` + `payouts_enabled`).
- Profile: display name, bio, photo (R2), subject/category, location/service-area, default booking mode.

**Services, availability & plans**
- Service listings: title, description, duration, price, category, booking mode (instant/request, per-service), active flag.
- Availability: recurring weekly windows + date-specific exceptions (blackouts / one-off extra slots) → computed bookable slots of the service's duration.
- Provider **membership plans**: name, price, interval, credits per period, applicable services.

**Discovery (public, anonymous)**
- Browse / search / filter providers and services; provider and service detail pages with live availability.

**Transactional booking & payment**
- Pick slot → authorize (manual-capture hold) → confirmed (instant) or pending → provider approves (request); decline/lapse voids the hold.
- Connect **destination charge + application fee** at the provider's current commission rate; capture on delivery; the deferred-charge fallback for far-out bookings (§5.5).
- Cancellation/refund under the 24h policy: void uncaptured holds; refund captured charges with transfer reversal.

**Provider subscriptions (Billing, platform = merchant of record)**
- Two commission tiers (Free / Pro); subscribe / upgrade / cancel; tier sets `application_fee_percent`; failed renewal → dunning → downgrade to Free.

**Customer memberships (Billing-on-Connect, provider = merchant of record)**
- Subscribe to a provider's plan → period-resetting credits; redeem a credit at booking instead of paying; failed renewal → suspend entitlement; cancel.

**Booking management & reviews**
- Provider: upcoming/past bookings, approve/decline requests, mark delivered, earnings view.
- Customer reviews provider after a *completed* booking; one per booking; rating + text; aggregate shown on the provider.

**Payouts & admin**
- Stripe-managed payouts to the connected account (Express default schedule); earnings read from Stripe balance/transfers/fees.
- Admin: platform fee/tier config; moderation (suspend providers/services/reviews); bookings/payments/payouts oversight; dispute visibility; marketplace metrics.

**Webhooks (signature-verified, idempotent — the P2 discipline, Stripe-specific)**
- Connect/onboarding, payments, payouts, and Billing events (full set in §5.10).

**Demo** — seeded tutoring marketplace, three doors, test-mode connected accounts and cards.

### Deliberately out of v1 (considered, deferred)

- **Live chat/messaging** between customer and provider — a whole product; v1 offers a booking-note field instead.
- **In-app dispute *resolution* console** — v1 surfaces Stripe disputes, handles `charge.dispute.created`, and supports the refund path; it does not build a mediation/evidence workflow. Documented stretch.
- **Full off-session re-authorization** for far-future holds beyond the v1 deferred-charge fallback (§5.5) — documented.
- **Platform-wide membership** (credits spendable across many providers) — explicitly out: it makes the platform hold customers' money for undelivered lessons (liability + reconciliation).
- **Multi-currency / cross-border Connect** — single currency (USD) in v1.
- **Payout-schedule control / instant payouts** — Express default automatic payouts only.
- **Tax (Stripe Tax), PDF invoices/receipts** beyond Stripe defaults; **promo codes / referrals**.
- **Waitlists, group/multi-seat sessions** — 1:1 bookings only.
- **Provider teams / multiple staff** — one provider = one calendar.
- **Inter-booking buffers** and **auto-booked recurring fixed slots** — documented next steps.
- Mobile app; multi-language; real-time availability push; review ML moderation; provider review replies.

### External dependency — verified, resolved

The payment layer assumes Stripe Connect can run from South Africa. As of 2026, Stripe does **not directly support businesses registered in South Africa** for live operation — SA sits in Stripe's extended network via Paystack. This does **not** block the project, which is explicitly **test-mode only with no real payouts**: the restriction bites on going live, not on building/demoing a Connect integration whose code is identical to live. Resolution: build on a **test-mode/sandbox platform configured as a supported country (US)**, which unlocks every Connect feature in test, and use **USD** as the currency (a US test platform avoids cross-border application-fee settlement quirks; demo prices are illustrative). This becomes a documented honesty point — the same move as P2's Google-verification handling: "test-mode demonstration; a live SA deployment would route through Paystack or a UK/US entity." One hands-on confirmation before the payment chunks: that the test-mode Connect platform can be created.

---

## 4. Two-sided domain model

Eight domain folders map to namespaces in the monolith: **Identity, Providers, Catalog, Availability, Bookings, Reviews, Subscriptions, Platform.** House style carries over from P1/P2: sequential `Guid` PKs (non-enumerable, URL-safe), enums as strings, `timestamptz` UTC, typed config as JSONB where it avoids column sprawl, secrets in separate entities.

### Entities

**Identity**
- `ApplicationUser : IdentityUser` + `DisplayName`, `IsPlatformAdmin`.
- `MagicLinkToken` — `Id`, `Email`, `UserId?`, `TokenHash`, `Purpose` (Signup/Login), `ExpiresAt`, `ConsumedAt?`, `CreatedAt`.
- `RefreshToken` — `Id`, `UserId`, `TokenHash`, `ExpiresAt`, `RevokedAt?`, `ReplacedByTokenId?`, `CreatedAt`.

**Providers**
- `ProviderProfile` — `Id`, `UserId` (FK, unique 1:1), `DisplayName`, `Bio`, `PhotoKey?` (R2 object key), `Category`, `Location`, `DefaultBookingMode` (Instant/Request), `Status` (Onboarding/Active/Suspended), `AvgRating`, `ReviewCount` (denormalized), `StripeConnectedAccountId?`, `ChargesEnabled`, `PayoutsEnabled`, `CreatedAt`, `UpdatedAt`.

**Catalog**
- `Service` — `Id`, `ProviderId` (FK), `Title`, `Description`, `Category`, `DurationMinutes`, `Price`, `Currency`, `BookingMode` (Instant/Request, defaults from the provider), `IsActive`, `CreatedAt`, `UpdatedAt`.
- `MembershipPlan` — `Id`, `ProviderId` (FK), `Name`, `Price`, `Interval` (Monthly v1), `CreditsPerPeriod`, `AppliesToScope` (AllServices/Category/SpecificServices + list), `IsActive`, `StripeProductId?`, `StripePriceId?` (on the connected account).

**Availability**
- `AvailabilityRule` — `Id`, `ProviderId`, `DayOfWeek`, `StartTime`, `EndTime`, `TimeZone` (IANA, the provider's), `IsActive`.
- `AvailabilityException` — `Id`, `ProviderId`, `Date`, `Type` (Blackout/ExtraWindow), `StartTime?`, `EndTime?`, `Reason?`.
- **No materialized slot table** (decision 2).

**Bookings**
- `Booking` — `Id`, `CustomerUserId` (FK), `ProviderId` (FK), `ServiceId` (FK), `StartUtc`, `EndUtc` (the time range the §6 exclusion constraint guards), `Status` (PendingApproval/Confirmed/Completed/Declined/Expired/Cancelled), `BookingMode` (snapshot), `PaymentMode` (PerBooking/MembershipCredit), `PriceSnapshot`, `Currency`, `CancellationReason?`, `CreatedAt`, `ConfirmedAt?`, `CompletedAt?`, `CancelledAt?`.
- `Payment` — `Id`, `BookingId` (FK, 1:1), `Kind` (Hold/DeferredCharge), `StripePaymentIntentId`, `StripeChargeId?`, `Status` (RequiresCapture/Captured/Canceled/Refunded/PartiallyRefunded/Failed), `Amount`, `Currency`, `ApplicationFeeAmount`, `CommissionPctSnapshot`, `CaptureBefore?`, `CapturedAt?`, `RefundedAt?`, `CreatedAt`.

**Reviews**
- `Review` — `Id`, `BookingId` (FK, unique — one per booking), `CustomerUserId`, `ProviderId` (denormalized for the aggregate), `Rating` (1–5), `Text?`, `IsHidden` (admin moderation), `CreatedAt`.

**Subscriptions**
- `ProviderSubscription` — `Id`, `ProviderId` (FK, unique 1:1), `Tier` (Free/Pro), `Status` (Active/PastDue/Canceled), `CurrentPeriodEnd?`, `StripeCustomerId` (provider as a platform customer), `StripeSubscriptionId?`, `CreatedAt`, `UpdatedAt`. Free is the default and carries no Stripe subscription; Pro carries one.
- `CustomerMembership` — `Id`, `CustomerUserId` (FK), `ProviderId` (FK), `MembershipPlanId` (FK), `Status` (Active/PastDue/Suspended/Canceled), `CurrentPeriodStart?`, `CurrentPeriodEnd?`, `StripeSubscriptionId?` (on the connected account), `ConnectedCustomerId` (the customer's Stripe Customer record **on that provider's connected account**), `CreatedAt`. At most **one active membership per (customer, provider)**.
- `MembershipCreditLedger` — append-only: `Id`, `CustomerMembershipId` (FK), `EntryType` (Grant/Redemption/Expiry), `Amount` (±), `BookingId?` (set on redemptions), `PeriodKey`, `CreatedAt`. Balance = sum of entries.

**Platform**
- `PlatformSettings` (singleton) — `Id`, `FreeCommissionPct`, `ProCommissionPct`, `ProPlanMonthlyPrice`, `Currency`, `CancellationWindowHours` (24), `MinLeadTimeMinutes`, `MaxHorizonDays`, `UpdatedAt`. Admin-editable.
- `ProcessedWebhookEvent` — `StripeEventId` (PK), `Type`, `ProcessedAt`. The idempotency guard.
- Moderation needs no entity of its own — it is the `Status`/`IsHidden`/`IsActive` flags already on `ProviderProfile`, `Service`, and `Review`.

### Relationships

```mermaid
erDiagram
  APPLICATION_USER ||--o| PROVIDER_PROFILE : "may become"
  APPLICATION_USER ||--o{ REFRESH_TOKEN : has
  APPLICATION_USER ||--o{ BOOKING : "books (as customer)"
  PROVIDER_PROFILE ||--o{ SERVICE : lists
  PROVIDER_PROFILE ||--o{ MEMBERSHIP_PLAN : offers
  PROVIDER_PROFILE ||--o{ AVAILABILITY_RULE : sets
  PROVIDER_PROFILE ||--o{ AVAILABILITY_EXCEPTION : overrides
  PROVIDER_PROFILE ||--o{ BOOKING : receives
  PROVIDER_PROFILE ||--|| PROVIDER_SUBSCRIPTION : "has (tier)"
  SERVICE ||--o{ BOOKING : "booked as"
  BOOKING ||--o| PAYMENT : "paid via"
  BOOKING ||--o| REVIEW : "may have"
  APPLICATION_USER ||--o{ CUSTOMER_MEMBERSHIP : holds
  PROVIDER_PROFILE ||--o{ CUSTOMER_MEMBERSHIP : "sold to"
  MEMBERSHIP_PLAN ||--o{ CUSTOMER_MEMBERSHIP : instantiates
  CUSTOMER_MEMBERSHIP ||--o{ MEMBERSHIP_CREDIT_LEDGER : meters
  PROVIDER_PROFILE {
    uuid id PK
    uuid user_id FK
    enum default_booking_mode
    enum status
    string stripe_connected_account_id
    double avg_rating
  }
  SERVICE {
    uuid id PK
    uuid provider_id FK
    int duration_minutes
    enum booking_mode
    bool is_active
  }
  BOOKING {
    uuid id PK
    uuid customer_user_id FK
    uuid provider_id FK
    uuid service_id FK
    timestamptz start_utc
    timestamptz end_utc
    enum status
    enum payment_mode
  }
  PAYMENT {
    uuid id PK
    uuid booking_id FK
    enum kind
    string stripe_payment_intent_id
    int application_fee_amount
    enum status
  }
  CUSTOMER_MEMBERSHIP {
    uuid id PK
    uuid customer_user_id FK
    uuid provider_id FK
    uuid plan_id FK
    enum status
    string connected_customer_id
  }
  MEMBERSHIP_CREDIT_LEDGER {
    uuid id PK
    uuid membership_id FK
    enum entry_type
    int amount
    uuid booking_id FK
  }
  PROVIDER_SUBSCRIPTION {
    uuid id PK
    uuid provider_id FK
    enum tier
    enum status
  }
```

### Delete / retention behaviour — the deliberate divergence from P1

P1 hard-deleted for privacy. A money marketplace can't — bookings, payments, reviews, subscriptions, and the credit ledger are financial/audit records, and the counterparty has a legitimate claim on its copy of a shared booking. So:

- **Financial/audit rows are never hard-deleted** — bookings, payments, reviews, subscriptions, ledger entries persist.
- **Providers and services soft-delete** — `ProviderProfile.Status = Suspended` / `Service.IsActive = false` — so historical bookings keep a live reference.
- **Availability rules/exceptions hard-delete freely** — bookings snapshot their own `StartUtc`/`EndUtc`, so nothing dangles.
- **Account deletion anonymizes PII** and deactivates the `ProviderProfile`, retaining financial rows.
- **Reviews are hidden (`IsHidden`), not deleted**, under admin moderation.
- **Magic-link tokens are pruned** once expired/consumed.

### The six opinionated decisions in this section

1. **Roles come from domain state, not a roles table.** Customer is implicit; Provider = "a `ProviderProfile` exists"; Admin = the `IsPlatformAdmin` flag — all emitted as JWT claims at login. Identity backs the user store and magic-link tokens, but authorization reads domain truth.
2. **Availability is computed, not materialized.** Rules + exceptions are the source of truth; the only persisted occupancy is the `Booking`. Avoids slot-row explosion and regeneration churn, keeps the calendar live, and pushes double-booking prevention onto write-time overlap detection (§6).
3. **Booking lifecycle is decoupled from payment lifecycle.** `Booking.Status` tracks the booking; authorize/capture/void/refund live on `Payment`. Same split as P2's run-status vs action-result.
4. **Credits are a ledger, not a counter.** Append-only Grant/Redemption/Expiry; balance = the sum. Auditable, idempotent (a redemption carries its `BookingId`, so a retried booking can't double-spend), and free of the "did the reset run" race. **No rollover in v1** — unused credits expire at period end.
5. **Financial-retention deletes** (above) — the considered divergence from P1.
6. **Commission is derived and centralized, snapshotted only at charge time.** Effective rate = `f(ProviderSubscription.Tier, PlatformSettings)` resolved when the charge is created, snapshotted onto `Payment` so the historical fee survives a later tier change. One function owns "what's this provider's cut right now."

### Chunk 2 as-built refinements (data foundation)

Implemented in Chunk 2; these refine the entity sketches above without changing intent:
- **PKs** are app-generated `Guid.CreateVersion7()` (time-ordered, index-local); **enums are stored as strings** via a global model convention; **every FK is `Restrict`** (no cascade) to protect financial/audit rows; decimals are `(18,2)`; `UpdatedAt` is auto-stamped on save via an `IUpdatable` marker.
- **Identity** uses `IdentityUserContext<ApplicationUser, Guid>` — no `AspNetRoles*` tables (roles come from domain state, decision 1) — and the four Identity tables are renamed to snake_case (`users`, `user_claims`, `user_logins`, `user_tokens`).
- **No JSONB in v1.** `MembershipPlan` applicability became a queryable `AppliesToScope` enum + a native Postgres `uuid[]` `AppliesToServiceIds` + a nullable `AppliesToCategory`, not one JSON blob. `MembershipPlan` also gained `Currency` and `CreatedAt`.
- **`Payment`** amounts are `long` (Stripe minor units, matching Stripe.NET); `StripeSetupIntentId` was added for the §5.5 deferred-charge branch; all Stripe-id fields are nullable (populated by their later flow/webhook).
- **`PlatformSettings`** ships placeholder defaults (commission 15% / 10%, Pro $29/mo, 24h cancel window, 120-min lead, 60-day horizon), admin-editable.
- The **§6.3 exclusion constraint** ships as raw SQL in the `InitialCreate` migration (`CREATE EXTENSION btree_gist` + `EXCLUDE USING gist (provider_id WITH =, tstzrange(start_utc, end_utc) WITH &&) WHERE status IN ('PendingApproval','Confirmed')`), verified to reject overlapping active bookings with `23P01`.

---

## 5. Stripe Connect architecture

The keystone, and where the genuine difficulty and liability live. All Stripe behaviours below are verified against current Stripe documentation.

### 5.1 The external dependency, resolved
See §3 — SA isn't a directly-supported Stripe country in 2026, but the project is test-mode-only, so we build on a **US test platform** in **USD**, document the honesty point, and confirm the platform can be created before the payment chunks.

### 5.2 Account type — Express
**Express**, not Standard or Custom. Standard hands the provider a full dashboard and makes them liable for disputes/negatives (weaker proof point — less integration). Custom means we own all KYC UI/compliance. Express is the marketplace sweet spot: Stripe hosts onboarding and identity verification, we control payout timing and branding. The honest cost: **because the platform is responsible for losses on Express connected accounts, we must vet for fraud** (revisited under disputes). Classic Express over the newer Accounts v2 API — better-documented and the right call for a v1 portfolio build.

### 5.3 Onboarding — the connected-account state machine
Create the account (`type=express`) → create a single-use **Account Link** (`type=account_onboarding`) → redirect the provider to Stripe-hosted onboarding → return to our `return_url`. A returned account might not have finished, so we **retrieve the account and check `charges_enabled`** rather than trusting the redirect, and **listen to `account.updated`** to cache capability-state changes (verifications run continuously and a capability can transition out of active later).

This maps onto `ProviderProfile.Status`: `Onboarding` until `charges_enabled && payouts_enabled`, then `Active`; a later `account.updated` that drops a capability flips dependent services to unlistable and surfaces a "finish verification" prompt (the P2 reconnect-flow pattern). Account Links are single-use and shown only to the authenticated provider in-app — never emailed; "continue onboarding" regenerates a fresh link.

### 5.4 Charge type — destination charges with an application fee
**Destination charges** (`transfer_data[destination]` + `application_fee_amount`), with `on_behalf_of` set to the provider so it's treated as merchant of record for pricing/descriptor. Flow of funds: the full charge amount lands in the connected account's pending balance, the application fee is transferred back to the platform, and **Stripe's fees come from the platform balance — the platform pays the Stripe fee out of its application fee**, reconciled via built-in application-fee reporting. The customer is a **platform** customer here (the PaymentIntent is created on the platform), which is exactly why the membership path needs a separate customer record on the connected account.

The fee is the resolved commission from §4 decision 6: `application_fee_amount = price × f(tier, settings)`, snapshotted onto `Payment` at charge time.

### 5.5 The three money surfaces

| Surface | Stripe mechanism | Merchant of record | Platform's cut |
|---|---|---|---|
| **(a) Transactional booking** | Destination charge, **manual capture** (hold) → capture on delivery | Provider (`on_behalf_of`) | `application_fee_amount` at the resolved tier |
| **(b) Provider commission subscription** | Billing subscription **billing the connected account**, Prices on the platform | Platform | The subscription fee; the tier sets surface (a)'s app-fee % |
| **(c) Customer membership** | Billing subscription **on the connected account** (Price + customer live there), `application_fee_percent` | Provider | The `application_fee_percent` on the subscription |

All three are first-class Stripe patterns (subscriptions from end customer → connected account; to bill platform end customers; to bill connected accounts). Two restrictions we design around: the platform can't update/cancel a subscription it didn't create, nor add an application fee to an invoice it didn't create; and subscriptions aren't auto-cancelled on disconnect — we cancel them and monitor via webhooks.

**The >7-day hold corner.** Uncaptured PaymentIntents are cancelled a set number of days (7 by default) after creation, but the real window is card-specific — read `capture_before` on the Charge (Visa shortened some online authorizations to 5 days in April 2024). So:
- **Booking within ~5 days:** manual-capture hold, capture on delivery (or auto-capture at slot-end). Cancellation before capture = **void** (no money moved, no fees).
- **Booking further out:** can't hold — collect a **SetupIntent** at booking (save the card, no charge), then create/confirm the PaymentIntent **off-session** at delivery (or, request-mode, at approval). `Payment.Kind` distinguishes `Hold` vs `DeferredCharge`.
- **Documented stretch:** full re-authorization closer to the slot.
We store `capture_before` on `Payment` and never assume a flat 7.

### 5.6 Cancellation, refunds, voids
- **Cancel ≥24h out, hold not captured:** void the PaymentIntent.
- **Cancel ≥24h out, already captured** (deferred-charge): refund with **`reverse_transfer=true` and `refund_application_fee=true`** for a proportional clawback — because on a destination-charge refund the connected account otherwise keeps the funds and the platform eats the loss.
- **Cancel <24h out:** no refund; the booking captures normally.
- **Membership-credit booking cancelled:** no money path — write a compensating `Grant` ledger entry (or not, per the 24h rule).

### 5.7 Disputes — the honest liability reckoning
Under destination charges, **Stripe debits dispute amounts and fees from the platform account**, and recovery is by reversing the transfer to claw funds back from the connected account. Combined with Express making the platform responsible for connected-account losses, the platform is on the hook for chargebacks and recovers from the provider (which can fail if the provider's balance is empty). v1 scope: **surface** disputes in admin, **handle** `charge.dispute.created`, support the **refund/transfer-reversal** path, document the liability plainly. No mediation/evidence console (a §3 deferral). Understanding who eats the chargeback in a marketplace is itself a senior-level signal.

### 5.8 Payouts
Express, Stripe-managed, default automatic schedule (no payout-control UI in v1). The provider **earnings view** reads from Stripe (balance, transfers, application-fee records) — Stripe is the source of truth for money, the DB for bookings.

### 5.9 Payment entities
Back-filled into §4: `Payment`, the connected-account fields on `ProviderProfile`, the Stripe-id fields on `ProviderSubscription` / `MembershipPlan` / `CustomerMembership` (including `ConnectedCustomerId` — the "same human, two Stripe customer records" wrinkle: a platform customer for pay-per-booking, a per-connected-account customer for each membership), and `ProcessedWebhookEvent`. Membership credit `Grant` entries are written on `invoice.paid`; `Expiry` on period rollover.

### 5.10 Webhooks — two endpoints, two signing secrets
The P2 discipline, Stripe-specific: **verify signature → return 200 immediately → process → dedupe on event id** (`ProcessedWebhookEvent`). Two endpoints because Connect separates platform events from connected-account events:
- **Platform** (`/api/webhooks/stripe`): `account.updated`; provider-subscription `invoice.*` and `customer.subscription.*`.
- **Connect** (`/api/webhooks/stripe/connect`): `payment_intent.succeeded`/`.canceled`/`.payment_failed`, `charge.refunded`, `charge.dispute.created`, `payout.paid`/`.failed`; membership `invoice.paid` (grant credits) / `invoice.payment_failed` (suspend entitlement) / `customer.subscription.updated`/`.deleted` that live on connected accounts.
Connected-account events carry the account context, from which we resolve the provider (the P2 pattern).

### 5.11 Where the genuine difficulty sits
**Easy-but-fiddly:** Express onboarding + `account.updated` gating. **Moderately hard:** destination charges with the hold lifecycle and the >5-day deferred-charge branch. **Genuinely hard:** the **customer membership on the connected account** (two-customer-records reconciliation, Prices-on-connected-account, idempotent credit grants tied to `invoice.paid`) and the **dispute/refund clawback** (transfer reversals, the platform-bears-it reality, partial-failure when the provider balance is empty). That hard 20% is 80% of the proof-point value.

---

## 6. Availability, slots & double-booking prevention

The systems-correctness section: availability is *computed*, and double-booking is prevented by the database itself.

### 6.1 Availability is computation, not rows
The truth is `AvailabilityRule`s (recurring weekly windows in the provider's IANA timezone), `AvailabilityException`s (date-specific blackouts/extra windows), and existing `Booking`s (the only persisted occupancy). A slot exists for a `(service, instant)` pair iff the instant is inside a window, not inside a blackout, satisfies lead-time/horizon bounds, and doesn't overlap any active booking for that provider. Nothing materialized; the calendar is always live.

### 6.2 Slot generation
Resolve each weekly rule to concrete dated windows **in the provider's timezone**, apply exceptions, **tile each window into non-overlapping slots of the service's duration from the window start**, drop slots violating **min lead time** or **max horizon**, then subtract slots overlapping any active booking for that provider. Availability windows are the provider's (service-agnostic), so different-duration services tile the same window differently — but all must avoid overlapping *any* of that provider's bookings.

### 6.3 Double-booking — a two-layer model
**The database guarantees correctness; Redis improves the experience.**

**Layer 1 — the Postgres exclusion constraint (authoritative, race-proof):**

```sql
CREATE EXTENSION IF NOT EXISTS btree_gist;
ALTER TABLE bookings ADD CONSTRAINT no_overlapping_active_bookings
  EXCLUDE USING gist (
    provider_id WITH =,
    tstzrange(start_utc, end_utc) WITH &&
  ) WHERE (status IN ('PendingApproval','Confirmed'));
```

No two active bookings for the same provider can overlap — enforced at commit, so even concurrent transactions can't both win. Terminal states are excluded by the `WHERE`, freeing the slot the moment a request is declined or a booking cancelled. Gotchas (echoing P1's pgvector ordering): `btree_gist` must exist **before** the constraint, and EF Core can't model exclusion constraints — it goes in a raw `migrationBuilder.Sql(...)` migration. On violation, Npgsql throws `PostgresException` SQLSTATE **`23P01`** → caught and surfaced as a clean 409.

**Layer 2 — the Redis ephemeral hold (UX/coordination):** a short-TTL key (`hold:{providerId}:{startUtc}`, ~5 min) reserves the slot at checkout start so a second customer is turned away *before* the Stripe round-trip, avoiding authorize-then-reject. Best-effort: if Redis is down or a hold races, the exclusion constraint still catches it. The correctness guarantee doesn't depend on the cache.

**The ordering is the engineering:** Redis hold → create the Stripe PaymentIntent (customer confirms, SCA) → on confirmation insert the booking row (the constraint is the final authority; on `23P01` → 409 + void hold) → release the Redis hold.

### 6.4 The booking state machine

| From | Event (who) | To | Payment effect | Slot |
|---|---|---|---|---|
| — | book, instant mode (customer) | **Confirmed** | authorize hold (or SetupIntent if >window) | claimed |
| — | book, request mode (customer) | **PendingApproval** | authorize hold / SetupIntent | claimed |
| PendingApproval | approve (provider) | **Confirmed** | hold stands | held |
| PendingApproval | decline (provider) | **Declined** | void hold | released |
| PendingApproval | window lapses (timer) | **Expired** | void hold | released |
| Confirmed | mark delivered (provider) / slot-end (timer) | **Completed** | capture hold / confirm deferred charge | — |
| Confirmed | cancel ≥24h (either) | **Cancelled** | void if uncaptured; else refund + `reverse_transfer` | released |
| Confirmed | cancel <24h (either) | **Cancelled** | capture as normal (no refund) | released |
| Completed | review (customer) | *(review created)* | — | — |

Membership-credit bookings follow the same lifecycle with no Stripe path; cancellation writes a compensating credit `Grant` (or not, per the 24h rule).

### 6.5 P3 needs a scheduler — the return of Hangfire
Two transitions fire on *time*: **PendingApproval → Expired** and **Confirmed → Completed** (auto-capture at slot end if the provider never marks delivery). The second is why a scheduler is required: Stripe doesn't auto-capture — an uncaptured hold is **cancelled** at `capture_before`, not captured — so without a timely capture, a delivered lesson goes unpaid. So **P1 needed no scheduler, P2 used Hangfire, P3 brings Hangfire back** — for capture-timing and request-expiry rather than P2's reports/polling. Reuse the proven P2 setup: **Hangfire in-process, `Hangfire.PostgreSql` on Neon, GitHub Actions heartbeat keeping it warm.** Mechanism: **per-booking delayed jobs** (capture at slot-end; expire at approval-window end) + a **periodic idempotent safety-net sweep**. The approval window is set shorter than the hold window so requests resolve well before `capture_before`.

### 6.6 Timezone & DST correctness
Rules live in the provider's IANA timezone; slots are resolved to concrete instants **in that zone first, then converted to UTC** for storage, the constraint, and the Stripe hold — which makes DST correct (a wall-clock rule near a DST boundary lands on the right UTC instant). Customers see slots in their own timezone; the provider's zone is the source of truth.

### 6.7 Edge cases & knobs
Blackouts remove slots; extra-window exceptions add them. Editing availability never disturbs existing bookings (they snapshot their own times); only future free slots shift. Min-lead-time and max-horizon are the bounding knobs (`PlatformSettings` globals in v1). An inter-booking buffer is a clean later add, deliberately out of v1.

---

## 7. Auth — magic link + JWT — and the role/authorization model

### 7.1 Why magic link — and why it's the third distinct auth model
P1 and P2 used email/password + JWT. P3 goes **passwordless via magic link** because it fits a marketplace's dominant motion (anonymous browser → booker, no password to invent mid-purchase), drops a whole surface (password storage/reset/breach), and pairs with the customer→provider upgrade. Across the three projects: password+JWT, password+JWT, passwordless+JWT — a deliberate spread.

### 7.2 The round trip
One unified "continue with email" entry handles signup and login. Enter email → server generates a single-use token, stores **only its hash**, emails the link via Resend → a frontend route verifies server-side → the API issues an access + refresh JWT pair. First-time email creates the user (`Signup`); known email authenticates (`Login`); identical UX.

### 7.3 Token security
Cryptographically-random token (256-bit), **stored hashed**, **single-use** (`ConsumedAt`), **short TTL** (10–15 min). The request endpoint is **enumeration-safe** (identical response whether or not the email exists). Issuance is **rate-limited** per email and per IP. The verify step consumes the token and redirects to a *fixed* destination (no open-redirect).

### 7.4 Session architecture — the BFF (and the P1 cross-site-cookie problem, solved)
SvelteKit deployed via `adapter-cloudflare` runs its server hooks as Pages Functions, same-origin with the browser — so we use a **thin BFF**: the magic link points at a SvelteKit server route → it verifies against the .NET API, receives the JWT pair, and stores it in an **HttpOnly, Secure, `SameSite=Lax`, same-origin** session cookie. The browser holds only a first-party session cookie; the BFF attaches the bearer server-side when forwarding to the API. P1's third-party-cookie fragility doesn't arise. The .NET side is unchanged — it validates JWTs and rotates refresh tokens (`RefreshToken`) exactly as before; the BFF persists the latest refresh token and silently refreshes. **Fallback** (if the BFF is more than wanted): the P1 pattern — static SPA, access token in memory, refresh in a `SameSite=None; Secure` cross-site cookie.

### 7.5 Authorization — enforcing the five postures
Roles are claims derived at login from domain state (decision 1): Customer always; Provider iff a `ProviderProfile` exists; Admin iff `IsPlatformAdmin`. Then:
- **Anonymous read** — discovery GETs unauthenticated; CORS allows the Pages origin.
- **Customer** — `[Authorize]`; queries scope to `CustomerUserId` from the token. Reviews require an owned, completed booking.
- **Provider** — `[Authorize]` + Provider claim + **ownership** via ASP.NET Core **resource-based authorization**; plus the **onboarding gate** (no listing/receiving until `charges_enabled && payouts_enabled`).
- **Admin** — `[Authorize(Policy="PlatformAdmin")]`; cross-cutting.
- **Webhooks** — no JWT; Stripe signature verification is the auth.

The dual-role model makes authorization **action-scoped, not session-scoped**: the same token carries both Customer and Provider claims; the endpoint decides which scoping applies, so a tutor books another tutor's lesson with the same login.

### Chunk 3 as-built refinements (auth + BFF)

Implemented in Chunk 3; these refine the §7 sketch without changing intent:
- **JWT** is symmetric **HS256** (one API issues + validates its own tokens). Config in `Jwt:*` — `SigningKey` (≥32 bytes, secret), issuer/audience `service-marketplace`, **access 15 min**, **refresh 30 days (rotating)**. JwtBearer runs with `MapInboundClaims=false` and `NameClaimType="sub"`/`RoleClaimType="role"` so claims stay verbatim. Claims: `sub`, `email`, and multi-valued `role` (`customer` always; `provider` **+ `provider_id`** iff a `ProviderProfile` exists; `admin` iff `IsPlatformAdmin`) — built by one `AuthClaimsFactory` from domain state. `PlatformAdmin` policy = `RequireRole("admin")`.
- **Magic-link token**: 256-bit `RandomNumberGenerator` value (Base64Url in the link), stored only as a **lowercase-hex SHA-256** hash (high-entropy input ⇒ a fast hash is correct, not bcrypt). **15-min TTL, single-use** via an atomic `ExecuteUpdateAsync` that flips `ConsumedAt` from null (race-safe). The **user is created at verify time**, not request time (keeps the request path enumeration-safe and the user table clean). `Purpose` = Signup/Login is server-internal; the request response is identical either way.
- **Anti-abuse**: request is **enumeration-safe** (constant response) + a **per-email in-memory throttle** (cooldown + hourly cap via `IMemoryCache`), and `request`/`verify`/`refresh`/`demo-login` sit behind an **IP-partitioned rate-limit policy** (`auth`, 20/min). In-memory, single-instance — the documented §8.1 posture.
- **Refresh rotation** revokes the presented token and links `ReplacedByTokenId`; **replay of a revoked token revokes the user's whole active refresh set** (family revocation). Verified end-to-end.
- **Email** behind `IEmailSender`: **Resend** (official SDK, `AddResend`) when `Resend:ApiKey` is set, else a **console dev sink** that logs the link — so local auth works with no Resend domain.
- **Endpoints** (`/api/auth`): `magic/request`, `magic/verify`, `refresh`, `logout`, `me`, `demo-login`. `logout` is **possession-based** (revokes the presented refresh token, no `[Authorize]`) so it works with an expired access token. `demo-login` is **config-gated** (`Auth:DemoLoginEnabled`; mapped only when on) and get-or-creates three persona users (`demo.{customer,provider,admin}@marketplace.test`; admin gets `IsPlatformAdmin`) — the three demo doors.
- **Validation**: FluentValidation established here via a reusable `ValidationFilter<T>` endpoint filter + `WithValidation<T>()` extension (Common/) — the pattern every later domain reuses.
- **AuthResponse is lean** — tokens + expiries only. The BFF derives identity by decoding the (self-issued, trusted) access token; `GET /me` is the authoritative identity read.
- **BFF (§7.4) as built**: the access + refresh pair is sealed with **AES-GCM (Web Crypto, key = SHA-256 of `SESSION_SECRET`)** into a single `session` cookie — **HttpOnly, `Secure` (prod), SameSite=Lax, same-origin** — with **no server session store**. `hooks.server.ts` unseals, **silently refreshes** when the access token is within 15s of expiry (re-sealing the cookie), and sets `locals.user` + `locals.accessToken`. Routes: `/auth` (`?/request`, `?/demo` actions), `/auth/verify` (GET → seal → **fixed** redirect to `/`, no open redirect), `/logout` (POST → revoke + clear). BFF env: `PUBLIC_API_BASE_URL` (browser), `API_BASE_URL` (server), `SESSION_SECRET` (server). Internal links use SvelteKit `resolve()` (satisfies `svelte/no-navigation-without-resolve`; the project-wide convention going forward).
- **Packages**: `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.9, `Resend` 0.6.0, `FluentValidation.DependencyInjectionExtensions` 12.1.1.

---

## 8. Where Upstash Redis & Cloudflare R2 each earn their place

Scrutinised honestly — uses are justified or cut, not manufactured.

### 8.1 Upstash Redis — one genuine job
Redis carries **exactly one load-bearing job in v1: the §6.3 slot-hold** — a TTL-keyed reservation (`SET hold:… NX EX 300`), the textbook Redis primitive (atomic set-if-absent + auto-expiry, no rows, no janitor). On a strictly single instance an in-memory cache would function too, but it would be lost on every redeploy and wrong the instant a second instance runs — Upstash makes the reservation deployment-survivable and scale-correct. The four things deliberately **not** put on Redis:
- **Rate limiting** → in-memory (single instance; Redis-backed only matters across instances — documented upgrade).
- **Webhook idempotency** → Postgres `ProcessedWebhookEvent` (durable, auditable financial record).
- **Session store** → none needed (the BFF holds a self-contained encrypted cookie).
- **Caching** → deferred (computed availability is the candidate, but premature at demo scale and the invalidation cost isn't worth it).

Knowing when *not* to reach for Redis is the signal as much as the slot-hold.

### 8.2 Cloudflare R2 — user-uploaded images
The clear-cut case: provider profile photos (`ProviderProfile.PhotoKey`) can't live in Postgres; R2 stores them free with **no egress fees**, Cloudflare-native. The pattern is **presigned direct upload** (S3-compatible): client requests a presigned PUT URL → uploads **straight to R2** (bytes never transit Render) → we persist only the object **key** (serving strategy stays swappable). Provider photos are public listing content → **public-read** serving (CDN-backed). Hardening at presign time: content-type allowlist + size cap, keys namespaced by provider id; EXIF-stripping is a documented next step. Service images are the same pattern repeated (optional one-per-service) — kept out of v1 to avoid scope bleed.

---

## 9. API surface by domain

Minimal APIs with `MapGroup` per domain, `ProblemDetails`, FluentValidation, offset+limit pagination. **The client never sends its own user/provider id — both derived from the token server-side.** Posture legend: **[Pub]** anonymous · **[Cust]** customer · **[Prov]** provider claim + ownership (+ onboarding gate where noted) · **[Adm]** admin · **[Hook]** Stripe-signature-verified.

**Auth & session**
- `POST /api/auth/magic/request` **[Pub]** · `POST /api/auth/magic/verify` **[Pub]**
- `POST /api/auth/refresh` **[Pub+refresh]** · `POST /api/auth/logout` **[Cust/Prov]** · `GET /api/auth/me` **[auth]**
- `POST /api/auth/demo-login` **[Pub]** — seeded persona session (customer / provider / admin door)

**Provider onboarding & profile**
- `POST /api/provider/onboard` **[Cust→Prov]** · `POST /api/provider/onboard/refresh` **[Prov]** · `GET /api/provider/onboard/status` **[Prov]**
- `GET/PUT /api/provider/me` **[Prov]** · `POST /api/provider/me/photo/presign` **[Prov]** → client uploads direct → `PUT /api/provider/me` sets `PhotoKey`

**Discovery (public)**
- `GET /api/providers` **[Pub]** · `GET /api/providers/{id}` **[Pub]** · `GET /api/providers/{id}/services` **[Pub]** · `GET /api/services/{id}` **[Pub]**
- `GET /api/providers/{id}/availability?serviceId&from&to` **[Pub]** — the §6 slot generator
- `GET /api/providers/{id}/membership-plans` **[Pub]** · `GET /api/providers/{id}/reviews` **[Pub]**

**Services, availability & plans (provider-owned)**
- `GET/POST /api/provider/services` **[Prov]** (create gated on `charges_enabled`) · `PUT/DELETE /api/provider/services/{id}` **[Prov+owner]** (soft delete)
- `GET/POST /api/provider/availability/rules` · `PUT/DELETE …/rules/{id}` **[Prov+owner]**
- `GET/POST /api/provider/availability/exceptions` · `DELETE …/exceptions/{id}` **[Prov+owner]**
- `GET/POST /api/provider/membership-plans` **[Prov]** (creates Stripe Product/Price on the connected account) · `PUT/DELETE …/{id}` **[Prov+owner]**

**Booking & payment (customer)** — reserve → pay → commit (§6.3)
- `POST /api/bookings` **[Cust]** — reserve: Redis hold + free-check → create manual-capture PaymentIntent / DeferredCharge SetupIntent / redeem credit → `{ bookingDraftId, clientSecret?, paymentMode }`
- `POST /api/bookings/{id}/confirm` **[Cust]** — after SCA, commit the row (constraint authoritative; `23P01` → 409 + void)
- `GET /api/bookings` · `GET /api/bookings/{id}` **[Cust+owner]** · `POST /api/bookings/{id}/cancel` **[Cust]**

**Provider booking management**
- `GET /api/provider/bookings` **[Prov]** · `POST …/{id}/approve` · `…/decline` · `…/complete` · `…/cancel` **[Prov+owner]**

**Reviews**
- `POST /api/bookings/{id}/review` **[Cust+owner, Completed only]**

**Subscriptions**
- Provider tier: `GET /api/provider/subscription` **[Prov]** · `POST …/checkout` **[Prov]** · `POST …/cancel` **[Prov]**
- Customer membership: `POST /api/memberships/checkout` **[Cust]** · `GET /api/memberships` **[Cust]** · `POST /api/memberships/{id}/cancel` **[Cust]**

**Dashboards & earnings**
- `GET /api/customer/summary` **[Cust]** · `GET /api/provider/summary` **[Prov]** · `GET /api/provider/earnings` **[Prov]** (reads Stripe)

**Admin / platform**
- `GET /api/admin/metrics` **[Adm]** · `GET /api/admin/providers` · `POST …/{id}/suspend` **[Adm]** · `GET /api/admin/services` · `…/suspend` **[Adm]**
- `GET /api/admin/reviews` · `POST …/{id}/hide` **[Adm]** · `GET /api/admin/bookings` **[Adm]** · `GET /api/admin/disputes` **[Adm]** · `GET/PUT /api/admin/settings` **[Adm]**

**Webhooks & ops**
- `POST /api/webhooks/stripe` **[Hook]** (platform events) · `POST /api/webhooks/stripe/connect` **[Hook]** (connected-account events)
- `GET /health` **[Pub]** · `/hangfire` **[Adm]** (secured)

---

## 10. Deployment plan

No custom domain, but the §7.4 BFF means the browser never talks to the API cross-site, so P1's third-party-cookie problem isn't present.

### What lives where
- **SvelteKit frontend + BFF** → **Cloudflare Pages** (`adapter-cloudflare`; server hooks as Pages Functions)
- **API + in-process Hangfire** → **Render** free web service
- **Database + Hangfire storage** → **Neon Postgres** (with `btree_gist`)
- **Slot-holds** → **Upstash Redis** · **Images** → **Cloudflare R2** · **Email** → **Resend**
- **Payments** → **Stripe** (test mode, US platform, USD) · **Heartbeat** → **GitHub Actions** → `/health`
- **Secrets** → Render env vars (API) + Pages env vars (BFF); `dotnet user-secrets` + Stripe CLI locally

### Order
1. **Pin the API URL** — Stripe webhook endpoints + onboarding return/refresh URLs depend on it.
2. **Neon** — connection string, `CREATE EXTENSION btree_gist`, initial migration including the exclusion constraint (raw SQL).
3. **Stripe** — account, test mode, complete the Connect **platform profile**, enable Express + branding; create the **two webhook endpoints** + capture **both signing secrets**; test API keys.
4. **Upstash + R2** — create the Redis db and R2 bucket; **set R2 bucket CORS to the Pages origin**; capture credentials.
5. **API → Render** — Dockerfile (.NET 10), env vars (Neon conn in Npgsql key-value form, Stripe keys + both secrets, Upstash, R2, Resend, JWT key, US/USD config), **forwarded-headers first**, **CORS for the Pages origin in all environments**, migrate-on-startup, secured `/hangfire`.
6. **Frontend → Cloudflare Pages** — `adapter-cloudflare`; Pages env (API base URL, BFF cookie-signing secret).
7. **Heartbeat** — GitHub Actions cron → `/health` every ~10–12 min (keeps Render warm, Neon unsuspended, Hangfire firing, demo instant).
8. **Register/verify webhooks** — Stripe CLI locally first, then live test events at the deployed endpoints.
9. **Seed demo** — tutors, availability, completed bookings + reviews, a pending request, pre-onboarded test connected accounts, admin persona.

Both Render and Pages auto-deploy on push to `main`.

### Gotchas
**Carried over:** forwarded-headers first (HTTPS scheme + real client IP, .NET 10 `KnownIPNetworks`); CORS in all environments (P1's bug); Npgsql key-value connection string; Dockerfile for .NET 10 with workstation GC and `ASPNETCORE_URLS` → `$PORT`; migrate-on-startup; Neon autosuspend handled by the heartbeat; non-fatal demo seeder.

**New to P3:** two Stripe webhook secrets; `btree_gist` before the exclusion constraint; R2 bucket CORS for direct uploads; BFF env on Pages (API URL + cookie secret); **Hangfire-in-process reprise** (the capture jobs are correctness-critical — a cold instance that misses a capture window costs real test money); the Connect platform profile + per-country onboarding toggle.

**Honest divergence:** P1/P2 persisted Data Protection keys to Neon because they encrypted stored secrets. **P3 stores no per-user secret needing Data Protection** (Stripe holds connected-account auth; magic-link tokens are hashed; the BFF session is encrypted on the Pages side), so the persisted-key-ring gotcha likely doesn't bite — flagged rather than cargo-culted; add it only if a Data Protection use creeps in.

---

## 11. README & portfolio framing

A product page with technical depth below the fold; the hero leads with the proof point — a working marketplace that takes a payment, splits it, and pays a provider out.

**Structure:** title + pitch + badges · **hero (three doors + GIF)** — book & pay as a customer / run a provider dashboard / operate the platform as admin · what it does (+ three example flows) · screenshots (search, availability calendar, booking-and-pay, provider earnings, admin metrics/fee config) · how it works (the money-flow diagram from §5.5 + the reserve→pay→commit diagram + stack table) · tech stack · **notable engineering decisions** · scope (in/out, honest) · run it locally (Stripe test-mode + Stripe CLI setup) · project structure (eight domains) · about/author · license.

**Notable decisions section** (what a reviewer reads for): the exclusion-constraint double-booking guarantee · the auth-and-capture hold lifecycle + the >5-day deferred-charge branch · the **customer-membership-on-connected-account** (the genuinely hard Stripe combination) · the **dispute-liability reckoning** · magic-link + the BFF that sidesteps cross-site cookies · the honest tool accounting (Redis one job, four it doesn't; R2 clean) · the test-mode / SA-via-Paystack note.

**Demo script / seed spec (doubles as the GIF and seed data):**
- **Door 1 — Customer:** browse tutors → open a tutor → availability calendar → pick a slot → pay with a Stripe test card (the hold) → **Confirmed** → subscribe to a membership → book a second lesson **redeeming a credit** → cancel a booking, watch the void/refund.
- **Door 2 — Provider:** a seeded tutor's dashboard → earnings (from Stripe) → availability editor → **a pending request to approve** → mark a delivered lesson complete (**watch the capture, earnings tick up**) → the Pro-tier commission subscription.
- **Door 3 — Admin:** marketplace metrics (GMV, fee revenue) → moderation → fee/tier config → a surfaced dispute.

**The GIF** is the money story in one loop: browse → pick slot → pay (test card) → **Confirmed** → provider marks delivered → **Captured** → earnings increment.

**Seed:** tutors (Maths, guitar, Angular mentoring) with USD pricing, availability rules, pre-onboarded test connected accounts, a couple of completed bookings with reviews, one active membership with credits, one pending request, an admin persona.

**"What this proves":**
- **Stripe Connect** (Express, destination charges + application fee, payouts) → *"I'll build the marketplace that takes payment, splits it, and pays your sellers out."* (headline)
- **Two subscription surfaces** (membership-on-connected-account + provider commission tiers) → *"recurring billing layered on a marketplace — the hard Stripe combination."*
- **Exclusion-constraint booking** → *"two customers will never get the same slot — guaranteed by the database, not hoped for in code."*
- **Hold lifecycle + dispute liability** → *"I handle the money lifecycle and who's liable, not just the happy-path charge."*
- **Three-actor domain + role-based authz** → *"I model two-sided marketplaces correctly."*
- **Magic-link + BFF** → *"passwordless, secure sessions without cross-site-cookie fragility."*
- **Honest tool selection** → *"I reach for the right tool — and I know when not to."*
- **Zero-cost across six services, deployed** → *"end-to-end, on a budget, actually shipped."*

---

## 12. Tech stack summary

**Frontend:** SvelteKit (+ a thin BFF via `adapter-cloudflare` Pages Functions). **Backend:** ASP.NET Core (.NET 10), EF Core, Minimal APIs, **Hangfire in-process**. **Database:** Neon Postgres (+ `btree_gist` for the exclusion constraint, + `Hangfire.PostgreSql`). **Auth:** ASP.NET Core Identity (passwordless magic link) + JWT, held in a same-origin BFF session. **Payments:** Stripe Connect — Express onboarding, destination charges + application fee, and two subscription surfaces (provider commission tier via platform Billing; customer membership on the connected account with `application_fee_percent`); test mode, US platform, USD. **Coordination:** Upstash Redis (the slot-hold). **Object storage:** Cloudflare R2 (images, presigned direct upload). **Email:** Resend. **Hosting:** Cloudflare Pages (frontend + BFF) · Render free web service (API + Hangfire). **Ops:** GitHub Actions heartbeat.

**Deliberate contrasts with P1/P2:** **Hangfire is back** (P1 had none — here payment-capture timing makes it correctness-critical); **no multi-tenant isolation** (role-based ownership in a single shared marketplace, the opposite of P1's tenant walls); a **public anonymous read surface** (neither P1 nor P2 had one); and a **third distinct auth model** (passwordless + BFF). Each contrast signals a tool chosen for the problem, not by habit.
