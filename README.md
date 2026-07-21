# Service Marketplace

A two-sided service marketplace MVP (tutoring vertical) with Stripe Connect split payments, concurrency-safe booking, and a three-actor model. Portfolio project — work in progress.

**Stack:** SvelteKit · ASP.NET Core (.NET 10) · Neon Postgres · Stripe Connect · Upstash Redis · Cloudflare R2 · Resend.

## Status

Work in progress — architecture and data model are designed and documented; implementation is underway.

📐 **[Read the full design document →](docs/design.md)**

## Why this project

A two-sided marketplace forces the problems that CRUD apps never do: split payments to third-party sellers, double-booking under concurrency, and three actors with genuinely different permissions. This repo works through those explicitly.

## Design highlights

- **Stripe Connect** — split payments with platform fee, seller onboarding, and payout handling
- **Concurrency-safe booking** — no double-bookings under simultaneous requests
- **Three-actor model** — buyer, seller, and platform admin with distinct capability sets
