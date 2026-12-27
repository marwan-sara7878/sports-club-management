# Sports Club Management System

Internal system for Ain Misr Academy (أكاديمية عين مصر), used by club staff and managers. Players and parents do not log in.

- **Tasks:** ClickUp, folder "Sports Club Management System"
- **Client requirements and decisions:** [docs/client-requirements.md](docs/client-requirements.md)
- **Project rules for developers and Claude:** [CLAUDE.md](CLAUDE.md)

## Stages
1. Foundation and master data
2. Finance and collection
3. Operations, payroll and launch
4. Extra scope, built only after the client approves it and its price

## Run it locally
You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker Desktop, or your own PostgreSQL.

1. Copy `.env.example` to `.env` and set a password. Git ignores `.env`.
2. Start the database:
   ```bash
   docker compose up -d
   ```
3. Save the connection string outside the repository, with the same password:
   ```bash
   dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Database=sportsclub;Username=sportsclub;Password=YOUR_PASSWORD" --project src/SportsClub.Web
   ```
4. Install the database tool and create the tables. Run the second command again whenever you pull a new migration:
   ```bash
   dotnet tool restore
   ```
   ```bash
   dotnet ef database update -p src/SportsClub.Infrastructure -s src/SportsClub.Web
   ```
5. Start the application, then open http://localhost:5267:
   ```bash
   dotnet run --project src/SportsClub.Web
   ```

`/health` shows `Healthy` when the application can reach the database.

## Run the tests
The integration tests create their own temporary database and delete it afterwards. Tell them which server to use with the `SPORTSCLUB_TEST_DB` environment variable:

- PowerShell: `$env:SPORTSCLUB_TEST_DB = "Host=localhost;Username=sportsclub;Password=YOUR_PASSWORD"`
- Bash: `export SPORTSCLUB_TEST_DB="Host=localhost;Username=sportsclub;Password=YOUR_PASSWORD"`

```bash
dotnet test
```

Before pushing, run `dotnet format`. CI rejects unformatted code.

## Add a module
Create a folder with the module's name in each project that needs it, for example `Players`. Database configuration classes (`IEntityTypeConfiguration`) in `SportsClub.Infrastructure` are found automatically. Then add a migration:

```bash
dotnet ef migrations add NAME -p src/SportsClub.Infrastructure -s src/SportsClub.Web -o Persistence/Migrations
```
