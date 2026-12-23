# Money Management Lab

A hands-on lab for **Stripe Issuing** and **Money Management (Treasury)** in a Stripe sandbox, built while following the *Stripe Learning Club – Money Management, Week 3* workshop.

- **Backend:** .NET 10 Web API · Clean Architecture · SQL Server (EF Core)
- **Frontend:** Angular 22 (standalone components, signals)
- **Stripe:** called with plain `HttpClient`, so every header and form field you'd send with `curl` is visible in the code

> Everything here runs against a Stripe **sandbox** with **test keys**. No real money moves.

---

## Progress

| Part | Step | Status |
|---|---|---|
| 0 · Setup | Sandbox, restricted key, Stripe CLI, v1/v2 calls | ✅ |
| A · Issuing | Activate Issuing in the sandbox | ✅ (Dashboard) |
| | **Fund the Issuing balance with a test top-up** | ✅ app built |
| | Create a cardholder | ⏳ |
| | Create a virtual card | ⏳ |
| | Spending controls | ⏳ |
| | Simulate an authorization | ⏳ |
| | Approve or decline it in real time (`issuing_authorization.request`) | ⏳ |
| | Capture and confirm `issuing_transaction.created` | ⏳ |
| B · Money Management | Financial accounts, addresses, outbound payments | ⏳ |
| C · Webhooks | Snapshot vs. thin events, signature verification | ⏳ |

---

## What the app does (so far)

**Fund the Issuing balance.** Issuing cards spend from a separate **Issuing balance**, not from your payments balance. A new account starts at $0, so card authorizations fail with `insufficient_funds` until you top it up.

The page lets you:

- see the current Issuing balance (`GET /v1/balance` → `issuing.available`)
- add test funds (`POST /v1/topups` with `destination_balance=issuing`)
- see every top-up saved in SQL Server, and **Sync** a pending one with Stripe
- see which **restricted key permissions** the page needs, and which ones Stripe says are missing, with a direct link to fix them

---

## Architecture

```
Angular (localhost:4200)
   │  /api/*  (dev proxy)
   ▼
StripeLab.Api ─────────────► controllers, error → ProblemDetails
   │
StripeLab.Application ─────► use cases (IssuingTopUpService), validation, ports (interfaces)
   │
StripeLab.Domain ──────────► entities and rules (IssuingTopUp, TopUpStatus)
   ▲
StripeLab.Infrastructure ──► EF Core + SQL Server, Stripe HTTP gateway  ──►  api.stripe.com
```

Dependencies point **inwards**. The Application layer only knows the `IStripeIssuingGateway` interface, so you could swap the raw-HTTP gateway for the Stripe.net SDK by changing Infrastructure only.

```
money-management-lab/
├── backend/
│   ├── StripeLab.slnx
│   └── src/
│       ├── StripeLab.Domain/          Issuing/IssuingTopUp.cs
│       ├── StripeLab.Application/     Issuing/TopUps/IssuingTopUpService.cs
│       ├── StripeLab.Infrastructure/  Stripe/StripeIssuingGateway.cs, Persistence/
│       └── StripeLab.Api/             Controllers/IssuingController.cs
├── frontend/
│   └── src/app/
│       ├── features/issuing/top-up-page/   the page
│       └── shared/key-permissions/         reusable permissions card
└── week-03-workshop-checklist.docx         workshop checklist
```

---

## Run it locally

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/)
- SQL Server on `localhost` with Windows auth. LocalDB or Express works too; just change the connection string.
- A Stripe **sandbox** with Issuing activated. Legacy test mode doesn't support the v2 APIs.

### 1. Create a restricted key

In the Dashboard go to **Developers → API keys → Create restricted key**. For the current page it needs:

| Permission | Access | Used for |
|---|---|---|
| Balance | Read | showing the Issuing balance |
| Top-ups | Write | creating a top-up and syncing its status |

The app's **Restricted key permissions** card tells you if anything is missing.

### 2. Add your key

```powershell
cd backend/src/StripeLab.Api
copy appsettings.Development.example.json appsettings.Development.json
```

Then put your `rk_test_...` key in `Stripe:SecretKey`. `appsettings.Development.json` is git-ignored, so the key never gets committed.

If SQL Server isn't on `localhost`, change `ConnectionStrings:Default` in `appsettings.json`.

### 3. Start the backend

```powershell
cd backend
dotnet run --project src/StripeLab.Api
```

It runs on **http://localhost:5000**. In Development it creates and migrates the `StripeLab` database automatically.

### 4. Start the frontend

```powershell
cd frontend
npm install
npm start
```

Open **http://localhost:4200**.

---

## API

| Method | Path | What it does on Stripe |
|---|---|---|
| `GET`  | `/api/issuing/balance` | `GET /v1/balance` → returns `issuing.available` |
| `GET`  | `/api/issuing/topups` | database only, newest first |
| `POST` | `/api/issuing/topups` | `POST /v1/topups` with `destination_balance=issuing` |
| `POST` | `/api/issuing/topups/{id}/refresh` | `GET /v1/topups/{id}` → updates the saved status |

Create body (amount in **cents**, so `100000` = $1,000.00):

```json
{ "amount": 100000, "currency": "usd", "description": "Week 3 Issuing test top-up" }
```

Errors come back as [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457). Stripe errors keep Stripe's own message, and permission errors add `missingPermissions` and `permissionsEditUrl`.

---

## Things worth noticing in the code

- **Amounts are integers in cents.** `long`, never `decimal`, which matches how Stripe stores money.
- **Idempotency.** The frontend generates one `Idempotency-Key` per submit, and the backend forwards it to Stripe and stores it with a unique index. A double click or a retry never funds the balance twice.
- **API version pinning.** Every request sends `Stripe-Version` (set in `appsettings.json`), so a change on Stripe's side can't silently change response shapes.
- **Restricted keys.** The key only gets the permissions each step needs, which is least privilege from day one.

---

## Troubleshooting

| You see | Why | Fix |
|---|---|---|
| `Permission denied ... Enabling Balance Read ('balance_read')` | The restricted key lacks a permission | Click **Edit key permissions** in the app and enable it |
| `Your account is not set up to use Issuing` | Issuing isn't activated in this sandbox | Dashboard → Issuing → Get started |
| UI stuck on **Loading…** while debugging in Visual Studio | The debugger breaks on `StripeApiException` before the global handler returns the response | Press **Continue (F5)**, or untick *Break when this exception type is user-unhandled* |
| `Cannot reach the backend` | The API isn't running on :5000 | Start the backend first |
| SQL connection error on startup | No SQL Server on `localhost` | Change `ConnectionStrings:Default` |

---

## Add a database migration

```powershell
cd backend
dotnet ef migrations add <Name> -p src/StripeLab.Infrastructure -s src/StripeLab.Api -o Persistence/Migrations
```
