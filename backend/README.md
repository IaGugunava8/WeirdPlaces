# Weird Places — Backend

ASP.NET Core (.NET 10) modular monolith over SQL Server.

```
backend/
├── WeirdPlaces.slnx
├── Directory.Build.props        # net10.0, nullable, implicit usings for every project
├── Directory.Packages.props     # all NuGet versions in one place
└── src/
    ├── WeirdPlaces.Api/         # host: wires up modules, OpenAPI, CORS, health
    ├── WeirdPlaces.Migrator/    # applies /database SQL scripts (DbUp)
    ├── WeirdPlaces.SharedKernel/# IModule, paging, media URLs, DbContext registration
    └── Modules/
        ├── WeirdPlaces.Modules.Identity/     # users, sign-in (JWT), roles
        ├── WeirdPlaces.Modules.Geo/          # cities, neighborhoods
        ├── WeirdPlaces.Modules.Places/       # places, taxonomy, map, Surprise Me
        ├── WeirdPlaces.Modules.Collections/  # curated collections
        └── WeirdPlaces.Modules.Itineraries/  # day-by-day routes
```

## Module rules

- Each module is one project that owns one SQL schema and one `DbContext`.
- Everything in a module is `internal` except its `*Module` class and its `Contracts` namespace.
  Other modules can only use those, and the compiler enforces it.
- Modules depend downstream only: Collections and Itineraries → Places → Geo; Identity
  depends on nothing.
- Cross-module data goes through contracts (`ICityDirectory`, `IPlaceCatalog`, `IUserDirectory`),
  not through joins between DbContexts.

## Schema ownership

The SQL scripts in [`/database`](../database) are the source of truth. `WeirdPlaces.Migrator`
applies them with DbUp, and EF Core is used **only for data access, not for migrations**.

This is deliberate. The schema relies on things EF migrations handle badly or not at all with
one DbContext per module: foreign keys across modules, filtered unique indexes, a spatial index,
and the composite city/neighborhood key. Hand-written SQL keeps those exact. When you change
the schema, add a new numbered script (`schema/002_….sql`) and update the matching entity
configuration.

## Getting started

1. Install the .NET 10 SDK:

   ```bash
   sudo apt install dotnet-sdk-10.0
   ```

2. Start SQL Server (from the repo root). This needs Docker access (`sudo usermod -aG docker $USER`,
   then log out and back in):

   ```bash
   cp .env.example .env    # set MSSQL_SA_PASSWORD
   docker compose up -d
   ```

3. Store the connection string. It is kept in user secrets, never in appsettings:

   ```bash
   cd backend/src/WeirdPlaces.Api
   dotnet user-secrets set "ConnectionStrings:WeirdPlaces" "Server=localhost,1433;Database=WeirdPlaces;User Id=sa;Password=<your password>;TrustServerCertificate=True"
   ```

   Sign-in needs a token signing key, and the admin account comes from configuration
   (self-registration only ever creates regular users):

   ```bash
   dotnet user-secrets set "Auth:SigningKey" "$(openssl rand -base64 48)"
   dotnet user-secrets set "Admin:Email" "admin@example.com"
   dotnet user-secrets set "Admin:Password" "<at least 8 characters>"
   ```

   Without a signing key, Development uses a random one (everyone is signed out on restart);
   other environments refuse to start. `ADMIN_ACC_PASSWORD` is accepted in place of
   `Admin:Password`. On startup the API creates that account, or promotes and re-passwords it.

4. Create the database and apply the scripts:

   ```bash
   dotnet run --project backend/src/WeirdPlaces.Migrator
   ```

5. Run the API. Swagger UI is at http://localhost:5080/swagger:

   ```bash
   dotnet run --project backend/src/WeirdPlaces.Api
   ```

## Endpoints

| Method | Route | What |
|---|---|---|
| GET | `/api/cities` | Live cities |
| GET | `/api/cities/{city}` | City with map center, zoom, neighborhoods |
| GET | `/api/taxonomy` | Category tree, moods, tags |
| GET | `/api/cities/{city}/places` | Paged list. `?category=&mood=&neighborhood=&tag=&minWeirdness=&maxWeirdness=&page=&pageSize=` |
| GET | `/api/cities/{city}/places/map` | GeoJSON for MapLibre. Same filters plus `?bbox=minLng,minLat,maxLng,maxLat` |
| GET | `/api/cities/{city}/places/surprise` | One random place. Same filters plus `?exclude=id1,id2` |
| GET | `/api/cities/{city}/places/{slug}` | Full place detail |
| GET | `/api/cities/{city}/collections` | Editorial collections (featured first) |
| GET | `/api/collections/{slug}` | Collection with its places |
| GET | `/api/cities/{city}/itineraries` | Editorial itineraries |
| GET | `/api/cities/{city}/itineraries/{slug}` | Itinerary grouped by day |
| POST | `/api/auth/register` | `{email, password, displayName}` → `{token, expiresAt, user}`. Creates a `User` |
| POST | `/api/auth/login` | `{email, password}` → `{token, expiresAt, user}`; 401 if wrong |
| GET | `/api/auth/me` | The signed-in user (`Authorization: Bearer <token>`) |
| POST | `/api/cities/{city}/places` | **Admin only.** Add a place, published or as a draft (`publish`) |
| GET | `/health` | Health check |

Filter slugs that don't exist match nothing instead of being ignored. A category slug also
matches its subcategories (`eat-drink` includes `cafe`, `bar`…). With `mood`, places where that
mood is strongest come first.

## Auth

- Tokens are HS256 JWTs (7 days by default, `Auth:TokenLifetimeHours`) with `sub`, `email`,
  `name` and `role` claims. Passwords are hashed with ASP.NET Core's `PasswordHasher` (PBKDF2).
- Roles are `User` and `Admin`, stored in `identity.Users.Role` (3 = Admin; anything else acts as
  `User`). Every authenticated request re-reads the user, so deactivating or demoting someone
  takes effect immediately, not when their token expires.
- Other modules authorize with `AuthPolicies.Admin` and `ClaimsPrincipal.GetUserId()` from
  SharedKernel; they never reference the Identity module.
- `/auth/register` and `/auth/login` allow 10 requests a minute per IP, then answer 429.
- Validation errors are `ValidationProblem`s keyed by the request's field names, which the
  frontend shows next to each input.

## Not built yet

- Translations: the `*Translations` tables exist, but the API only returns English (no `?lang=`).
- Editing or deleting places, photo uploads, password reset, user collections, community submissions.
- Serving photos: `Media:BaseUrl` is only a prefix placed in front of storage keys.
- Tests.
