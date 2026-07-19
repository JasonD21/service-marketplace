# Project 3 — Subscription-Based Service Marketplace MVP
### Design & Scope Document

A two-sided service marketplace where providers list bookable services, customers reserve a slot and pay, and the platform takes a percentage cut. Includes provider payout onboarding via **Paystack** (a South-Africa-native rail), availability calendars with concurrency-safe booking, an **escrow money flow** (platform-held funds released to the provider on delivery), **three payment surfaces** (per-booking transactional charges, a provider→platform commission subscription, and customer→provider memberships), reviews, and a platform/admin console. The demo vertical is **local tutoring/lessons** (expandable to home/trade services later).

This document is the complete blueprint: every feature, entity, flow, endpoint, and architectural decision, with the reasoning behind each. It is the third of three portfolio projects (Project 2 — Workflow Automation Dashboard — and Project 1 — AI-Powered Support Agent — are complete and live) and the payments/marketplace stretch build. The payment rail is **Paystack** (the original Stripe Connect design couldn't be onboarded from South Africa — see §3/§5); all Paystack behaviours below were verified against current Paystack documentation rather than assumed.

---

## 1. Purpose & goals

This project closes the last of the three portfolio gaps: **production-SaaS patterns**, specifically the dimension Projects 1 and 2 didn't touch — **moving other people's money**. Where P2 proved multi-provider OAuth and background processing, and P1 proved RAG and multi-tenancy, P3 proves the cluster a large, well-paying slice of the freelance market hires for and almost nobody's public portfolio can show: a two-sided marketplace with a real payment rail (**Paystack**) — split payments, programmatic payouts (Transfers), an escrow money-state-machine held in our own domain, refunds, and disputes.

**Four capability clusters demonstrated**
- **Two-sided marketplace domain modelling** — three actors with genuinely different trust postures and an economy between them.
- **Payments & marketplace escrow (Paystack)** — the scarce, high-value proof point: split payments, programmatic payouts (Transfers), and a hold-until-delivered escrow modelled in our own domain.
- **Concurrency-safe booking** — availability/slot allocation where two customers can never win the same slot. The systems-correctness proof point.
- **Platform/admin operations** — fee configuration, moderation, payout and dispute oversight; the marketplace operator's control surface.

Of the three projects, the payments/escrow marketplace is the one that makes a hiring client stop scrolling. It is also genuinely the hardest, which is why §5 is the most detailed section and why the difficulty and liability are stated honestly throughout. (The rail is Paystack rather than Stripe because Stripe can't be onboarded from South Africa — §3; the marketplace/escrow engineering is what's being demonstrated, and it's rail-agnostic.)

**Goals** (unchanged across the three projects)
- A substantial, publicly visible project on GitHub with a strong README and a live deployed demo.
- The four clusters demonstrated end-to-end.
- Zero monthly running cost — every service on a sustainable free tier.
- Clean monolith architecture with clear domain boundaries; no microservices, no over-engineering.
- Quality and depth over speed; the author writes all code, one chunk at a time, backend before associated frontend, with a verify gate between chunks.

**Audience for the deliverable:** hiring clients (often semi-technical) evaluating "can this person build my thing?", and technical reviewers who read deeper.

---

## 2. The product & its three actors

**Three actors.** The **provider** (sell side) sets up a **Paystack payout account** (a transfer recipient), lists services, sets availability and each service's booking mode, approves/declines requests, marks delivery, and receives payouts. The **customer** (buy side) browses and searches, books a slot, pays, attends, reviews, and cancels under policy. The **platform/admin** (operator) configures the platform fee, moderates providers/services/reviews, oversees bookings, payments, payouts and disputes, and reads marketplace-wide metrics.

**Identity model.** One `User` carrying a **role set** `{Customer, Provider, Admin}`. Everyone signs up a Customer; *becoming* a provider attaches a `ProviderProfile` and a Paystack transfer recipient — the Airbnb host/guest model. Admin is platform-internal and seeded, never self-serve.

**Mental model — four verbs: list → book → pay → settle.** A provider lists a bookable service with availability; a customer reserves a slot; payment is **collected to the platform** and **held in escrow**; on delivery the platform **releases** the provider's share via a Paystack Transfer and keeps its fee. Reviews close the loop once a booking is delivered.

**"Pay" has three modes.** Per-booking (transactional escrow), redeem-a-credit (customer membership), and the recurring membership/subscription billing itself. There is also a **provider→platform money relationship** — the commission-tier subscription — so the platform has its own recurring revenue line, not only per-booking fees. Each actor gains a subscriber facet: a provider can subscribe *to the platform*; a customer can subscribe *to a provider*.

**Trust postures — five, one of them new to this portfolio.** A marketplace must be discoverable, so browsing and searching providers/services is a **public, anonymous read surface** (auth is required only to book). Then: authenticated **customer** actions, scoped to self; authenticated **provider** actions, scoped by provider-role + ownership; **admin**, cross-cutting read/write; and **Paystack webhooks**, no JWT, signature-verified. The public-read surface is the wrinkle P1 and P2 didn't have — and it's the right call here.

**Tenancy contrast.** Unlike P1, this is *not* multi-tenant isolation — it's a single shared marketplace with role-based ownership scoping. Same shared schema, but the enforcement model is "you own these rows," not "your tenant is invisible to other tenants." The README states the contrast deliberately: knowing *when* multi-tenancy is and isn't the right tool is itself a signal.

**Demo narrative.** A seeded tutoring marketplace: a few tutors (Maths, guitar, Angular mentoring) with real availability and Paystack test-mode payout recipients pre-set; a couple of completed bookings with reviews; one pending request-to-book. The live demo has three doors — browse-and-book as a customer (Paystack test card), explore a provider dashboard (earnings, availability, a pending request to approve), and explore the admin dashboard (fee config, payouts, metrics). Read-only/test wherever a visitor could otherwise break things.

---

## 3. Scope — in / deliberately out for v1

### In scope (v1)

**Auth & identity**
- Magic-link + JWT; one `User` with role set `{Customer, Provider, Admin}`; become-a-provider flow. Admin seeded, not self-serve.

**Provider onboarding & profile**
- **Paystack payout onboarding**: collect bank + account number → (optional) Validate Account → **create a Transfer Recipient** (`recipient_code`); no listing or receiving until **payout-ready** (recipient present). Synchronous — no KYC redirect or capability webhook.
- Profile: display name, bio, photo (R2), subject/category, location/service-area, default booking mode.

**Services, availability & plans**
- Service listings: title, description, duration, price, category, booking mode (instant/request, per-service), active flag.
- Availability: recurring weekly windows + date-specific exceptions (blackouts / one-off extra slots) → computed bookable slots of the service's duration.
- Provider **membership plans**: name, price, interval, credits per period, applicable services.

**Discovery (public, anonymous)**
- Browse / search / filter providers and services; provider and service detail pages with live availability.

**Transactional booking & payment (Paystack escrow)**
- Pick slot → **collect to the platform** (Paystack Initialize Transaction, ZAR) → confirmed (instant) or pending → provider approves (request); funds **held in escrow** in our ledger.
- On delivery → **release**: Transfer `(amount − platform fee)` to the provider's recipient; platform keeps its fee at the current commission rate.
- Cancellation/refund under the 24h policy: refund the collected charge before release; escrow reversed.

**Provider subscriptions (platform = merchant of record)**
- Two commission tiers (Free / Pro) via Paystack **Plan + Subscription**; subscribe / upgrade / cancel; tier sets the platform fee %; failed renewal → dunning → downgrade to Free.

**Customer memberships (Paystack subaccount split, provider = settled party)**
- Subscribe to a provider's plan → period-resetting credits; redeem a credit at booking instead of paying; the provider is settled their share via **subaccount split**; failed renewal → suspend entitlement; cancel.

**Booking management & reviews**
- Provider: upcoming/past bookings, approve/decline requests, mark delivered, earnings view.
- Customer reviews provider after a *completed* booking; one per booking; rating + text; aggregate shown on the provider.

**Payouts & admin**
- **Paystack Transfers** to the provider's recipient on release; earnings read from our ledger, reconciled against transfer status via webhook.
- Admin: platform fee/tier config; moderation (suspend providers/services/reviews); bookings/payments/payouts oversight; dispute visibility; marketplace metrics.

**Webhooks (signature-verified, idempotent — the P2 discipline)**
- A single Paystack endpoint (HMAC-SHA512): `charge.success`, `transfer.*`, `refund.processed`, subscription events (full set in §5.9).

**Demo** — seeded tutoring marketplace, three doors, test-mode payout recipients and cards.

### Deliberately out of v1 (considered, deferred)

- **Live chat/messaging** between customer and provider — a whole product; v1 offers a booking-note field instead.
- **In-app dispute *resolution* console** — v1 surfaces disputes/chargebacks, handles the dispute webhook, and supports the refund path; it does not build a mediation/evidence workflow. Documented stretch.
- **Delayed / off-session re-collection** for far-future bookings — v1 collects at booking and holds in escrow; a "collect closer to the slot" flow is documented but out.
- **Platform-wide membership** (credits spendable across many providers) — explicitly out: it makes the platform hold customers' money for undelivered lessons (liability + reconciliation).
- **Multi-currency / cross-border** — single currency (**ZAR**) in v1.
- **Payout-schedule control / instant payouts** — Paystack default settlement schedule only.
- **Tax, PDF invoices/receipts** beyond Paystack defaults; **promo codes / referrals**.
- **Waitlists, group/multi-seat sessions** — 1:1 bookings only.
- **Provider teams / multiple staff** — one provider = one calendar.
- **Inter-booking buffers** and **auto-booked recurring fixed slots** — documented next steps.
- Mobile app; multi-language; real-time availability push; review ML moderation; provider review replies.

### External dependency — the payment rail (resolved: Paystack, not Stripe)

The original design used **Stripe Connect**. In practice Stripe **cannot be onboarded from South Africa** — you can't create the account — so the rail is **Paystack**, which is SA-native and, unlike the Stripe workaround, **live-capable in ZAR** (not merely a test-mode demonstration). Paystack accepts **individual / "Starter"** signups (no company registration; test keys are issued immediately, activation docs apply only to going live), and its **Transfers**, **subaccounts/splits**, and **Validate Account** APIs are all available for SA in ZAR — everything the marketplace needs.

The trade-off is honest: Stripe Connect is the more famous marketplace buzzword, but Paystack has **no auth-and-hold**, so the escrow (hold-until-delivered, then release) moves into **our own domain/ledger** with Paystack doing the money movement — a *stronger* systems story (the correctness is ours, DB-guaranteed), and one that actually runs from South Africa. Full architecture in §5. There is **no official Paystack .NET SDK**; we integrate via a small typed `PaystackClient` over `HttpClient`.

---

## 4. Two-sided domain model

Eight domain folders map to namespaces in the monolith: **Identity, Providers, Catalog, Availability, Bookings, Reviews, Subscriptions, Platform.** House style carries over from P1/P2: sequential `Guid` PKs (non-enumerable, URL-safe), enums as strings, `timestamptz` UTC, typed config as JSONB where it avoids column sprawl, secrets in separate entities.

### Entities

**Identity**
- `ApplicationUser : IdentityUser` + `DisplayName`, `IsPlatformAdmin`.
- `MagicLinkToken` — `Id`, `Email`, `UserId?`, `TokenHash`, `Purpose` (Signup/Login), `ExpiresAt`, `ConsumedAt?`, `CreatedAt`.
- `RefreshToken` — `Id`, `UserId`, `TokenHash`, `ExpiresAt`, `RevokedAt?`, `ReplacedByTokenId?`, `CreatedAt`.

**Providers**
- `ProviderProfile` — `Id`, `UserId` (FK, unique 1:1), `DisplayName`, `Bio`, `PhotoKey?` (R2 object key), `Category`, `Location`, `DefaultBookingMode` (Instant/Request), `Status` (Onboarding/Active/Suspended), `AvgRating`, `ReviewCount` (denormalized), `PaystackRecipientCode?` (transfer recipient), `BankCode?`, `BankName?`, `AccountNumberLast4?`, `AccountName?`, `CreatedAt`, `UpdatedAt`. **Payout-ready** = a `PaystackRecipientCode` exists.

**Catalog**
- `Service` — `Id`, `ProviderId` (FK), `Title`, `Description`, `Category`, `DurationMinutes`, `Price`, `Currency`, `BookingMode` (Instant/Request, defaults from the provider), `IsActive`, `CreatedAt`, `UpdatedAt`.
- `MembershipPlan` — `Id`, `ProviderId` (FK), `Name`, `Price`, `Interval` (Monthly v1), `CreditsPerPeriod`, `AppliesToScope` (AllServices/Category/SpecificServices + list), `IsActive`, `PaystackPlanCode?`, `PaystackSubaccountCode?` (the provider's split subaccount).

**Availability**
- `AvailabilityRule` — `Id`, `ProviderId`, `DayOfWeek`, `StartTime`, `EndTime`, `TimeZone` (IANA, the provider's), `IsActive`.
- `AvailabilityException` — `Id`, `ProviderId`, `Date`, `Type` (Blackout/ExtraWindow), `StartTime?`, `EndTime?`, `Reason?`.
- **No materialized slot table** (decision 2).

**Bookings**
- `Booking` — `Id`, `CustomerUserId` (FK), `ProviderId` (FK), `ServiceId` (FK), `StartUtc`, `EndUtc` (the time range the §6 exclusion constraint guards), `Status` (PendingApproval/Confirmed/Completed/Declined/Expired/Cancelled), `BookingMode` (snapshot), `PaymentMode` (PerBooking/MembershipCredit), `PriceSnapshot`, `Currency`, `CancellationReason?`, `CreatedAt`, `ConfirmedAt?`, `CompletedAt?`, `CancelledAt?`.
- `Payment` — `Id`, `BookingId` (FK, 1:1), `PaystackReference` (transaction ref), `PaystackTransactionId?`, `Status` (Initialized/Held/Released/Refunded/PartiallyRefunded/Failed — the escrow state), `Amount`, `Currency` (ZAR), `PlatformFeeAmount`, `CommissionPctSnapshot`, `PaystackTransferCode?` (set on release), `TransferStatus?` (Pending/Success/Failed/Reversed), `CollectedAt?`, `ReleasedAt?`, `RefundedAt?`, `CreatedAt`.

**Reviews**
- `Review` — `Id`, `BookingId` (FK, unique — one per booking), `CustomerUserId`, `ProviderId` (denormalized for the aggregate), `Rating` (1–5), `Text?`, `IsHidden` (admin moderation), `CreatedAt`.

**Subscriptions**
- `ProviderSubscription` — `Id`, `ProviderId` (FK, unique 1:1), `Tier` (Free/Pro), `Status` (Active/PastDue/Canceled), `CurrentPeriodEnd?`, `PaystackCustomerCode?` (provider as a platform customer), `PaystackSubscriptionCode?`, `CreatedAt`, `UpdatedAt`. Free is the default and carries no Paystack subscription; Pro carries one.
- `CustomerMembership` — `Id`, `CustomerUserId` (FK), `ProviderId` (FK), `MembershipPlanId` (FK), `Status` (Active/PastDue/Suspended/Canceled), `CurrentPeriodStart?`, `CurrentPeriodEnd?`, `PaystackSubscriptionCode?`, `PaystackCustomerCode?` (the customer's Paystack customer), `CreatedAt`. Settlement to the provider is via the plan's **subaccount split**. At most **one active membership per (customer, provider)**.
- `MembershipCreditLedger` — append-only: `Id`, `CustomerMembershipId` (FK), `EntryType` (Grant/Redemption/Expiry), `Amount` (±), `BookingId?` (set on redemptions), `PeriodKey`, `CreatedAt`. Balance = sum of entries.

**Platform**
- `PlatformSettings` (singleton) — `Id`, `FreeCommissionPct`, `ProCommissionPct`, `ProPlanMonthlyPrice`, `Currency`, `CancellationWindowHours` (24), `MinLeadTimeMinutes`, `MaxHorizonDays`, `UpdatedAt`. Admin-editable.
- `ProcessedWebhookEvent` — `EventKey` (PK — a stable dedupe key: event type + Paystack reference/id), `Type`, `ProcessedAt`. The idempotency guard.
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
    string paystack_recipient_code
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
    string paystack_reference
    string paystack_transfer_code
    int platform_fee_amount
    enum status
  }
  CUSTOMER_MEMBERSHIP {
    uuid id PK
    uuid customer_user_id FK
    uuid provider_id FK
    uuid plan_id FK
    enum status
    string paystack_customer_code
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
- **`Payment`** amounts are `long` (minor units — ZAR cents). *Payment-provider pivot:* Chunk 2 originally shipped Stripe-shaped id fields; these are superseded by the Paystack fields in the entity list above (`PaystackReference`/`PaystackTransferCode`/escrow `Status`) and are migrated as the payment chunks land — `ProviderProfile` in Chunk 4, `Payment` in Chunks 6–7. All provider-id fields are nullable (populated by their later flow/webhook).
- **`PlatformSettings`** ships placeholder defaults (commission 15% / 10%, Pro plan monthly price, 24h cancel window, 120-min lead, 60-day horizon), admin-editable. Currency is **ZAR**.
- The **§6.3 exclusion constraint** ships as raw SQL in the `InitialCreate` migration (`CREATE EXTENSION btree_gist` + `EXCLUDE USING gist (provider_id WITH =, tstzrange(start_utc, end_utc) WITH &&) WHERE status IN ('PendingApproval','Confirmed')`), verified to reject overlapping active bookings with `23P01`.

---

## 5. Payment architecture — Paystack escrow marketplace

The keystone. **Stripe Connect was the original rail; it's replaced by Paystack** because Stripe won't onboard a South African business (see §3). Paystack is SA-native (ZAR, **live-capable — not merely test-mode**), and the swap pushes the marketplace's correctness *into our own domain* — a stronger systems story than leaning on a provider's built-in primitives. All Paystack behaviours below are verified against current Paystack documentation.

### 5.1 The external dependency, resolved
See §3 — Stripe won't onboard SA, so the payment rail is **Paystack** (individual/Starter signup, test keys immediate, live-capable in ZAR). No US-platform workaround and no test-mode-only caveat on the rail itself. Integration is a small typed `PaystackClient` over `HttpClient` (Bearer secret key, REST + JSON) — there is no official .NET SDK, and a hand-rolled client is cleaner and demonstrates the integration directly.

### 5.2 The escrow model — platform-held funds, released on delivery
Paystack has **no auth-and-hold** (no manual-capture equivalent). So the marketplace's hold-and-release lives in **our** ledger, with Paystack doing the actual money movement:
- **Collect** — at booking, **Initialize Transaction**: the customer pays the **platform** (merchant of record) in ZAR via Paystack Checkout (redirect or inline). `charge.success` confirms it.
- **Hold** — the funds sit in the platform's Paystack balance; the `Payment` row marks them **held in escrow** against the booking. Nothing reaches the provider yet.
- **Release** — on delivery, **Transfer** `(amount − platform fee)` to the provider's **transfer recipient** (their SA bank account); the platform keeps its fee.
- **Refund** — cancellation under policy calls Paystack **Refund**; escrow is reversed.

The platform fee is the resolved commission (§4 decision 6), snapshotted onto `Payment` at charge time — pure arithmetic, since we own the split. This is exactly how real SA marketplaces operate ("platform collects → holds → pays out"), because instant-split rails don't hold.

### 5.3 Provider payout onboarding — a transfer recipient, not KYC
No hosted KYC/onboarding redirect (there's no Stripe-Express-style sub-merchant — the **platform** is the merchant). A provider becomes **payout-ready** by giving bank details we turn into a **Transfer Recipient**:
- List SA banks (`/bank?currency=ZAR`), collect bank + account number, optionally **Validate Account** (an SA-specific Paystack API) to confirm the account name, then **Create Transfer Recipient** (`type=basa`, ZAR) → store `recipient_code` on `ProviderProfile`.
- `ProviderProfile.Status`: `Onboarding` until a recipient exists and the required profile fields are set, then `Active`. Recipient creation is **synchronous** — no capability webhook at onboarding (contrast Stripe's `account.updated`).
- The onboarding gate for listing/receiving is "**payout-ready**" (`recipient_code` present) rather than Stripe's `charges_enabled`.

### 5.4 The three money surfaces

| Surface | Paystack mechanism | Merchant of record | Platform's cut |
|---|---|---|---|
| **(a) Transactional booking** | Initialize Transaction (collect to platform) → **Transfer on delivery** to the provider's recipient | Platform | `platform fee`, retained before the transfer, at the resolved tier |
| **(b) Provider commission subscription** | Paystack **Plan + Subscription** billing the provider on the platform's account | Platform | The subscription fee; the tier sets surface (a)'s fee % |
| **(c) Customer membership** | Paystack **subaccount split** (provider settled their share of each membership charge) | Provider | The split percentage the platform retains |

(a) is the escrow flow above. (b) and (c) are detailed in their chunks (10/11); (c) uses **subaccounts/splits** — Paystack's instant-settlement primitive — where an escrow hold isn't wanted (a membership isn't tied to one undelivered lesson).

### 5.5 Cancellation, refunds
- **Cancel ≥24h out, not yet released:** **Refund** the collected charge; escrow reversed, no transfer made.
- **Cancel ≥24h out, already released** (edge — provider marked delivered early): refund from the platform and claw the transfer back where possible; otherwise a platform loss surfaced to admin. Kept rare by releasing at slot-end.
- **Cancel <24h out:** no refund; escrow releases to the provider as normal.
- **Membership-credit booking cancelled:** no money path — write a compensating `Grant` ledger entry (or not, per the 24h rule).

### 5.6 Disputes & chargebacks — the honest reckoning
Because the **platform is merchant of record**, a chargeback hits the **platform's** Paystack balance, and the platform recovers from the provider. Recovery is clean when escrow hasn't been released (we simply don't release it); if already released it may fail — a platform loss. v1 scope: **surface** disputes/chargebacks in admin, handle the relevant webhook, support the **refund** path, document the liability plainly. No mediation/evidence console (a §3 deferral). Who eats the chargeback in a marketplace is itself a senior-level signal.

### 5.7 Payouts & earnings
Provider payouts are the **Transfers** made on release — Paystack pushes to the recipient's SA bank on the default settlement schedule. The provider **earnings view** reads from our `Payment`/ledger rows (the source of truth for what's owed), reconciled against Paystack transfer status via webhook (the source of truth for whether a payout settled).

### 5.8 Payment entities
Back-filled into §4: `Payment` (Paystack `reference`, `transfer_code`, escrow/transfer status, `PlatformFeeAmount`, `CommissionPctSnapshot`), the `PaystackRecipientCode` + bank snapshot on `ProviderProfile`, the Paystack ids on `ProviderSubscription` / `MembershipPlan` / `CustomerMembership` (plan/subscription/subaccount codes), and `ProcessedWebhookEvent`. Membership credit `Grant` entries are written on the membership renewal event; `Expiry` on period rollover.

### 5.9 Webhooks — one endpoint, HMAC-verified
The P2 discipline: **verify signature → return 200 immediately → process → dedupe** (`ProcessedWebhookEvent`). Paystack uses a **single** webhook URL for all events, signed as **HMAC-SHA512 of the raw body with the secret key** (`x-paystack-signature`):
- `charge.success` — a booking collection (confirm booking, mark escrow held) or a membership renewal (grant credits).
- `transfer.success` / `transfer.failed` / `transfer.reversed` — the release payout to a provider.
- `refund.processed` — a cancellation refund.
- provider-tier subscription events.
Events carry a `reference`/`data` payload from which we resolve the booking or provider. Dedupe on a stable key (event type + reference/id).

### 5.10 The scheduler still earns its place
Two transitions fire on *time* (§6.5): **PendingApproval → Expired** (request lapses) and **Confirmed → Completed** (auto-**release** at slot-end if the provider never marks delivery). Without a timely release a delivered lesson goes unpaid — so Hangfire returns for per-booking delayed jobs (release at slot-end; expire at approval-window end) plus a periodic idempotent safety-net sweep.

### 5.11 Where the genuine difficulty sits
**Easy:** payout onboarding (a synchronous transfer recipient). **Moderately hard:** the escrow lifecycle in our ledger (collect → hold → release/transfer, idempotent against webhook retries) and refund reversal. **Genuinely hard:** the **customer membership via subaccount split** (settlement reconciliation, idempotent credit grants tied to the renewal event) and the **chargeback/refund reckoning** (platform-bears-it, partial recovery). That hard 20% is 80% of the proof-point value.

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

**Layer 2 — the Redis ephemeral hold (UX/coordination):** a short-TTL key (`hold:{providerId}:{startUtc}`, ~5 min) reserves the slot at checkout start so a second customer is turned away *before* the Paystack round-trip, avoiding pay-then-reject. Best-effort: if Redis is down or a hold races, the exclusion constraint still catches it. The correctness guarantee doesn't depend on the cache.

**The ordering is the engineering:** Redis hold → initialize the Paystack transaction (customer pays) → on `charge.success` insert the booking row + mark escrow held (the constraint is the final authority; on `23P01` → 409 + refund) → release the Redis hold.

### 6.4 The booking state machine

| From | Event (who) | To | Payment effect | Slot |
|---|---|---|---|---|
| — | book, instant mode (customer) | **Confirmed** | collect → escrow held | claimed |
| — | book, request mode (customer) | **PendingApproval** | collect → escrow held | claimed |
| PendingApproval | approve (provider) | **Confirmed** | escrow stands | held |
| PendingApproval | decline (provider) | **Declined** | refund | released |
| PendingApproval | window lapses (timer) | **Expired** | refund | released |
| Confirmed | mark delivered (provider) / slot-end (timer) | **Completed** | **release**: Transfer to provider | — |
| Confirmed | cancel ≥24h (either) | **Cancelled** | refund (escrow reversed) | released |
| Confirmed | cancel <24h (either) | **Cancelled** | release as normal (no refund) | released |
| Completed | review (customer) | *(review created)* | — | — |

Membership-credit bookings follow the same lifecycle with no money path; cancellation writes a compensating credit `Grant` (or not, per the 24h rule).

### 6.5 P3 needs a scheduler — the return of Hangfire
Two transitions fire on *time*: **PendingApproval → Expired** and **Confirmed → Completed** (auto-**release** at slot end if the provider never marks delivery). The second is why a scheduler is required: escrow funds sit with the platform until we transfer them, so without a timely release a delivered lesson goes unpaid (and a request left un-actioned should expire and refund, not linger). So **P1 needed no scheduler, P2 used Hangfire, P3 brings Hangfire back** — for release-timing and request-expiry rather than P2's reports/polling. Reuse the proven P2 setup: **Hangfire in-process, `Hangfire.PostgreSql` on Neon, GitHub Actions heartbeat keeping it warm.** Mechanism: **per-booking delayed jobs** (release at slot-end; expire at approval-window end) + a **periodic idempotent safety-net sweep**.

### 6.6 Timezone & DST correctness
Rules live in the provider's IANA timezone; slots are resolved to concrete instants **in that zone first, then converted to UTC** for storage, the constraint, and the payment reference — which makes DST correct (a wall-clock rule near a DST boundary lands on the right UTC instant). Customers see slots in their own timezone; the provider's zone is the source of truth.

### 6.7 Edge cases & knobs
Blackouts remove slots; extra-window exceptions add them. Editing availability never disturbs existing bookings (they snapshot their own times); only future free slots shift. Min-lead-time and max-horizon are the bounding knobs (`PlatformSettings` globals in v1). An inter-booking buffer is a clean later add, deliberately out of v1.

### Chunk 5 as-built refinements (catalog, availability & discovery)

Implemented in Chunk 5:
- **Slot generator** (`Availability/SlotGenerator.cs`) is a pure, deterministic function over rules + exceptions − active bookings, using **NodaTime** (tzdb) for DST-correct wall-clock→UTC — `AtLeniently` resolves skipped/ambiguous local times rather than throwing. Windows resolve to UTC intervals and tile from the window start into service-duration slots; slots too soon (min-lead), past the horizon, or overlapping a blackout/booking are dropped; results are deduped + sorted. Exceptions carry no timezone of their own, so they resolve in the provider's zone (taken from the rules). Slots are emitted as UTC; clients render them in the visitor's zone.
- **Catalog** (`CatalogService`): provider service CRUD, **create gated on payout-ready** (a reusable `Common/ProviderWriteGate`: NotProvider→404, NotPayoutReady→403), soft-delete via `IsActive`; public `GET /api/services/{id}` (active only). Edits/deletes are owner-scoped (non-owned id → 404, no existence leak).
- **Availability CRUD** (`AvailabilityService`): weekly rules + date exceptions, owner-scoped, hard-delete; IANA timezone validated against the same tzdb the generator uses (`Availability/TimeZones.cs`).
- **Discovery** (`DiscoveryService`): anonymous browse/search (category + name ILIKE, offset/limit `Common/PagedResult`), showing only `Active` providers with ≥1 active service; provider + service detail; the public `GET /api/providers/{id}/availability?serviceId&from&to`.
- **Currency**: the pre-Paystack `USD` defaults on `Service`/`Booking`/`PlatformSettings` were corrected to **ZAR**, and the `PlatformSettings` singleton is now seeded on startup (required for the slot lead-time/horizon bounds; the full demo seed is Chunk 13).
- **JSON**: a global `JsonStringEnumConverter` — enums serialize and bind as names (`"Instant"`/`"Request"`) across the API. Frontend internal links use SvelteKit `resolve()`; query-only pagination on the root route is the one documented exception.
- Package: **NodaTime 3.3.3**.

### Chunk 6 as-built refinements (booking mechanics, money stubbed)

Implemented in Chunk 6; Chunk 7 swaps the money stub for Paystack collect→hold→release on this skeleton:
- **Create** (`Bookings/BookingService`): the requested `startUtc` is **re-validated against the live §6.2 generator** (±1 day around the UTC date to cover provider-zone boundaries) — the client's instant is only trusted for exact membership. Insert commits directly (no charge yet); a **`23P01` from the exclusion constraint surfaces as 409** "slot no longer available", same as a stale-slot mismatch. Instant → `Confirmed`; Request → `PendingApproval`. Price/mode/currency snapshotted; `PaymentMode=PerBooking` with **no `Payment` row** until Chunk 7. Bookable only from an Active, **payout-ready** provider; booking your own service is rejected.
- **Booking note**: `Booking.CustomerNote` (≤500 chars) — the §3 stand-in for chat, collected at booking and shown to the provider.
- **Customer surface** (`/api/bookings`): create, list (newest first), get, cancel — owner-scoped (non-owned id → 404). Cancel allowed from PendingApproval/Confirmed before start; the response's `refundEligible` flag (start − now ≥ `CancellationWindowHours`) drives the Chunk 7 refund and is informational meanwhile.
- **Provider surface** (`/api/provider/bookings`): list with `filter=pending|upcoming|past`, and guarded transitions — approve/decline from `PendingApproval`, complete from `Confirmed`, cancel from either before start. **Invalid transitions → 409**, never silent mutation.
- **Hangfire is in** (§6.5): in-process server + `Hangfire.PostgreSql` on Neon (`hangfire` schema, auto-created). Per-booking delayed jobs scheduled at create — **request expiry** at `min(now + RequestApprovalWindowHours, StartUtc)` and **auto-complete at `EndUtc`** (where the escrow release attaches in Chunk 7) — plus a **10-minute idempotent safety-net sweep** (`booking-sweep`). Every job re-checks state before acting. `/hangfire` dashboard is mapped with `RequireAuthorization("PlatformAdmin")` (JWT bearer). Verified live: an expired request flipped `PendingApproval → Expired` via the scheduled job and its slot returned to availability.
- **New knob**: `PlatformSettings.RequestApprovalWindowHours` (default 24; migration backfills the existing singleton — a column default of 0 would expire requests instantly).
- **Frontend**: provider-detail slots are bookable buttons (signed-out → links to `/auth`) with a booking sheet (note + mode-aware CTA) and Confirmed/Request-sent success states; `/account` is **My bookings** (status badges, policy-aware cancel); the dashboard gains a **Bookings** tab (pending approve/decline, upcoming complete/cancel, history).
- Packages: **Hangfire.AspNetCore 1.8.24**, **Hangfire.PostgreSql 1.21.1**.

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
- **Provider** — `[Authorize]` + Provider claim + **ownership** via ASP.NET Core **resource-based authorization**; plus the **payout-ready gate** (no listing/receiving until a Paystack recipient exists).
- **Admin** — `[Authorize(Policy="PlatformAdmin")]`; cross-cutting.
- **Webhooks** — no JWT; Paystack HMAC-SHA512 signature verification is the auth.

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

Minimal APIs with `MapGroup` per domain, `ProblemDetails`, FluentValidation, offset+limit pagination. **The client never sends its own user/provider id — both derived from the token server-side.** Posture legend: **[Pub]** anonymous · **[Cust]** customer · **[Prov]** provider claim + ownership (+ payout-ready gate where noted) · **[Adm]** admin · **[Hook]** Paystack-signature-verified.

**Auth & session**
- `POST /api/auth/magic/request` **[Pub]** · `POST /api/auth/magic/verify` **[Pub]**
- `POST /api/auth/refresh` **[Pub+refresh]** · `POST /api/auth/logout` **[Cust/Prov]** · `GET /api/auth/me` **[auth]**
- `POST /api/auth/demo-login` **[Pub]** — seeded persona session (customer / provider / admin door)

**Provider onboarding & profile**
- `GET /api/provider/banks` **[auth]** — SA bank list for the payout form · `POST /api/provider/payout-account` **[Cust→Prov]** — bank details → (optional validate) → **create transfer recipient** (creates the `ProviderProfile` on first call) · `GET /api/provider/payout-account` **[Prov]** — payout status
- `GET /api/provider/onboard/status` **[Prov]** — payout-ready + profile-complete rollup
- `GET/PUT /api/provider/me` **[Prov]** · `POST /api/provider/me/photo/presign` **[Prov]** → client uploads direct → `PUT /api/provider/me` sets `PhotoKey` *(photo deferred to the R2 chunk)*

**Discovery (public)**
- `GET /api/providers` **[Pub]** · `GET /api/providers/{id}` **[Pub]** · `GET /api/providers/{id}/services` **[Pub]** · `GET /api/services/{id}` **[Pub]**
- `GET /api/providers/{id}/availability?serviceId&from&to` **[Pub]** — the §6 slot generator
- `GET /api/providers/{id}/membership-plans` **[Pub]** · `GET /api/providers/{id}/reviews` **[Pub]**

**Services, availability & plans (provider-owned)**
- `GET/POST /api/provider/services` **[Prov]** (create gated on **payout-ready**) · `PUT/DELETE /api/provider/services/{id}` **[Prov+owner]** (soft delete)
- `GET/POST /api/provider/availability/rules` · `PUT/DELETE …/rules/{id}` **[Prov+owner]**
- `GET/POST /api/provider/availability/exceptions` · `DELETE …/exceptions/{id}` **[Prov+owner]**
- `GET/POST /api/provider/membership-plans` **[Prov]** (creates a Paystack Plan + split subaccount) · `PUT/DELETE …/{id}` **[Prov+owner]**

**Booking & payment (customer)** — reserve → pay → commit (§6.3)
- `POST /api/bookings` **[Cust]** — reserve: Redis hold + free-check → **initialize Paystack transaction** / redeem credit → `{ bookingDraftId, authorizationUrl?, reference?, paymentMode }`
- `POST /api/bookings/{id}/confirm` **[Cust]** — after payment, commit the row (constraint authoritative; `23P01` → 409 + refund). Also driven by the `charge.success` webhook.
- `GET /api/bookings` · `GET /api/bookings/{id}` **[Cust+owner]** · `POST /api/bookings/{id}/cancel` **[Cust]**

**Provider booking management**
- `GET /api/provider/bookings` **[Prov]** · `POST …/{id}/approve` · `…/decline` · `…/complete` · `…/cancel` **[Prov+owner]**

**Reviews**
- `POST /api/bookings/{id}/review` **[Cust+owner, Completed only]**

**Subscriptions**
- Provider tier: `GET /api/provider/subscription` **[Prov]** · `POST …/checkout` **[Prov]** · `POST …/cancel` **[Prov]**
- Customer membership: `POST /api/memberships/checkout` **[Cust]** · `GET /api/memberships` **[Cust]** · `POST /api/memberships/{id}/cancel` **[Cust]**

**Dashboards & earnings**
- `GET /api/customer/summary` **[Cust]** · `GET /api/provider/summary` **[Prov]** · `GET /api/provider/earnings` **[Prov]** (from the ledger, reconciled with Paystack transfer status)

**Admin / platform**
- `GET /api/admin/metrics` **[Adm]** · `GET /api/admin/providers` · `POST …/{id}/suspend` **[Adm]** · `GET /api/admin/services` · `…/suspend` **[Adm]**
- `GET /api/admin/reviews` · `POST …/{id}/hide` **[Adm]** · `GET /api/admin/bookings` **[Adm]** · `GET /api/admin/disputes` **[Adm]** · `GET/PUT /api/admin/settings` **[Adm]**

**Webhooks & ops**
- `POST /api/webhooks/paystack` **[Hook]** (single endpoint — `charge.success`, `transfer.*`, `refund.processed`, subscription events; HMAC-SHA512)
- `GET /health` **[Pub]** · `/hangfire` **[Adm]** (secured)

---

## 10. Deployment plan

No custom domain, but the §7.4 BFF means the browser never talks to the API cross-site, so P1's third-party-cookie problem isn't present.

### What lives where
- **SvelteKit frontend + BFF** → **Cloudflare Pages** (`adapter-cloudflare`; server hooks as Pages Functions)
- **API + in-process Hangfire** → **Render** free web service
- **Database + Hangfire storage** → **Neon Postgres** (with `btree_gist`)
- **Slot-holds** → **Upstash Redis** · **Images** → **Cloudflare R2** · **Email** → **Resend**
- **Payments** → **Paystack** (South Africa, ZAR; live-capable, demoed in test mode) · **Heartbeat** → **GitHub Actions** → `/health`
- **Secrets** → Render env vars (API) + Pages env vars (BFF); `dotnet user-secrets` locally

### Order
1. **Pin the API URL** — the Paystack webhook endpoint depends on it.
2. **Neon** — connection string, `CREATE EXTENSION btree_gist`, initial migration including the exclusion constraint (raw SQL).
3. **Paystack** — account (individual/Starter, South Africa), test keys (`sk_test_`/`pk_test_`); register the **single webhook URL** (`/api/webhooks/paystack`) in the dashboard (signed with the secret key). Live activation (ID + bank letter) only when going live.
4. **Upstash + R2** — create the Redis db and R2 bucket; **set R2 bucket CORS to the Pages origin**; capture credentials.
5. **API → Render** — Dockerfile (.NET 10), env vars (Neon conn in Npgsql key-value form, Paystack keys + webhook secret, Upstash, R2, Resend, JWT key, ZAR config), **forwarded-headers first**, **CORS for the Pages origin in all environments**, migrate-on-startup, secured `/hangfire`.
6. **Frontend → Cloudflare Pages** — `adapter-cloudflare`; Pages env (API base URL, BFF cookie-signing secret).
7. **Heartbeat** — GitHub Actions cron → `/health` every ~10–12 min (keeps Render warm, Neon unsuspended, Hangfire firing, demo instant).
8. **Register/verify the webhook** — set the Paystack dashboard webhook URL to the deployed `/api/webhooks/paystack`; verify with a test event.
9. **Seed demo** — tutors, availability, completed bookings + reviews, a pending request, pre-set test payout recipients, admin persona.

Both Render and Pages auto-deploy on push to `main`.

### Gotchas
**Carried over:** forwarded-headers first (HTTPS scheme + real client IP, .NET 10 `KnownIPNetworks`); CORS in all environments (P1's bug); Npgsql key-value connection string; Dockerfile for .NET 10 with workstation GC and `ASPNETCORE_URLS` → `$PORT`; migrate-on-startup; Neon autosuspend handled by the heartbeat; non-fatal demo seeder.

**New to P3:** the Paystack webhook secret (HMAC-SHA512 over the raw body); `btree_gist` before the exclusion constraint; R2 bucket CORS for direct uploads; BFF env on Pages (API URL + cookie secret); **Hangfire-in-process reprise** (the escrow-release jobs are correctness-critical — a cold instance that misses a release window leaves a delivered lesson unpaid); ZAR minor-unit (cents) amounts end-to-end.

**Honest divergence:** P1/P2 persisted Data Protection keys to Neon because they encrypted stored secrets. **P3 stores no per-user secret needing Data Protection** (Paystack holds the payout details; magic-link tokens are hashed; the BFF session is encrypted on the Pages side), so the persisted-key-ring gotcha likely doesn't bite — flagged rather than cargo-culted; add it only if a Data Protection use creeps in.

---

## 11. README & portfolio framing

A product page with technical depth below the fold; the hero leads with the proof point — a working marketplace that takes a payment, splits it, and pays a provider out.

**Structure:** title + pitch + badges · **hero (three doors + GIF)** — book & pay as a customer / run a provider dashboard / operate the platform as admin · what it does (+ three example flows) · screenshots (search, availability calendar, booking-and-pay, provider earnings, admin metrics/fee config) · how it works (the escrow money-flow diagram from §5.2 + the reserve→pay→commit diagram + stack table) · tech stack · **notable engineering decisions** · scope (in/out, honest) · run it locally (Paystack test-mode setup) · project structure (eight domains) · about/author · license.

**Notable decisions section** (what a reviewer reads for): the exclusion-constraint double-booking guarantee · the **escrow money-state-machine held in our own domain** (collect → hold → release, because the rail has no auth-hold) · the **customer-membership-via-subaccount-split** (the genuinely hard combination) · the **chargeback-liability reckoning** · magic-link + the BFF that sidesteps cross-site cookies · the honest tool accounting (Redis one job, four it doesn't; R2 clean) · the **Stripe→Paystack pivot** (why SA can't onboard Stripe, and why domain-owned escrow is the stronger answer).

**Demo script / seed spec (doubles as the GIF and seed data):**
- **Door 1 — Customer:** browse tutors → open a tutor → availability calendar → pick a slot → pay with a Paystack test card → **Confirmed** (escrow held) → subscribe to a membership → book a second lesson **redeeming a credit** → cancel a booking, watch the refund.
- **Door 2 — Provider:** a seeded tutor's dashboard → earnings → availability editor → **a pending request to approve** → mark a delivered lesson complete (**watch the escrow release / Transfer, earnings tick up**) → the Pro-tier commission subscription.
- **Door 3 — Admin:** marketplace metrics (GMV, fee revenue) → moderation → fee/tier config → a surfaced dispute.

**The GIF** is the money story in one loop: browse → pick slot → pay (test card) → **Confirmed** (held) → provider marks delivered → **Released** (Transfer) → earnings increment.

**Seed:** tutors (Maths, guitar, Angular mentoring) with ZAR pricing, availability rules, pre-set test payout recipients, a couple of completed bookings with reviews, one active membership with credits, one pending request, an admin persona.

**"What this proves":**
- **Marketplace escrow on Paystack** (collect → hold → Transfer on delivery, split, payouts) → *"I'll build the marketplace that takes payment, holds it, and pays your sellers out on delivery."* (headline)
- **Two subscription surfaces** (customer membership via subaccount split + provider commission tiers) → *"recurring billing layered on a marketplace — the hard combination."*
- **Exclusion-constraint booking** → *"two customers will never get the same slot — guaranteed by the database, not hoped for in code."*
- **Escrow lifecycle + chargeback liability** → *"I handle the money lifecycle and who's liable, not just the happy-path charge."*
- **Three-actor domain + role-based authz** → *"I model two-sided marketplaces correctly."*
- **Magic-link + BFF** → *"passwordless, secure sessions without cross-site-cookie fragility."*
- **Honest tool selection** → *"I reach for the right tool — and I know when not to."*
- **Zero-cost across six services, deployed** → *"end-to-end, on a budget, actually shipped."*

---

## 12. Tech stack summary

**Frontend:** SvelteKit (+ a thin BFF via `adapter-cloudflare` Pages Functions). **Backend:** ASP.NET Core (.NET 10), EF Core, Minimal APIs, **Hangfire in-process**. **Database:** Neon Postgres (+ `btree_gist` for the exclusion constraint, + `Hangfire.PostgreSql`). **Auth:** ASP.NET Core Identity (passwordless magic link) + JWT, held in a same-origin BFF session. **Payments:** **Paystack** (South Africa, ZAR) via a hand-rolled typed `PaystackClient` — collect-to-platform + **escrow held in our own ledger** + **Transfer on delivery**, plus two subscription surfaces (provider commission tier via Paystack Plans; customer membership via subaccount split); one HMAC-SHA512 webhook; live-capable, demoed in test mode. **Coordination:** Upstash Redis (the slot-hold). **Object storage:** Cloudflare R2 (images, presigned direct upload). **Email:** Resend. **Hosting:** Cloudflare Pages (frontend + BFF) · Render free web service (API + Hangfire). **Ops:** GitHub Actions heartbeat.

**Deliberate contrasts with P1/P2:** **Hangfire is back** (P1 had none — here escrow-release timing makes it correctness-critical); **no multi-tenant isolation** (role-based ownership in a single shared marketplace, the opposite of P1's tenant walls); a **public anonymous read surface** (neither P1 nor P2 had one); and a **third distinct auth model** (passwordless + BFF). Each contrast signals a tool chosen for the problem, not by habit.
