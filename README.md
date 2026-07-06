# IcmTest

### Running the application

The runnable project is `IcmTest.Host` (`src/IcmTest.Host/IcmTest.Host.csproj`). On startup it automatically applies pending SQLite migrations, so no manual migration step is required. If `ASPNETCORE_ENVIRONMENT` is not set, it defaults to `Production` (Swagger disabled, real blockcypher.com rate limits); set it to `Development` for Swagger UI and the relaxed rate limits from `appsettings.Development.json`.

#### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Docker Engine or Docker Desktop, only if you want to run the app in a container.

#### Run on Linux

```bash
git clone <repo-url>
cd IcmTest

dotnet restore IcmTest.slnx
dotnet build IcmTest.slnx -c Release
```

> `dotnet restore`/`dotnet build` against the `.slnx` file requires .NET SDK 9.0.100 or later. With an older SDK, run the same commands against `src/IcmTest.Host/IcmTest.Host.csproj` instead.

Run the API:

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/IcmTest.Host/IcmTest.Host.csproj --urls "http://localhost:5195"
```

- Swagger UI: http://localhost:5195/swagger
- Health check: http://localhost:5195/health

> HTTPS via `dotnet dev-certs` needs an OS-specific trust step that Linux doesn't support out of the box, so the commands above use HTTP only.

#### Run with Docker

A `Dockerfile` is provided at `src/IcmTest.Host/Dockerfile`. Build it from the **repository root** so it can access the whole solution:

```bash
docker build -f src/IcmTest.Host/Dockerfile -t icmtest-host .
```

Run the container:

```bash
docker run --rm -p 8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Development \
  -e ASPNETCORE_HTTP_PORTS=8080 \
  --name icmtest-host \
  icmtest-host
```

- Swagger UI: http://localhost:8080/swagger
- Health check: http://localhost:8080/health

### Used approaches and technologies:

- Repository pattern is used implicitly via EF Core utilities. No separate interface/class.
- CQRS pattern used via MediatR package.

### Known issues and limitations:

- SQLite database is not suitable for production loads (yet holds all tests and parallel queries).
- It is uncommon to have importing and querying data in the same application. Better to split them and use API gateway.
- Healthcheck only check importing process, since it's most fragile one.
- In development environment (via appsettings.Development.json) requests rate limit are higher than real one. Keep in mind that hour limit can be reached quickly.
- Integration tests are ommited, since most of functionality is covered by unit tests with mocking and stubbing.
- An API token for blockcypher.com can be specified in settings file. But it's not used in code, since rate limits are the same.
- Real blockypher limits may be different, or whole Cloudfare may block IP address for a long time for its own reasons.
- Migration project can be a separate executable which runs on deployment stage, not within main executable.
- Basic CORS policy applied, but not authorization/authentication, since it's not required by sample project.