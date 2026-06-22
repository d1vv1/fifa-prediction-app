# FIFA World Cup 2026 — Office Prediction App

An internal web application for employees to predict FIFA World Cup match outcomes and tournament categories, earning points for correct predictions.

## Tech Stack

- **Frontend**: React 19 (Vite), Tailwind CSS 4
- **Backend**: ASP.NET Core (.NET 10), Entity Framework Core 10
- **Database**: SQL Server 2022 (Docker for dev, Azure SQL for prod)
- **Auth**: Microsoft Entra ID (Azure AD) — with dev bypass mode

## Quick Start

### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22+](https://nodejs.org/)
- A free API key from [football-data.org](https://www.football-data.org/client/register)

### 1. Start SQL Server

```bash
docker compose up -d
```

### 2. Configure Backend

Copy the example settings and add your football-data.org API key:

```bash
cd backend/FIFA.Api
# Edit appsettings.Development.json and set:
# - "FootballData:ApiKey" to your free API key
# - "AdminSettings:SeedAdminEmails" to your work email
```

### 3. Run Database Migrations

```bash
cd backend/FIFA.Api
dotnet ef database update
```

### 4. Start Backend

```bash
cd backend/FIFA.Api
dotnet run
```

The API will be available at `http://localhost:5001`.

### 5. Start Frontend

```bash
cd frontend
npm install
npm run dev
```

The app will be available at `http://localhost:5173`.

### 6. Login (Dev Mode)

In development mode, simply enter your work email on the login page. No password required.

## Switching to Azure AD (Production)

When you have Azure AD app registrations ready:

1. **Backend**: In `appsettings.json`, set `"AuthMode": "AzureAd"` and fill in the `AzureAd` section
2. **Frontend**: In `.env.production`, set `VITE_AUTH_MODE=azure` and fill in the Azure client/tenant IDs
3. No code changes needed — the auth system is dual-mode by design

## Project Structure

```
FIFA/
├── docker-compose.yml          # SQL Server for local dev
├── backend/
│   ├── FIFA.Api/               # ASP.NET Core Web API
│   │   ├── Controllers/        # API endpoints
│   │   ├── Models/             # EF Core entities
│   │   ├── DTOs/               # Data transfer objects
│   │   ├── Services/           # Business logic
│   │   ├── BackgroundJobs/     # Match sync service
│   │   ├── Data/               # DbContext + migrations
│   │   └── Program.cs          # App configuration
│   └── FIFA.sln
└── frontend/
    ├── src/
    │   ├── auth/               # Dual-mode auth (dev + Azure AD)
    │   ├── components/         # Reusable UI components
    │   ├── pages/              # Route pages
    │   └── services/           # API client
    └── vite.config.js
```
