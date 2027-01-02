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
You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and Docker Desktop, or your own SQL Server 2022 or later. The container image is built for x64 processors.

1. Copy `.env.example` to `.env` and set a strong password (the rules are in the file). Git ignores `.env`.
2. Start the database:
   ```bash
   docker compose up -d
   ```
3. Save the connection string outside the repository, with the same password:
   ```bash
   dotnet user-secrets set "ConnectionStrings:Database" "Server=localhost,1433;Database=sportsclub;User ID=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True" --project src/SportsClub.Web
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

`TrustServerCertificate=True` accepts the container's self-signed certificate. Use it only on your own computer.

### SQL Server editions
The container runs the Developer edition, which is licensed for **development and testing only**. Production needs SQL Server Express (free, with size and resource limits) or a paid edition.

## Run the tests
The integration tests create their own temporary database and delete it afterwards. Tell them which server to use with the `SPORTSCLUB_TEST_DB` environment variable:

- PowerShell: `$env:SPORTSCLUB_TEST_DB = "Server=localhost,1433;User ID=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True"`
- Bash: `export SPORTSCLUB_TEST_DB="Server=localhost,1433;User ID=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True"`

```bash
dotnet test
```

Before pushing, run `dotnet format`. CI rejects unformatted code.

## Add a module
Create a folder with the module's name in each project that needs it, for example `Players`. Handlers, validators and database configuration classes (`IEntityTypeConfiguration`) are found automatically, so nothing needs registering for them. Persistence interfaces are the exception: register each implementation in `AddInfrastructure`.

### Commands and queries
Pages never call the database. They send a command (changes data) or a query (reads data) with `ISender`, and get back a `Result` or `Result<T>`.

| What | Where |
|---|---|
| Command, its validator and handler | `SportsClub.Application` |
| Persistence interfaces used by command handlers | `SportsClub.Application`, implemented in `SportsClub.Infrastructure` |
| Query and the record it returns | `SportsClub.Application` |
| Query handler: an `AsNoTracking` projection | `SportsClub.Infrastructure` |

The names below are examples only.

A command, in Application:

```csharp
public sealed record AddPlayer(string Name) : ICommand<int>;

public sealed class AddPlayerValidator : IValidator<AddPlayer>
{
    public IEnumerable<string> Validate(AddPlayer command)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
        {
            yield return "اسم اللاعب مطلوب.";
        }
    }
}

public sealed class AddPlayerHandler(IPlayerRepository players, IUnitOfWork unitOfWork)
    : ICommandHandler<AddPlayer, int>
{
    public async Task<Result<int>> Handle(AddPlayer command, CancellationToken cancellationToken)
    {
        var player = new Player(command.Name);
        players.Add(player);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return player.Id;
    }
}
```

A query, with its record in Application and its handler in Infrastructure:

```csharp
public sealed record GetPlayers : IQuery<PlayerRow[]>;

public sealed record PlayerRow(int Id, string Name);
```

```csharp
internal sealed class GetPlayersHandler(AppDbContext db) : IQueryHandler<GetPlayers, PlayerRow[]>
{
    public async Task<Result<PlayerRow[]>> Handle(GetPlayers query, CancellationToken cancellationToken) =>
        await db.Set<Player>()
            .AsNoTracking()
            .Select(player => new PlayerRow(player.Id, player.Name))
            .ToArrayAsync(cancellationToken);
}
```

`Result<T>` converts from a value or an `Error` automatically, but C# does not do that when `T` is an interface. There, write `Result<IReadOnlyList<PlayerRow>>.Success(rows)` instead.

In a page: `var result = await Sender.Send(new AddPlayer(name));`, then check `result.IsSuccess` and show `result.Error.Message` if it failed.

### Pipeline behaviors
Every request passes through logging, then validation, then its handler. Logging records the request name, duration, outcome and error code, never the contents. Add permission, branch and audit steps as `IPipelineBehavior<,>` classes, registered in `AddApplication` in the order they must run.

### Each request has its own scope
`ISender` handles every request in a new DI scope, so each one gets its own short-lived `DbContext`. Because of this, **services that belong to the Blazor circuit, such as `AuthenticationStateProvider`, are not visible in handlers or behaviors**. The login task must pass the current user into that new scope explicitly, in `Sender`. Until then no handler knows who the user is.

### Database conventions
- **Text is Unicode.** Arabic must be stored in `nvarchar` columns. That is EF Core's default for `string`, so never map one to `varchar` or call `IsUnicode(false)`. In hand-written SQL, prefix text literals with `N`.
- **Money is `decimal` with explicit precision**, for example `builder.Property(payment => payment.Amount).HasPrecision(18, 2)`.

### Migrations
If the module adds or changes tables, add a migration:

```bash
dotnet ef migrations add NAME -p src/SportsClub.Infrastructure -s src/SportsClub.Web -o Persistence/Migrations
```
