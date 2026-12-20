# Smart Local Service Provider Recommendation and Matching Platform

Role-based local services platform with a .NET backend and a React frontend.

## Solution layout

- `backend/` — ASP.NET Core Web API using Clean Architecture
- `frontend/` — React + TypeScript client

## Prerequisites

- .NET 10 SDK
- Node.js 20+
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)

## Run the backend

```powershell
cd backend
dotnet run --project SmartService.API --launch-profile http
```

The API starts at `http://localhost:5150`. On first run it applies Code First migrations and seeds demo users.

## Run the frontend

```powershell
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`.

## Demo accounts

All demo accounts use the password `P@55word12345`.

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
