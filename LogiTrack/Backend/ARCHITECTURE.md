# LogiTrack API Architecture

## Architecture

- ASP.NET Core Web API controllers use EF Core and SQLite for persistence. ASP.NET Core Identity manages users and roles; JWT bearer tokens authenticate API requests.
- The separate Blazor WebAssembly client supports registration, sign-in, an authenticated inventory catalog, a persistent cart, demo checkout, and user-scoped order history. The access token stays in memory.
- Each authenticated user has a database-backed cart. Checkout validates and decrements inventory in a transaction, then records order-item snapshots, delivery details, and a processing status. Cancellation is limited to the owning user, restores inventory transactionally, and retains the order as cancelled.
- Demo checkout does not collect card details or contact a payment provider; the confirmation checkbox only simulates a successful payment.
- Inventory and order reads use short-lived in-memory caching. The main API workflows are illustrated in [test.http](./test.http).

## Key decisions

- Target .NET 10 with ASP.NET Core and EF Core 10.0.16 packages. Database changes are versioned as EF Core migrations; the latest order-checkout migration was tested against an isolated SQLite database with no pending model changes. Deployments must use a patched .NET 10 runtime and apply pending migrations.
- Require confirmed email for login; send confirmation and password-reset instructions through configured SMTP. Apply account lockout and per-IP auth throttling.
- Access tokens expire after 15 minutes. Secrets such as the JWT signing key and SMTP credentials should come from environment configuration or a secret provider.
- The cache and rate limiter are process-local. A multi-instance deployment needs shared caching and gateway or distributed rate limiting. Refresh tokens and individual token revocation are not implemented; signing-key rotation invalidates all access tokens.

## Submission checklist

- [x] Persistent state implementation verified.
- [x] Full workflow tested with an isolated SQLite database and local TLS SMTP sink: email confirmation, password reset, login, rate limiting, protected API access, cache invalidation, cart persistence across restart, checkout, stock decrement, and order snapshots.
- [x] Runtime migration smoke-tested: existing migrations applied to isolated SQLite, protected route and CORS behavior checked, and checkout verified with stock decrement and order snapshot.
- [x] Frontend smoke-tested against an isolated API: sign-in redirected to inventory, products loaded, and sign-out/protected-route redirection worked.
- [x] Code optimized using Copilot recommendations.
- [x] Redundant or unnecessary logic removed.
