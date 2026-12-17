# Booking System

A booking application with an ASP.NET Core Web API, PostgreSQL database, and a Vue 3 + TypeScript frontend.

## Requirements

- .NET 8 SDK
- PostgreSQL
- Node.js and npm compatible with the Vite version in `frontend/package.json`

## Local setup

### 1. Configure PostgreSQL

Create a PostgreSQL database and set the API connection string. The repository's development settings use a local `booking_db` database; override them with an environment variable when needed:

```sh
ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=booking_db;Username=postgres;Password=your-password"
```

Apply the checked-in EF Core migrations from the repository root:

```sh
dotnet tool install --global dotnet-ef # only if dotnet-ef is not already installed
dotnet ef database update
```

### 2. Run the API

In a terminal at the repository root:

```sh
dotnet restore
dotnet run --launch-profile http
```

The API listens at `http://localhost:5099`; Swagger is available at `http://localhost:5099/swagger`. The API reads database settings from `ConnectionStrings:DefaultConnection`. For deployments, also provide a secure `Jwt:Key` through configuration rather than using the development value in `appsettings.json`.

### 3. Run the frontend

In a second terminal:

```sh
cd frontend
npm ci
npm run dev
```

Open the local URL printed by Vite. Its `/api` proxy targets `http://localhost:5099` by default. To use another local API origin, copy `frontend/.env.example` to `frontend/.env.local` and set `VITE_API_PROXY_TARGET`.

For a frontend hosted separately from the API, set `VITE_API_BASE_URL` to the API base URL including `/api`, and configure the API to allow the frontend origin.

## Frontend workflows

- **Guests:** browse properties, submit booking requests, and view or cancel their own bookings.
- **Property owners:** manage properties and guest booking requests after an administrator confirms the owner account.
- **Administrators:** approve properties, manage cities, review all bookings, moderate reviews, and look up accounts by user ID to confirm owners or delete accounts.

The current API does not expose a user directory or search endpoint, so account administration requires a known user ID. The frontend uses existing API routes and does not change API behavior.

## Authentication

The API returns access and refresh tokens in its JSON responses. The frontend stores the active session in tab-scoped `sessionStorage` (not cookies or `localStorage`), sends the access token using the `Authorization: Bearer` header, and sends the refresh token in the JSON body to `/api/auth/refresh`.

## Build checks

From the repository root:

```sh
dotnet build
cd frontend
npm run build
```
