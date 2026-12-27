# Smart Local Service Provider Recommendation and Matching Platform

Role-based local services platform with a .NET backend and a React frontend.

## Solution layout

- `backend/` — ASP.NET Core Web API using Clean Architecture
- `frontend/` — React + TypeScript client

## Prerequisites

- .NET 10 SDK
- Node.js 20+
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)

## Configure the JWT signing key

The signing key is not stored in the repository. Set it as an environment variable (at least 32 bytes); the API refuses to start without it.

```powershell
$bytes = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Environment]::SetEnvironmentVariable('Jwt__SigningKey', [Convert]::ToBase64String($bytes), 'User')
```

Open a new terminal afterwards so it picks up the variable.

## Run the backend

```powershell
cd backend
dotnet run --project SmartService.API --launch-profile http
```

The API starts at `http://localhost:5150`. On first run it applies Code First migrations and seeds the roles. Demo users are seeded only in the Development environment.

## Run the frontend

```powershell
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`.

## Demo accounts

These accounts exist only when the API runs in the Development environment. All of them use the password `P@55word12345`.

| Role | Email |
| --- | --- |
| Admin | `admin@company.com` |
| Provider | `provider@company.com` |
| Customer | `customer@company.com` |

## Tests

```powershell
cd backend
dotnet test
```
