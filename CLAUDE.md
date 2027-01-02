# Project rules

Sports club management system for Ain Misr Academy. Two developers, Sara and Marwan, each work with Claude in separate sessions. Sessions do not share memory, so anything both need must be in this repo or in ClickUp.

Read `docs/client-requirements.md` before working on a feature. Section 13 has the client's decisions, section 14 what is still open.

## Stack
- ASP.NET Core with Blazor (C# for backend and frontend), on .NET 11 (STS, supported until 14 November 2028)
- Microsoft SQL Server (2025 container locally and in CI) with EF Core migrations
- xUnit for tests

Agree any stack change with both developers first. Package versions live in `Directory.Packages.props`.

## Structure
- `src/SportsClub.Web`: Blazor pages and components
- `src/SportsClub.Application`: use cases and permission checks
- `src/SportsClub.Domain`: entities and business rules, no database or web code
- `src/SportsClub.Infrastructure`: EF Core, file storage, exports
- `tests/SportsClub.UnitTests`: rules and project dependency checks
- `tests/SportsClub.IntegrationTests`: the running application on a real SQL Server

Inside each project, group code by module (Players, Programs, Payments, Payroll) so new modules can be added without changing existing ones. Shared building blocks are in `Common` folders.

### CQRS
Details and examples are in `README.md`, "Add a module". `ConventionTests` enforces the placement rules.
- Pages send commands and queries with `ISender`. All handlers return `Result` or `Result<T>`.
- Commands, their validators and handlers live in Application and use persistence interfaces plus `IUnitOfWork`. Application does not reference EF Core.
- Query records live in Application; their handlers live in Infrastructure as `AsNoTracking` projections.
- Checks that apply to every request (permissions, branches, audit) are pipeline behaviors.
- Each request runs in a new DI scope. Circuit services such as `AuthenticationStateProvider` are not visible in handlers; `Sender` copies the signed-in user into the scope, and handlers use `ICurrentUser`.
- No MediatR or FluentValidation: the dispatcher and validator interface are our own.

### Sign-in and permissions
- ASP.NET Core Identity, cookie sign-in. Identity types stay in Infrastructure; Application sees `ICurrentUser`, `IUserAccounts` and `ISignInService`.
- Every command and query declares `[RequiresPermission(...)]`, `[AnySignedInUser]` or `[AnonymousRequest]`. An undeclared request is denied.
- A new module adds its permissions in `Application/Common/Security` (`Permissions`, and role defaults in `Roles`). Details are in `README.md`, "Who may run it".
- Pages need sign-in by default. Never log user names, passwords or other personal data.

## Commands
Setup, run and test instructions are in `README.md`. Before pushing: `dotnet format`, `dotnet build`, `dotnet test`. Warnings are errors.

## Workflow
1. One ClickUp task per branch and per Claude session. Before starting, set the task to "In progress" in ClickUp and check nobody else has it.
2. Start from the latest `main`. Branch name: task ID plus short name, for example `SC-09-players`.
3. Commit messages start with the task ID: `SC-09 Add player search`.
4. Open a pull request into `main`; either developer may merge it without waiting for the other's review. Do not push directly to `main`.
5. A task is done when every "Done when" point in ClickUp is met and tests pass.
6. Database migrations: only one open branch at a time may add a migration. Tell the other developer first.
7. Tasks in ClickUp list 4 need client approval and price before any code is written.

ClickUp allows about 100 connector calls a day on the current plan. Change task status by hand, and avoid reading the whole board.

## Business rules that must not be broken
- **Branches:** every operational record belongs to a branch. Always filter by the user's branches on the server. Only the general manager sees all.
- **Permissions:** check on the server for every action. Hiding a button is not enough.
- **Settings, not constants:** any rule with a specific number (fees, limits, percentages, days) is an admin-editable setting. Never hardcode it. Store the value used on each record.
- **Money:** use `decimal` with explicit precision, never `double` or `float`. Currency is EGP.
- **Arabic text:** stored as Unicode (`nvarchar`). Never map a string to `varchar`.
- **Payments:** paid in full, no partial payment. Never edit or delete a payment; record a correction.
- **Closed payroll months never change.**
- **Audit log:** record user, time, branch, old value and new value for every financial operation and every add, edit and delete.
- **Deleting** a player or employee keeps their financial and attendance history.

## Interface
- Arabic, right to left. Code, comments and commit messages in English.
- Must work on computer, tablet and phone.
- Dates and times shown in Cairo time; stored in UTC.

## Privacy
The system holds children's health details, national IDs and ID card images.
- Never commit client files, payroll photos, real names, national IDs, phone numbers or database dumps. Use made-up data in tests and examples.
- Never commit passwords, connection strings or keys. Use user secrets locally and environment variables on the server.
- Do not write personal data to application logs.
