# LogiTrack

LogiTrack is an inventory and order-management demo built with ASP.NET Core and Blazor WebAssembly. It provides authenticated inventory management and a complete cart-to-order flow, with simulated checkout rather than real payment processing.

## Project highlights

- **Authentication and account security:** email confirmation, resend-confirmation and password-reset flows, JWT authentication, account lockout, and authentication rate limiting.
- **Inventory management:** browse inventory and add, edit, or remove products while signed in.
- **Persistent, user-specific carts:** cart contents are stored in PostgreSQL and remain available between sessions.
- **Reliable checkout:** stock is validated and decremented transactionally; orders retain item snapshots. Cancelling an order restores its stock transactionally.
- **Order history:** users can view and cancel their own orders.
- **Data protection:** API routes require authentication where appropriate, and user order data is scoped to its owner.
- **Performance and deployment:** short-lived inventory/order caching, versioned EF Core migrations, a containerized API, a database-backed health endpoint, and GitHub Actions builds.
- **Demo payment only:** checkout simulates payment; it does not collect card details or call a payment provider.

## Technology

- .NET 10, ASP.NET Core Web API, Entity Framework Core, Neon PostgreSQL (Npgsql), and ASP.NET Core Identity
- JWT bearer authentication
- Blazor WebAssembly frontend
- SMTP email delivery (configured for Resend in the Render Blueprint)
- Render deployment configuration, Neon PostgreSQL, and GitHub Actions CI

## Repository layout

```text
LogiTrack/Backend/        ASP.NET Core API, EF Core models, migrations, and API test requests
LogiTrack.Web/            Blazor WebAssembly frontend
.github/workflows/ci.yml  Build and deployment workflow
render.yaml               Render service definitions and runtime configuration
```

## Run locally

### Requirements

- .NET 10 SDK
- SMTP credentials if you want to test registration confirmation or password-reset email

### Configure the API

The API uses Neon PostgreSQL. Set `DATABASE_URL` to Neon’s pooled connection URL for runtime and `DATABASE_URL_UNPOOLED` to its direct URL for EF Core migrations. The API loads these variables from the repository-root `.env.local`/`.env` file or the process environment; keep the file out of source control.

The API also requires a JWT signing key of at least 32 bytes. Store it in .NET User Secrets rather than source control:

```powershell
dotnet user-secrets set "Jwt:Key" "<random-secret-at-least-32-bytes>" --project LogiTrack/Backend/LogiTrack.csproj
```

For email workflows, configure `Smtp:Host`, `Smtp:Port`, `Smtp:UserName`, `Smtp:Password`, and `Smtp:FromEmail` in User Secrets. Use your Resend SMTP API key as the SMTP password and a verified sender address. Never commit secrets.

Apply the database migrations (uses `DATABASE_URL_UNPOOLED`):

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef database update --project LogiTrack/Backend/LogiTrack.csproj
```

### Start the API and frontend

From the repository root, run each command in its own terminal:

```powershell
dotnet run --project LogiTrack/Backend/LogiTrack.csproj
```

```powershell
dotnet run --project LogiTrack.Web/LogiTrack.Web.csproj --launch-profile https
```

The API launch profile listens at `https://localhost:5001` and `http://localhost:5000`. The frontend runs at `https://localhost:7139`; its local API URL and the API's CORS allowlist are configured for these development addresses.

## API overview

| Area | Routes |
| --- | --- |
| Authentication | `POST /api/auth/register`, `/login`, `/resend-confirmation`, `/forgot-password`, `/reset-password`; `GET /api/auth/confirm-email` |
| Inventory | `GET` and `POST /api/inventory`; `PUT` and `DELETE /api/inventory/{id}` |
| Cart | `GET /api/cart`; `POST /api/cart/items`; `DELETE /api/cart/items/{inventoryItemId}` |
| Orders | `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders`, `POST /api/orders/{id}/cancel`, `DELETE /api/orders/{id}` |

Most inventory, cart, and order routes require a bearer access token. See [`LogiTrack/Backend/test.http`](LogiTrack/Backend/test.http) for example requests.

## Deployment

The repository-root [`render.yaml`](render.yaml) defines the API and frontend services. The API uses Neon PostgreSQL and does not require a Render persistent disk. Set `DATABASE_URL` and `DATABASE_URL_UNPOOLED` on the Render API service from Neon; the container applies pending migrations before starting the API. The Blueprint generates the JWT signing key; provide the SMTP password when setting up the Blueprint.

GitHub Actions builds both projects for pull requests and pushes to `main`. After a successful build on `main`, it triggers the API's Render deploy hook. Add the API hook URL in GitHub repository **Settings > Secrets and variables > Actions** as `RENDER_DEPLOY_HOOK_URL`. The frontend deploys through Render's **After CI Checks Pass** auto-deploy setting. See [`LogiTrack/Backend/ARCHITECTURE.md`](LogiTrack/Backend/ARCHITECTURE.md) for additional deployment notes.
