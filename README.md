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

## Configure email

Email is off by default. The API sends mail over SMTP with MailKit and is set up for Gmail (`smtp.gmail.com`, port `587`). Use a Gmail account with 2-Step Verification and an app password, and store the credentials as environment variables:

```powershell
[Environment]::SetEnvironmentVariable('Smtp__Username', 'your-project@gmail.com', 'User')
[Environment]::SetEnvironmentVariable('Smtp__Enabled', 'true', 'User')
$secret = Read-Host 'Gmail app password' -AsSecureString; [Environment]::SetEnvironmentVariable('Smtp__Password', ([System.Net.NetworkCredential]::new('', $secret).Password -replace '\s', ''), 'User')
```

Open a new terminal afterwards so it picks up the variables.

Emails are queued in the database and sent in the background. They cover password resets, new job offers, booking confirmations, cancellations, missed starts, completion, payment, unmatched requests, and the customer's start code. Addresses on `company.com` and `example.com` are skipped, so the demo accounts never receive mail. Change this in `Email:BlockedDomains`, or limit delivery to specific addresses with `Email:AllowedRecipients`.

## Run the backend

```powershell
cd backend
dotnet run --project SmartService.API --launch-profile http
```

The API starts at `http://localhost:5150`. On first run it applies Code First migrations and seeds the roles and the service catalogue. Demo users and a verified demo provider profile are seeded only in the Development environment.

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

The seeded provider profile is `CoolAir Services`. New provider accounts complete a profile, upload identity proof, select catalogue services at published prices, accept the rate card, and submit it for admin verification.

## Bookings, start codes, and payment

After a provider accepts a request, the customer sees a 4-digit start code from 15 minutes before the slot until 30 minutes after the slot ends. The provider enters that code to start the job. If the job is still not started when that window closes, the booking is cancelled and the request expires.

When the provider marks a job completed, payment stays unpaid until the provider records that the customer paid offline. A customer cannot send a new request while a completed job is unpaid. An admin can mark an unpaid job paid from **Unpaid jobs** if the provider does not record it. Admins can also browse and filter all accounts and activity from **Customers**, **Requests** and **Bookings**.

After a job is completed and paid, the customer can rate it once from **My bookings** with 1 to 5 stars and an optional comment. The provider's average rating is updated from those stars and is used when later requests are matched. Comments are stored with the rating and are not used in matching.

## Tests

```powershell
cd backend
dotnet test
```
