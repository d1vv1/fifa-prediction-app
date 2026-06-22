# Project Handover Guide: FIFA World Cup 2026 Office Prediction App

This document serves as a complete technical guide for taking over the development, testing, and administration of the **FIFA World Cup 2026 Office Prediction Web Application**. It outlines the current state of the application, architecture details, instructions to run/test the code, and a clear roadmap of next steps.

---

## 📋 Executive Summary & Current Status

The application is an internal engagement platform designed for employees to predict match outcomes and overall tournament categories, earning points for correct guesses.
* **Backend:** ASP.NET Core (C#) Web API targetting .NET 10.
* **Frontend:** React (Vite) SPA utilizing Tailwind CSS v4.
* **Database:** Microsoft SQL Server 2022.
* **Authentication:** Dual-Auth support (Microsoft Entra ID / local developer mock bypass).
* **Current Status:** 
  * Backend API is fully functional, complete with EF Core models, background syncing, API controllers, and rate-limiting throttling.
  * Database schema is migrated and successfully seeded with participating teams, prediction categories, and fixtures from the football API.
  * Frontend SPA pages, layouts, navigation, and API service clients are built and styled with a premium indigo-dark glassmorphic UI.
  * Node.js is required on the local machine to compile and run the frontend development server.

---

## 🛠️ Complete Setup & Run Instructions

To run the application locally, follow these sequential steps.

### Step 1: Start the Database (Docker SQL Server)
The database runs inside a local Docker container for seamless cross-platform setup.
1. Make sure **Docker** is installed and running on your system.
2. In the root directory of the project, run:
   ```bash
   docker-compose up -d
   ```
3. This launches a SQL Server 2022 instance on port `1433` with the default password `FifaWC2026!Strong`.

### Step 2: Set up and Run the Backend API
1. Navigate to the backend project:
   ```bash
   cd backend/FIFA.Api
   ```
2. Verify migrations are applied to SQL Server:
   ```bash
   dotnet ef database update
   ```
3. Run the backend Web API server:
   ```bash
   dotnet run --urls "http://localhost:5001"
   ```
4. The backend runs on `http://localhost:5001`. On startup, it will run the background worker to seed the database categories, synchronize teams, and fetch match fixtures.

### Step 3: Set up and Run the React Frontend
1. Ensure **Node.js** is installed on your local machine.
2. Navigate to the frontend directory:
   ```bash
   cd frontend
   ```
3. Install dependencies:
   ```bash
   npm install
   ```
4. Start the Vite development server:
   ```bash
   npm run dev
   ```
5. Open [http://localhost:5173](http://localhost:5173) in your browser.

---

## 🔐 API Token & Throttling Details

To protect sensitive keys, all personal API tokens have been removed from the codebase.
To set up active synchronizations with the external API:
1. Register for a free account at [football-data.org](https://www.football-data.org/).
2. You will receive a personal API token via email.
3. Open `backend/FIFA.Api/appsettings.Development.json` in the backend.
4. Replace the `"YOUR_API_KEY"` placeholder with your new token:
   ```json
   "FootballData": {
     "ApiKey": "YOUR_API_KEY",
     "BaseUrl": "https://api.football-data.org/v4"
   }
   ```

### ⚡ Automatic Throttling Architecture
The free tier of `football-data.org` has a rate limit of **10 requests per minute**. To protect the API key from getting blacklisted, a custom throttling manager has been built:
* **Preventative Throttling:** Reads the `X-Requests-Available-Minute` and `X-RequestCounter-Reset` response headers. When requests remaining reach zero, it locks outgoing API calls in the memory cache and uses `Task.Delay` to pause calls or returns cached data until the limit resets.
* **Reactive Throttling:** Detects `429 Too Many Requests` responses, parses the `Retry-After` header, and locks request queues until the cooldown finishes.
* **Caching:** Controller-level output caching ensures the database and external API are only queried for new votes or when cache windows expire.

---

## 🌳 Repository Handover & GitHub Pushing

We have initialized a Git repository, configured it with a standard `.gitignore` (ignoring compiled binaries, `node_modules`, and docker volume files), and committed all source files.

To push the code to your manager's or team's GitHub repository:
1. Create a new repository on [GitHub](https://github.com/).
2. In your terminal in the workspace root, run the following commands to link the repository and push the code:
   ```bash
   # Add the remote repository URL
   git remote add origin <GITHUB_REPOSITORY_URL>
   
   # Push the codebase to the main branch
   git push -u origin main
   ```
3. Share the repository link with the manager.

---

## 🎯 Next Steps & Road Map

The next tasks to oversee the completion of the project include:
1. **Frontend Local Run:** Launch the React app locally using Node.js to verify the dev email login bypass.
2. **End-to-End Prediction Verification:**
   * Login as a developer (`your.email@company.com`).
   * Navigate to matches and submit mock predictions.
   * Use the **Admin panel** on the Profile page to trigger a manual sync or simulate scoring, ensuring points are tallied on the Leaderboard.
3. **Microsoft Entra ID Configuration:**
   * Register the frontend app and backend API in the Azure Portal (App Registrations).
   * Update Client IDs, Tenant IDs, and scopes in `backend/FIFA.Api/appsettings.json` and `frontend/src/auth/authConfig.js`.
   * Set `AuthMode` to `"AzureAd"` in configuration to enable secure authentication in staging/production.
