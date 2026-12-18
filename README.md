# RequestHub

Enterprise service request and workflow management system. Employees raise service
requests, which are routed, approved and tracked. Built to practise a full .NET stack.

## Tech stack
- ASP.NET Core Web API on .NET 10
- Entity Framework Core 10 with SQL Server
- xUnit for unit tests
- Planned: JWT authentication (in progress), Angular front end

## Architecture
- **Domain:** entities and enums. No framework dependencies.
- **Application:** DTOs and interfaces. References Domain only.
- **Infrastructure:** AppDbContext, EF configuration, migrations, services. References Application and Domain.
- **Api:** controllers, middleware, filters, Program.cs (composition root).

## Running locally
Prerequisites: .NET 10 SDK, SQL Server on localhost.

1. Check the connection string in `src/RequestHub.Api/appsettings.Development.json`.
2. Set the seed admin password (stored in user secrets, not in the repo):
   `dotnet user-secrets set "AdminSeed:Password" "your-own-password"` (run inside `src/RequestHub.Api`)
3. Create the database: `dotnet ef database update --project src/RequestHub.Infrastructure --startup-project src/RequestHub.Api`
4. Start the API: `dotnet run --project src/RequestHub.Api`
5. Open Swagger in the browser (URL is shown in the console).

## Running tests
`dotnet test`

## API responses
Every response uses the same envelope: `success`, `statusCode`, `message`, `data`.
The HTTP status code is always the real status.

## Features so far
- Login with lockout: 5 failed attempts lock the account for 15 minutes (see `docs/use-cases.md`)
- Categories API
- Unit tests for the lockout rules

## Documentation
- [Use cases](docs/use-cases.md)
