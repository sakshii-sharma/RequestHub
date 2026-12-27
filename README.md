# RequestHub

Enterprise service request and workflow management system. Employees raise service
requests, which are routed, approved and tracked. Built to practise a full .NET stack.

## Tech stack

- ASP.NET Core Web API on .NET 10
- Entity Framework Core 10 with SQL Server
- JWT bearer authentication with refresh tokens, role-based authorization
- xUnit for unit tests
- Planned: Angular front end

## Architecture

- **Domain:** entities and enums. No framework dependencies.
- **Application:** DTOs and interfaces. References Domain only.
- **Infrastructure:** AppDbContext, EF configuration, migrations, services. References Application and Domain.
- **Api:** controllers, middleware, filters, Program.cs (composition root).

## Running locally

Prerequisites: .NET 10 SDK, SQL Server on localhost.

1. Check the connection string in `src/RequestHub.Api/appsettings.Development.json`.
2. Set the secrets (stored in user secrets, never in the repo). Run these inside `src/RequestHub.Api`:
   - `dotnet user-secrets set "AdminSeed:Password" "your-own-password"`
   - `dotnet user-secrets set "Jwt:SecretKey" "a-random-string-of-at-least-32-characters"`
3. Create the database: `dotnet ef database update --project src/RequestHub.Infrastructure --startup-project src/RequestHub.Api`
4. Start the API with the https profile: `dotnet run --project src/RequestHub.Api --launch-profile https`
   (or choose the **https** profile in Visual Studio).
5. Open Swagger at the https address shown in the console, for example `https://localhost:7279/swagger`.

Use the https address. The http address redirects to https, and the browser blocks that
cross-origin redirect from Swagger.

## Trying the authentication

1. In Swagger, call `POST /api/auth/login` with the admin email and the password from step 2.
2. Copy the `accessToken` from the response.
3. Click **Authorize**, paste the token (without the word `Bearer`) and confirm.
4. Call `GET /api/auth/me`. With a valid token it returns your claims; without one it returns 401.
5. When the access token expires, call `POST /api/auth/refresh` with the `refreshToken` to get a new pair.
6. Call `POST /api/auth/logout` with the `refreshToken` to end the session.

## Authentication and authorization

- Login with email and password. Passwords are stored as BCrypt hashes.
- **Lockout:** 5 failed attempts lock the account for 15 minutes.
- **Access token:** JWT signed with HS256, valid for 15 minutes, carries user id, email and role.
  The signing key comes from configuration (user secrets locally), not from source control.
- **Refresh token:** random value, valid for 7 days, stored only as a SHA-256 hash.
  Each refresh rotates the token. Presenting an already rotated token revokes all of the user's active refresh tokens.
- **Roles:** reading categories needs a logged-in user; creating, updating and deleting needs the Admin role.
- Authentication and authorization failures return 401 or 403 in the standard response envelope.

## Running tests

`dotnet test`

## API responses

Every response uses the same envelope: `success`, `statusCode`, `message`, `data`.
The HTTP status code is always the real status.

## Features so far

- Login with lockout, JWT access tokens, refresh token rotation and logout (see `docs/use-cases.md`)
- Role-based access on the Categories API
- Unit tests for lockout, token creation, refresh and logout

## Planned

- Input validation on request models
- Angular front end

## Documentation

- [Use cases](docs/use-cases.md)
