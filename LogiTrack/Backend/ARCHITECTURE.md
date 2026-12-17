# LogiTrack API Architecture

## Architecture

- ASP.NET Core Web API controllers use EF Core and SQLite for persistence. ASP.NET Core Identity manages users and roles; JWT bearer tokens authenticate API requests.
- The separate Blazor WebAssembly client supports registration, email confirmation, sign-in, an authenticated inventory catalog, a persistent cart, demo checkout, and user-scoped order history. The access token stays in memory.
- Each authenticated user has a database-backed cart. Checkout validates and decrements inventory in a transaction, then records order-item snapshots, delivery details, and a processing status. Cancellation is limited to the owning user, restores inventory transactionally, and retains the order as cancelled.
- Demo checkout does not collect card details or contact a payment provider; the confirmation checkbox only simulates a successful payment.
- Inventory and order reads use short-lived in-memory caching. The main API workflows are illustrated in [test.http](./test.http).

## Key decisions

- Target .NET 10 with ASP.NET Core and EF Core 10.0.16 packages. Database changes are versioned as EF Core migrations; the latest order-checkout migration was tested against an isolated SQLite database with no pending model changes. Deployments must use a patched .NET 10 runtime and apply pending migrations.
- Require confirmed email for login; send confirmation and password-reset instructions through configured SMTP. Apply account lockout and per-IP auth throttling.
- Configure `Auth:PublicWebBaseUrl` as the frontend’s public HTTPS origin in production; local development defaults to `https://localhost:7139`.
- Access tokens expire after 15 minutes. Secrets such as the JWT signing key and SMTP credentials should come from environment configuration or a secret provider.
- The cache and rate limiter are process-local. A multi-instance deployment needs shared caching and gateway or distributed rate limiting. Refresh tokens and individual token revocation are not implemented; signing-key rotation invalidates all access tokens.

## Render deployment

- Create the services from the repository-root `render.yaml`. The API uses a persistent disk for SQLite and applies EF Core migrations from a bundle before starting. Persistent disks require a paid Render web-service plan; the static frontend can use the free static-site plan.
- The Blueprint sets the API runtime variables, including `LOGITRACK_CONNECTION_STRING`, `ASPNETCORE_ENVIRONMENT`, the JWT issuer/audience, public URLs, CORS origin, and Resend SMTP host/user/sender. Render generates `Jwt__Key`; provide the Resend API key as `Smtp__Password` when prompted during initial Blueprint setup. Keep both secrets out of source control.
- The Blueprint uses `logitrack-api.onrender.com` and `logitrack-web.onrender.com` as its service URLs. If you change either service name or add a custom domain, update the API/web URLs, CORS origin, and frontend API URL build substitution together.
- GitHub Actions builds both projects on pushes to `main` and pull requests, then triggers the API deploy hook after successful builds on `main`. In GitHub repository **Settings > Secrets and variables > Actions**, add `RENDER_DEPLOY_HOOK_URL` using the API service's hook URL from **Settings > Deploy Hook**. The frontend deploys through Render's `checksPass` auto-deploy; the API's automatic deploy is off to avoid duplicate API deployments.

## Submission checklist

- [x] Persistent state implementation verified.
- [x] Full workflow tested with an isolated SQLite database and local TLS SMTP sink: email confirmation, password reset, login, rate limiting, protected API access, cache invalidation, cart persistence across restart, checkout, stock decrement, and order snapshots.
- [x] Runtime migration smoke-tested: existing migrations applied to isolated SQLite, protected route and CORS behavior checked, and checkout verified with stock decrement and order snapshot.
- [x] Frontend smoke-tested against an isolated API: sign-in redirected to inventory, products loaded, and sign-out/protected-route redirection worked.
- [x] Code optimized using Copilot recommendations.
- [x] Redundant or unnecessary logic removed.
