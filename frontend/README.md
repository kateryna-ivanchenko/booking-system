# Staykind frontend

Vue 3 + TypeScript frontend for the existing ASP.NET Core booking API. API endpoints and payloads are unchanged.

For repository prerequisites, database setup, API startup, supported roles, and build checks, see the [project README](../README.md).

## Run locally

1. Start the API and its configured database from the repository root:

   ```sh
   dotnet run --launch-profile http
   ```

   The existing HTTP launch profile listens on `http://localhost:5099`.

2. In another terminal, install frontend dependencies and start Vite:

   ```sh
   cd frontend
   npm install
   npm run dev
   ```

   Open the local URL printed by Vite. Its `/api` proxy forwards requests to `http://localhost:5099`, so local development does not require an API CORS change.

If the API uses a different local address, set `VITE_API_PROXY_TARGET` in `frontend/.env.local`, for example `VITE_API_PROXY_TARGET=http://localhost:5200`. `frontend/.env.example` lists the available settings.

## API configuration

The client uses `/api` by default. When deploying the frontend separately, set `VITE_API_BASE_URL` to the API's full base path, such as `https://api.example.com/api`. The API must allow the deployed frontend origin if the browser connects cross-origin. The Vite proxy is for local development only.

The frontend uses existing endpoints for city/property/review reads, account registration and login, authenticated bookings, owner property/booking management, and the admin dashboard. Admin users can approve properties, manage cities and bookings, moderate reviews, and look up accounts by user ID to confirm owners or delete accounts. The API does not provide a user directory or search endpoint. Owner listings and booking responses remain unavailable until the API's owner-confirmation requirement is met.

## Authentication

The existing API returns access and refresh tokens in its JSON login/refresh responses. The frontend keeps the current session in tab-scoped `sessionStorage` (not cookies or `localStorage`), sends the access token in the `Authorization: Bearer` header, and sends the refresh token in the JSON body of `/api/auth/refresh`. Session data is removed on sign-out or when the browser tab is closed. This matches the API's current token contract; it does not change the API to issue HttpOnly cookies.

## Checks

```sh
npm run build
```
