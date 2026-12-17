# LogiTrack API Architecture

## Architecture

- ASP.NET Core Web API controllers use EF Core and Neon PostgreSQL via Npgsql for persistence. ASP.NET Core Identity manages users and roles; JWT bearer tokens authenticate API requests.
- The separate Blazor WebAssembly client supports registration, email confirmation, sign-in, an authenticated inventory catalog, a persistent cart, demo checkout, and user-scoped order history. The access token stays in memory.
- Each authenticated user has a database-backed cart. Checkout validates and decrements inventory in a transaction, then records order-item snapshots, delivery details, and a processing status. Cancellation is limited to the owning user, restores inventory transactionally, and retains the order as cancelled.
- Demo checkout does not collect card details or contact a payment provider; the confirmation checkbox only simulates a successful payment.
- Inventory and order reads use short-lived in-memory caching. The main API workflows are illustrated in [test.http](./test.http).

## Key decisions

- Target .NET 10 with ASP.NET Core and EF Core 10.0.16 packages. Database changes are versioned as EF Core migrations. Runtime uses Neon’s pooled `DATABASE_URL`; migration commands use the direct `DATABASE_URL_UNPOOLED`. Deployments must use a patched .NET 10 runtime and apply pending migrations.
- Require confirmed email for login; send confirmation and password-reset instructions through the Resend HTTPS API. Apply account lockout and per-IP auth throttling.
- Configure `Auth:PublicWebBaseUrl` as the frontend’s public HTTPS origin in production; local development defaults to `https://localhost:7139`.
- Persist ASP.NET Core Data Protection keys in Neon through EF Core so email confirmation and password-reset tokens remain valid across Render restarts and deploys. The deployment migration creates the key table; previously issued links created before this change may need to be resent.
- Access tokens expire after 15 minutes. Secrets such as the JWT signing key and Resend API key should come from environment configuration or a secret provider.
- The cache and rate limiter are process-local. A multi-instance deployment needs shared caching and gateway or distributed rate limiting. Refresh tokens and individual token revocation are not implemented; signing-key rotation invalidates all access tokens.

## Render deployment

- Create the services from the repository-root `render.yaml`. The API uses Neon PostgreSQL without a Render persistent disk. Its container applies EF Core migrations before starting the API; the static frontend uses Render's static-site service.
- Set `DATABASE_URL` and `DATABASE_URL_UNPOOLED` on the Render API service using Neon’s pooled and direct connection URLs, respectively. The Blueprint also sets `ASPNETCORE_ENVIRONMENT`, the JWT issuer/audience, public URLs, CORS origin, and Resend sender address. Render generates `Jwt__Key`; provide `Resend__ApiKey` when prompted during initial Blueprint setup. Keep secrets out of source control.
- The Blueprint uses `logitrack-api.onrender.com` and `logitrack-web.onrender.com` as its service URLs. If you change either service name or add a custom domain, update the API/web URLs, CORS origin, and frontend API URL build substitution together.
- GitHub Actions builds both projects on pushes to `main` and pull requests, then triggers the API deploy hook after successful builds on `main`. In GitHub repository **Settings > Secrets and variables > Actions**, add `RENDER_DEPLOY_HOOK_URL` using the API service's hook URL from **Settings > Deploy Hook**. The frontend deploys through Render's `checksPass` auto-deploy; the API's automatic deploy is off to avoid duplicate API deployments.

## Submission checklist

- [x] Neon PostgreSQL migration applied; API startup seeded the Manager role and the database-backed `/healthz` endpoint returned HTTP 200.
- [x] Before switching email delivery to Resend's HTTPS API, the full workflow was tested with an isolated SQLite database and local TLS SMTP sink. Re-run these workflows against Neon and Resend before production.
- [x] Runtime migration smoke-tested against Neon PostgreSQL; full checkout and authentication workflows should be re-verified against the new provider before production use.
- [x] Frontend smoke-tested against an isolated API: sign-in redirected to inventory, products loaded, and sign-out/protected-route redirection worked.
- [x] Code optimized using Copilot recommendations.
- [x] Redundant or unnecessary logic removed.
