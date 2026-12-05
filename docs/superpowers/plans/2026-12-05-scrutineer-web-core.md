# Scrutineer Web App Core Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A signed-in owner can add a car from the track-car template, log uses and odometer readings, see the "before next use" checklist, tick items, change how long items last, and correct their history, all on server-rendered pages backed by SQL Server (Azure SQL in production, LocalDB locally).

**Architecture:** One ASP.NET Core project, `Scrutineer.Web` (.NET 10, Blazor static SSR, ASP.NET Identity, EF Core with SQL Server), on top of the existing `Scrutineer.Domain`. Each use case is a single-public-method handler class (`Execute`) that takes the signed-in user's id, loads only that user's data, calls the domain, and saves. Razor pages are thin: they bind a form, call one handler, and show its result. Wear and status are calculated on every request; nothing derived is stored.

**Tech Stack:** .NET 10 SDK, Blazor Web App template (`--auth Individual --interactivity None`), EF Core 10 + SQL Server provider, Bootstrap 5 (the copy the template ships), NUnit 4, EF Core SQLite in-memory for tests, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`.

**Spec:** `docs/superpowers/specs/2026-11-30-track-car-maintenance-design.md`. This plan covers sections 5.1, 5.5, 5.6 and 6, and the parts of section 7 that don't need a deployed host. Task 1 revises two parts of the spec (same-day ordering in 5.2 and the harness item's kind in 5.6); the owner approves those changes before execution starts.

**Plan sequence:** 1) Domain (done). 2) This plan: the web app core, running locally. 3) Photos on log entries, email (confirmation and password reset), DVSA registration lookup, home-screen manifest and icons, hosting and CI.

**Out of scope here (plan 3):** photos, email sending and password reset, DVSA lookup, web manifest/icons, deploying to Azure (App Service and Azure SQL), CI. Editing a car's details after it's added and deleting a car are not in the spec's flows and are left out.

**Local database:** running the app locally uses SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, already installed on the owner's machine), so no password or user-secrets are needed for development. Implementers don't need a database at all: every automated test uses SQLite in memory, and migrations are generated without a database.

## Global Constraints

- Repo: `C:\Users\jboth\source\repos\terrorfalc\Scrutineer`. Projects added: `src/Scrutineer.Web`, `tests/Scrutineer.Web.Tests`, both in `Scrutineer.slnx`.
- Microsoft.* and EF Core packages on major version 10; `Microsoft.EntityFrameworkCore.SqlServer` 10.x. Every project: `net10.0`, `Nullable` enable, `TreatWarningsAsErrors` true.
- `Scrutineer.Domain` gains no package references. Only `Scrutineer.Web` references it.
- Static server rendering only: no `@rendermode`, no InteractiveServer or WebAssembly, no custom JavaScript in this plan. Choice buttons are radio inputs styled with Bootstrap's `btn-check`.
- Tests: NUnit 4 constraint model (`Assert.That`). Web tests use EF Core SQLite in memory (`DataSource=:memory:`, one open connection per test) and never need SQL Server or Docker.
- Ownership: every handler takes `string userId` and reaches data only through `CarRecord.OwnerId == userId`. Another user's car, item, use, reading or entry behaves exactly like a missing one: a query returns `null`, a command returns `CommandResult.NotFound()`, a page responds 404.
- "Today" always comes from `Clock.Today()` (Europe/London by default). Code never calls `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.UtcNow`; it uses `Clock`.
- Dates are `DateOnly`; record timestamps are `DateTime` in UTC (`RecordedAtUtc`); wear values are `decimal`; mileages are `int`.
- Handlers: one public method `Execute`, class named verb + noun, at most 3 constructor dependencies. A handler that needs a 4th is a defect to report, not to work around silently.
- Seeded use types: Track day = 1 (equivalent 1), Sprint = 2 (0.3), Hillclimb = 3 (0.3), Test day = 4 (1). Intensity multipliers: Light 0.5, Typical 1, Heavy 1.5. Due-soon window: 14 days.
- Owners' terms only: no page shows a factor, multiplier or formula. Wear is shown as outings or road miles left; the percentage used only on an item's detail page.
- No secrets in the repo: `appsettings.Development.json` carries the LocalDB connection string (no password); the production connection string comes from Azure App Service configuration, never from a committed file.
- Every relationship to `UseTypes` and to users, other than `Cars.OwnerId`, is `Restrict`/`NoAction`: SQL Server rejects a table reachable by two cascade paths.

## Review Focus

1. **Ticking an item the same evening as the track day.** Owners log at home after the event, so a "Checked, fine" or "Done" dated today, saved after the day's use was logged, must clear the item. Under the approved spec it stays Due, because a same-day use counts as after the entry. Task 1 changes the rule to "recording order breaks same-day ties", with tests in Task 1 (domain) and Task 9 (handler).
2. **Another user's ids in a URL or form field** (tick an item, edit a use, delete an entry or reading on someone else's car). The result is "not found" and nothing is written. Each handler task has a not-owned test; Task 12 checks a page returns 404.
3. **Odometer typos.** A reading lower than an earlier one, or a backdated reading higher than a later one, is rejected with a message naming the conflicting reading. Editing a reading is checked against its neighbours, not against itself. Tests in Tasks 6 and 11.
4. **The edit-item form with every field cleared, or with 0 or a negative typed in.** The owner gets field messages; nothing reaches the domain guards, which would throw and show the error page. Tests in Task 10.
5. **Logging just after midnight in summer time.** At 23:30 UTC on 1 June it is already 2 June in London, so "today" is 2 June, and a use dated 2 June is not "in the future". Test in Task 4.

---

### Task 1: Same-day ordering by recording order (domain), and spec revisions

**Why:** the spec counts a use on the same date as a log entry as after it. Owners log at home after the event, so a pad check ticked the same evening never clears, and the checklist keeps nagging. Recording order is the best evidence available: a use that was logged before the tick happened before it.

**Files:**
- Modify: `src/Scrutineer.Domain/Usage/Use.cs`, `src/Scrutineer.Domain/Items/LogEntry.cs`, `src/Scrutineer.Domain/Limits/WearLimitEvaluator.cs`, `src/Scrutineer.Domain/Limits/OutingsLimitEvaluator.cs`, `src/Scrutineer.Domain/Baselines/BaselineSelector.cs`
- Modify: `docs/superpowers/specs/2026-11-30-track-car-maintenance-design.md` (5.2 "Same-day ordering", the 5.6 table's harness row, and a line in section 9)
- Test: `tests/Scrutineer.Domain.Tests/Items/LogEntryTests.cs`, plus one test each in `Limits/OutingsLimitEvaluatorTests.cs`, `Limits/WearLimitEvaluatorTests.cs`, `Baselines/BaselineSelectorTests.cs`

**Interfaces:**
- Produces: `public sealed record Use(DateOnly Date, int UseTypeId, Intensity Intensity, long? Sequence = null);`
- Produces: `public sealed record LogEntry(DateOnly Date, LogOutcome Outcome, int? Odometer = null, long? Sequence = null)` with `public bool Precedes(Use use)`.
- `Sequence` is any number that increases with recording time (the web app passes `RecordedAtUtc.Ticks`). When either side's `Sequence` is null, the old rule applies: a same-day use counts after the entry. Every existing test keeps passing unchanged.

- [ ] **Step 1: Write the failing tests**

```csharp
public class LogEntryTests
{
    private static readonly LogEntry Entry = new(TestData.D(2027, 5, 10), LogOutcome.Checked, Sequence: 100);

    [TestCase(5, 9, 500L, false)]   // earlier date never counts, whatever the order
    [TestCase(5, 10, 50L, false)]   // same day, logged before the entry
    [TestCase(5, 10, 150L, true)]   // same day, logged after the entry
    [TestCase(5, 11, 50L, true)]    // later date always counts
    public void Precedes_uses_date_then_recording_order(int m, int d, long seq, bool expected)
        => Assert.That(Entry.Precedes(new Use(TestData.D(2027, m, d), UseTypeIds.TrackDay, Intensity.Typical, seq)), Is.EqualTo(expected));

    [Test]
    public void Precedes_same_day_use_when_order_is_unknown()
    {
        Assert.That(Entry.Precedes(new Use(TestData.D(2027, 5, 10), UseTypeIds.TrackDay, Intensity.Typical)), Is.True);
        Assert.That((Entry with { Sequence = null }).Precedes(new Use(TestData.D(2027, 5, 10), UseTypeIds.TrackDay, Intensity.Typical, 50)), Is.True);
    }
}
```

Also add:
- `OutingsLimitEvaluatorTests.Same_day_check_logged_after_the_outing_clears_it`: baseline `Checked` on 1 Apr with `Sequence: 2`, one use on 1 Apr with `Sequence: 1`, `OutingsLimit(1)`. Expect `Ok` and `OutingsLeft` 1.
- `WearLimitEvaluatorTests.Same_day_change_logged_after_the_outing_starts_fresh`: baseline `Done` on 1 Apr with `Sequence: 2`, one Typical track day on 1 Apr with `Sequence: 1`, life 3 track days. Expect `WearUsed` 0.
- `BaselineSelectorTests.Same_date_entries_pick_the_later_recorded`: two `Done` entries on the same date with `Sequence` 1 and 2, on a Service item. Expect the one with `Sequence` 2.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Domain.Tests`
Expected: build fails, because `Sequence` and `Precedes` are not defined.

- [ ] **Step 3: Implement**

Add the parameters above. `Precedes(use)` = `use.Date > Date || (use.Date == Date && (use.Sequence is null || Sequence is null || use.Sequence > Sequence))`. Replace `u.Date >= baseline.Date` in both evaluators with `baseline.Precedes(u)`. In `BaselineSelector`, order by `Date` descending, then by `Sequence ?? long.MinValue` descending.

- [ ] **Step 4: Revise the spec**

- In 5.2, replace the "Same-day ordering" paragraph with: "**Same-day ordering:** a use on the same date as a log entry counts as after the entry if it was recorded after it, and as before it if it was recorded before it. Owners log at home after the event, so a check ticked the same evening clears the item. When the order isn't known, the use counts as after (errs towards earlier maintenance). *(Revised 5 Dec 2026.)*"
- In the 5.6 table, change "Harness and seat check" to kind **Inspect and replace**, and add a note under the table: "Harness and seat check is Inspect and replace so that the per-outing *Checked* doesn't reset the harness age limit; only *Replaced* does."
- In section 9, add: "**Revised during web planning (5 Dec):** same-day ordering uses recording order; the harness item is Inspect and replace."

- [ ] **Step 5: Run to verify everything passes**

Run: `dotnet test tests/Scrutineer.Domain.Tests`
Expected: PASS (77 existing tests plus the 8 new cases).

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "Break same-day ties between uses and log entries by recording order"
```

---

### Task 2: Web project, Identity on SQL Server, and the web test project

**Files:**
- Create: `src/Scrutineer.Web/` (from `dotnet new blazor`), `tests/Scrutineer.Web.Tests/Scrutineer.Web.Tests.csproj`, `tests/Scrutineer.Web.Tests/Infrastructure/TestDatabase.cs`, `tests/Scrutineer.Web.Tests/Infrastructure/IdentitySetupTests.cs`
- Modify: `Scrutineer.slnx`
- Rename: the template's `Data/ApplicationDbContext.cs` becomes `Data/ScrutineerDbContext.cs`
- Delete: the template's SQLite migrations folder `Data/Migrations/`
- Create: `src/Scrutineer.Web/Features/Shared/RegistrationOptions.cs`

**Interfaces:**
- Produces: `public class ScrutineerDbContext(DbContextOptions<ScrutineerDbContext> options) : IdentityDbContext<ApplicationUser>(options)`
- Produces: `public sealed class RegistrationOptions { public const string Section = "Scrutineer:Registration"; public bool Open { get; set; } }`
- Produces (tests): `internal sealed class TestDatabase : IDisposable` with `ScrutineerDbContext NewContext()`, `const string UserA = "user-a"`, `const string UserB = "user-b"`. The constructor opens a SQLite `:memory:` connection, calls `EnsureCreated()`, and inserts the two `ApplicationUser` rows with those ids.

- [ ] **Step 1: Create the projects**

```bash
cd /c/Users/jboth/source/repos/terrorfalc/Scrutineer
dotnet new blazor -n Scrutineer.Web -o src/Scrutineer.Web -f net10.0 --auth Individual --interactivity None
dotnet new nunit -n Scrutineer.Web.Tests -o tests/Scrutineer.Web.Tests -f net10.0
dotnet sln Scrutineer.slnx add src/Scrutineer.Web tests/Scrutineer.Web.Tests
dotnet add src/Scrutineer.Web reference src/Scrutineer.Domain
dotnet add tests/Scrutineer.Web.Tests reference src/Scrutineer.Web
dotnet add src/Scrutineer.Web package Microsoft.EntityFrameworkCore.SqlServer
dotnet remove src/Scrutineer.Web package Microsoft.EntityFrameworkCore.Sqlite
dotnet add tests/Scrutineer.Web.Tests package Microsoft.EntityFrameworkCore.Sqlite
dotnet add tests/Scrutineer.Web.Tests package Microsoft.AspNetCore.Mvc.Testing
dotnet add tests/Scrutineer.Web.Tests package Microsoft.Extensions.TimeProvider.Testing
dotnet add tests/Scrutineer.Web.Tests package NUnit.Analyzers
```

Give the web test csproj the same properties and `<Using Include="NUnit.Framework" />` as `tests/Scrutineer.Domain.Tests`, and match the domain test project's NUnit package versions. Add `Nullable`, `TreatWarningsAsErrors` and `ImplicitUsings` to the web csproj if the template leaves any out. Delete the template's sample pages `Counter.razor`, `Weather.razor` and `Auth.razor` and their nav links, and any `Data/app.db` SQLite file. Replace the body of `Components/Pages/Error.razor` with a plain-language message ("Something went wrong. Please try again; if it keeps happening, let us know.") and no exception or request-id detail.

- [ ] **Step 2: Write the failing test**

```csharp
public class IdentitySetupTests
{
    [Test]
    public void Test_database_has_both_users()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();
        Assert.That(ctx.Users.Select(u => u.Id).ToList(), Is.EquivalentTo(new[] { TestDatabase.UserA, TestDatabase.UserB }));
    }
}
```

- [ ] **Step 3: Run to verify it fails**

Run: `dotnet test tests/Scrutineer.Web.Tests`
Expected: build fails, because `TestDatabase` and `ScrutineerDbContext` are not defined.

- [ ] **Step 4: Wire Identity and the database in `Program.cs`**

- `AddDbContext<ScrutineerDbContext>(o => o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()))`, with the connection string named `Scrutineer`. The retry strategy covers Azure SQL waking from auto-pause (error 40613), so the first request after a quiet spell waits instead of failing.
- `appsettings.json`: `"Scrutineer": { "Registration": { "Open": false } }` and no connection string. `appsettings.Development.json`: `"ConnectionStrings": { "Scrutineer": "Server=(localdb)\\MSSQLLocalDB;Database=Scrutineer;Trusted_Connection=True;MultipleActiveResultSets=true" }`, plus `Open: true`. Production sets `ConnectionStrings__Scrutineer` in App Service configuration (plan 3). Startup throws a clear `InvalidOperationException` when the connection string is missing.
- Identity options are copied from MaintainMyAuto: `Password.RequiredLength = 8`, `RequireDigit`, `RequireLowercase`, `RequireUppercase` true, `RequireNonAlphanumeric = false`, `User.RequireUniqueEmail = true`, `SignIn.RequireConfirmedAccount = false` (plan 3 turns it on with real email).
- `Components/Account/Pages/Login.razor`: `PasswordSignInAsync(..., lockoutOnFailure: true)`.
- `Components/Account/Pages/Register.razor`: inject `IOptions<RegistrationOptions>`. When `Open` is false, render "Registration is closed." instead of the form, and make the POST handler add no user.
- Production keeps the template's `UseExceptionHandler("/Error")` and `UseHsts()`. `DetailedErrors` stays off outside Development.
- Remove the template's `UseMigrationsEndPoint()`. Migrations are applied by command.

- [ ] **Step 5: Implement `TestDatabase`**

`new DbContextOptionsBuilder<ScrutineerDbContext>().UseSqlite(connection)`, `EnsureCreated()`, then add the two users and save. `NewContext()` returns a new context on the same open connection. `Dispose` closes the connection.

- [ ] **Step 6: Run to verify it passes, and that the app builds**

Run: `dotnet build Scrutineer.slnx && dotnet test Scrutineer.slnx`
Expected: build succeeds with 0 warnings; the domain tests and `IdentitySetupTests` pass.

- [ ] **Step 7: Commit**

```bash
git add -A
git commit -m "Add Scrutineer.Web with Identity on SQL Server, and the web test project"
```

---

### Task 3: Data model, use type seed and the first migration

**Files:**
- Create in `src/Scrutineer.Web/Data/Records/`: `CarRecord.cs`, `UseTypeRecord.cs`, `UseRecord.cs`, `OdometerRecord.cs`, `ServiceItemRecord.cs`, `LimitRecord.cs` (holds `LimitRecord`, `WearLimitRecord`, `WearLifeRecord`, `OutingsLimitRecord`, `TimeLimitRecord`), `LogEntryRecord.cs`
- Create in `src/Scrutineer.Web/Data/Configuration/`: one `IEntityTypeConfiguration<T>` per record
- Modify: `src/Scrutineer.Web/Data/ScrutineerDbContext.cs`
- Create: `src/Scrutineer.Web/Data/Migrations/*_Initial.cs` (generated)
- Test: `tests/Scrutineer.Web.Tests/Data/DataModelTests.cs`

**Interfaces (produces):** all records are `public sealed class` except `LimitRecord`, which is `public abstract class`. Columns:

| Record | Properties |
|---|---|
| `CarRecord` | `int Id`, `string OwnerId` (FK to users, indexed), `string Name` (max 60), `string? Registration` (8), `string? Make` (40), `string? Model` (40), `int? Year`; collections `Uses`, `Readings`, `Items` |
| `UseTypeRecord` | `int Id`, `string Name` (30), `string PluralName` (30), `decimal TrackDayEquivalent` (precision 6,3), `string? OwnerId` (null = seeded), `int SortOrder` |
| `UseRecord` | `int Id`, `int CarId`, `int UseTypeId` (FK, restrict delete), `DateOnly Date`, `string? Venue` (100), `Intensity Intensity`, `string? Notes` (1000), `DateTime RecordedAtUtc` |
| `OdometerRecord` | `int Id`, `int CarId`, `DateOnly Date`, `int Miles` |
| `ServiceItemRecord` | `int Id`, `int CarId`, `string Name` (80), `ItemKind Kind`, `int SortOrder`; collections `Limits`, `Entries` |
| `LimitRecord` (TPH, discriminator column `LimitKind` with values `Wear`, `Outings`, `Time`) | `int Id`, `int ServiceItemId`, `bool GuideOnly` |
| `WearLimitRecord : LimitRecord` | `int? RoadMilesLife`, `List<WearLifeRecord> Lives` |
| `WearLifeRecord` | `int Id`, `int WearLimitRecordId`, `int UseTypeId`, `decimal Life` (precision 8,3) |
| `OutingsLimitRecord : LimitRecord` | `int Count`, `List<int> UseTypeIds` (empty = all types) |
| `TimeLimitRecord : LimitRecord` | `TimeUnit Unit`, `int Amount` |
| `LogEntryRecord` | `int Id`, `int ServiceItemId`, `DateOnly Date`, `LogOutcome Outcome`, `int? Odometer`, `string? Notes` (1000), `string? PartUsed` (100), `DateTime RecordedAtUtc` |

- Enums (`Intensity`, `ItemKind`, `TimeUnit`, `LogOutcome`) are the domain's, stored as strings.
- Deleting a car cascades to everything under it; deleting an item cascades to its limits and entries. `UseRecord.UseTypeId`, `WearLifeRecord.UseTypeId` and `UseTypeRecord.OwnerId` are `Restrict` (see Global Constraints).
- Indexes: `Uses (CarId, Date)`, `Readings (CarId, Date)`, `Entries (ServiceItemId, Date)`.
- Check constraints (bracket-quoted, which both SQL Server and SQLite accept): `UseTypes: [TrackDayEquivalent] > 0`; `WearLives: [Life] > 0`; `Limits: [RoadMilesLife] IS NULL OR [RoadMilesLife] > 0`, `[Count] IS NULL OR [Count] > 0`, `[Amount] IS NULL OR [Amount] > 0`. These match the domain guards, so a bad value can't be loaded.
- Seed `UseTypes` with `HasData`: `(1, "Track day", "Track days", 1.0, null, 1)`, `(2, "Sprint", "Sprints", 0.3, null, 2)`, `(3, "Hillclimb", "Hillclimbs", 0.3, null, 3)`, `(4, "Test day", "Test days", 1.0, null, 4)`.
- DbSets on the context: `Cars`, `UseTypes`, `Uses`, `Readings`, `Items`, `Limits`, `WearLives`, `Entries`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class DataModelTests
{
    [Test]
    public void Use_types_are_seeded_with_track_day_equivalents()
    {
        using var db = new TestDatabase();
        using var ctx = db.NewContext();
        var types = ctx.UseTypes.OrderBy(t => t.Id).ToList();
        Assert.That(types.Select(t => (t.Id, t.Name, t.TrackDayEquivalent)), Is.EqualTo(new[]
            { (1, "Track day", 1.0m), (2, "Sprint", 0.3m), (3, "Hillclimb", 0.3m), (4, "Test day", 1.0m) }));
    }

    [Test]
    public void A_car_with_every_kind_of_limit_round_trips()
    {
        // Save a car with one item holding a WearLimitRecord (Lives: TrackDay 3, RoadMilesLife 6000, GuideOnly true),
        // an OutingsLimitRecord (Count 1, UseTypeIds [2]) and a TimeLimitRecord (Months, 12); one entry (Replaced).
        // Reload in a new context with Include(Items).ThenInclude(Limits) and Include(Items).ThenInclude(Entries).
        // Assert each limit comes back as its subtype with the same values, and Lives holds (1, 3m).
    }

    [Test]
    public void An_outings_limit_of_zero_is_rejected_by_the_database()
    {
        // Save an item with OutingsLimitRecord { Count = 0 }.
        Assert.That(() => ctx.SaveChanges(), Throws.InstanceOf<DbUpdateException>());
    }
}
```

The decimal check constraints aren't tested on SQLite, which stores decimals as text and compares them as text.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter DataModelTests`
Expected: build fails, because the record types are not defined.

- [ ] **Step 3: Implement the records, configurations and seed**

Apply the configurations with `modelBuilder.ApplyConfigurationsFromAssembly(typeof(ScrutineerDbContext).Assembly)` after `base.OnModelCreating`.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter DataModelTests`
Expected: PASS (3 tests).

- [ ] **Step 5: Generate the SQL Server migration**

```bash
dotnet ef migrations add Initial --project src/Scrutineer.Web --output-dir Data/Migrations
dotnet ef migrations has-pending-model-changes --project src/Scrutineer.Web
```

Expected: the migration creates the Identity tables plus the tables above, with the check constraints and the 4 seeded use types. The second command reports no pending changes. No database is needed for either.

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "Add the data model, use type seed and initial SQL Server migration"
```

---

### Task 4: Clock, domain wiring and the due context

**Files:**
- Create in `src/Scrutineer.Web/Features/Shared/`: `ClockOptions.cs`, `DueOptions.cs`, `Clock.cs`, `BuildDueContext.cs`, `EvaluateCar.cs`, `ServiceRegistration.cs`, `CommandResult.cs`, `CurrentUser.cs`
- Create in `src/Scrutineer.Web/Data/`: `DomainConversion.cs`, `CarQueries.cs`
- Test in `tests/Scrutineer.Web.Tests/Shared/`: `ClockTests.cs`, `DomainConversionTests.cs`, `EvaluateCarTests.cs`
- Create: `tests/Scrutineer.Web.Tests/Infrastructure/TestClock.cs`

**Interfaces (produces):**
- `public sealed class ClockOptions { public const string Section = "Scrutineer:Clock"; public string TimeZoneId { get; set; } = "Europe/London"; }`
- `public sealed class DueOptions { public const string Section = "Scrutineer:Due"; public int DueSoonDays { get; set; } = 14; public decimal IntensityLight { get; set; } = 0.5m; public decimal IntensityTypical { get; set; } = 1m; public decimal IntensityHeavy { get; set; } = 1.5m; }`
- `public sealed class Clock(TimeProvider time, IOptions<ClockOptions> options)` with `DateOnly Today()` and `DateTime UtcNow()`. Copy the time zone lookup and its UTC fallback from MaintainMyAuto's `LocalDateProvider`.
- `public static class DomainConversion`: extension methods `Use ToDomain(this UseRecord)` (Sequence = `RecordedAtUtc.Ticks`), `OdometerReading ToDomain(this OdometerRecord)`, `UseType ToDomain(this UseTypeRecord)`, `LogEntry ToDomain(this LogEntryRecord)` (Sequence = `RecordedAtUtc.Ticks`), `Limit ToDomain(this LimitRecord)` (an empty `UseTypeIds` becomes `null`), `ServiceItem ToDomain(this ServiceItemRecord)` (needs `Limits`, their `Lives`, and `Entries` loaded).
- `public static class CarQueries`: `IQueryable<CarRecord> OwnedBy(this IQueryable<CarRecord>, string userId)`, `IQueryable<CarRecord> WithMaintenanceData(this IQueryable<CarRecord>)` (includes Uses, Readings, Items→Limits→Lives, Items→Entries; uses split queries), `IQueryable<UseTypeRecord> VisibleTo(this IQueryable<UseTypeRecord>, string userId)` (where `OwnerId == null || OwnerId == userId`).
- `public sealed class BuildDueContext(Clock clock, TypicalUseTypeSelector typical, IOptions<DueOptions> options)` with `DueContext Execute(IReadOnlyCollection<UseTypeRecord> useTypes, IReadOnlyList<Use> uses)`.
- `public sealed record ItemEvaluation(ServiceItemRecord Item, ServiceItemResult Result);` and `public sealed record CarEvaluation(DueContext Context, IReadOnlyList<ItemEvaluation> Items);`
- `public sealed class EvaluateCar(BuildDueContext dueContext, ServiceItemEvaluator evaluator)` with `CarEvaluation Execute(CarRecord car, IReadOnlyCollection<UseTypeRecord> useTypes)`. The car must be loaded with `WithMaintenanceData()`. The due context (including the typical use type) is built once per car, not once per item.
- `public record CommandResult(bool Found, IReadOnlyDictionary<string, string> Errors)` with `bool Succeeded => Found && Errors.Count == 0` and statics `Ok()`, `NotFound()`, `Invalid(string field, string message)`, `Invalid(IReadOnlyDictionary<string, string> errors)`. Also `public sealed record CommandResult<T>(bool Found, IReadOnlyDictionary<string, string> Errors, T? Value) : CommandResult(Found, Errors)` with `Ok(T value)`. Error keys are the form field names the pages use.
- `public interface ICurrentUser { string Id { get; } }` and `public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser`. It reads `ClaimTypes.NameIdentifier` and throws `UnauthorizedAccessException` when there isn't one.
- `public static class ServiceRegistration` with `IServiceCollection AddScrutineer(this IServiceCollection, IConfiguration)`:
  - Binds the options classes and `RegistrationOptions`.
  - Registers `TimeProvider.System`, plus `Clock` and the domain classes (`UseTypeLifeResolver`, `WearShareCalculator`, `RoadMilesCalculator`, the three `ILimitEvaluator`s, `BaselineSelector`, `ServiceItemEvaluator`, `TypicalUseTypeSelector`) as singletons.
  - Registers `BuildDueContext`, `EvaluateCar` and `ICurrentUser` as scoped.
  - Every later task adds its handlers here, as scoped.
  - `Program.cs` calls it.
- Tests: `internal static class TestClock` with `Clock At(DateTimeOffset utcNow)` (a `FakeTimeProvider` with default `ClockOptions`) and `Clock On(DateOnly londonDate)` (noon UTC that day).

- [ ] **Step 1: Write the failing tests**

```csharp
public class ClockTests
{
    [Test]
    public void Just_after_midnight_in_summer_is_already_the_next_day_in_London()
        => Assert.That(TestClock.At(new DateTimeOffset(2027, 6, 1, 23, 30, 0, TimeSpan.Zero)).Today(), Is.EqualTo(new DateOnly(2027, 6, 2)));

    [Test]
    public void Midnight_utc_in_winter_is_the_same_day_in_London()
        => Assert.That(TestClock.At(new DateTimeOffset(2027, 1, 1, 0, 30, 0, TimeSpan.Zero)).Today(), Is.EqualTo(new DateOnly(2027, 1, 1)));
}

public class DomainConversionTests
{
    // Wear_limit_becomes_life_by_use_type: Lives (1, 3m), (2, 10m), RoadMilesLife 6000, GuideOnly true
    //   -> WearLimit with LifeByUseType {1: 3, 2: 10}, RoadMilesLife 6000, GuideOnly true.
    // Outings_limit_with_no_types_means_all_types: UseTypeIds [] -> OutingsLimit.UseTypeIds is null.
    // Outings_limit_keeps_its_type_filter: UseTypeIds [2] -> set {2}.
    // Log_entry_sequence_is_recording_ticks: RecordedAtUtc 2027-05-10T18:00Z -> Sequence == that DateTime's Ticks.
}

public class EvaluateCarTests
{
    // Typical_use_type_comes_from_the_cars_own_uses: a car with 3 sprints and 1 track day in the last 12 months
    //   -> evaluation.Context.TypicalUseTypeId == UseTypeIds.Sprint.
    // Brake_fluid_is_due_after_three_track_days: an item with WearLimitRecord (TrackDay 3), entry Done on 1 Mar,
    //   three Typical track days in April; clock on 1 May -> that item's Result.Status == DueStatus.Due.
    // Context_uses_configured_intensity_and_due_soon_days: DueOptions with DueSoonDays 21
    //   -> Context.DueSoonDays == 21, and Intensity.Light == 0.5m by default.
}
```

Build `EvaluateCar` in tests with `new EvaluateCar(new BuildDueContext(clock, new TypicalUseTypeSelector(), Options.Create(new DueOptions())), <evaluator built like the domain tests' TestData.Evaluator()>)`. Put that in a `TestServices` helper in `Infrastructure/` so later tasks can reuse it.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Shared"`
Expected: build fails, because the types are not defined.

- [ ] **Step 3: Implement the interfaces above**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Shared"`
Expected: PASS (9 tests).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add the clock, domain wiring and per-car due evaluation"
```

---

### Task 5: Add a car from the track-car template, and set starting points

**Files:**
- Create in `src/Scrutineer.Web/Features/Cars/`: `TrackCarTemplate.cs`, `AddCar.cs`, `ListCars.cs`, `GetSetupItems.cs`, `SetStartingPoints.cs`
- Test in `tests/Scrutineer.Web.Tests/Cars/`: `AddCarTests.cs`, `ListCarsTests.cs`, `SetStartingPointsTests.cs`

**Interfaces (produces):**
- `public static class TrackCarTemplate { public static List<ServiceItemRecord> CreateItems(); }` returns new records on every call, with `SortOrder` 0..10 in the table's order.
- `public sealed record AddCarCommand(string Name, string? Registration, string? Make, string? Model, int? Year);`
- `public sealed class AddCar(ScrutineerDbContext db, Clock clock)` with `Task<CommandResult<int>> Execute(string userId, AddCarCommand command, CancellationToken ct = default)`. It returns the new car's id.
- `public sealed record CarSummary(int Id, string Name, string? Registration);`
- `public sealed class ListCars(ScrutineerDbContext db)` with `Task<IReadOnlyList<CarSummary>> Execute(string userId, CancellationToken ct = default)`. Cars come most recently used first (latest use date), then newest first. The sort happens in memory, since an owner has few cars.
- `public sealed record SetupItem(int ItemId, string Name, ItemKind Kind);` and `public sealed record SetupView(int CarId, string CarName, IReadOnlyList<SetupItem> Items);`
- `public sealed class GetSetupItems(ScrutineerDbContext db)` with `Task<SetupView?> Execute(string userId, int carId, CancellationToken ct = default)`. It returns only the items that have no log entries yet.
- `public sealed record StartingPoint(int ItemId, DateOnly? LastDone);`
- `public sealed class SetStartingPoints(ScrutineerDbContext db, Clock clock)` with `Task<CommandResult> Execute(string userId, int carId, IReadOnlyList<StartingPoint> points, CancellationToken ct = default)`.

**Template values (draft; the owner reviews them before release, per spec 5.6):**

| # | Item | Kind | Limits |
|---|---|---|---|
| 0 | Brake fluid | Service | Wear (Track day 3, Sprint 10) · Time 12 Months |
| 1 | Brake pads (front) | Inspect and replace | Outings 1 · Wear guide only (Track day 4, road miles 20,000) |
| 2 | Brake pads (rear) | Inspect and replace | Outings 1 · Wear guide only (Track day 8, road miles 30,000) |
| 3 | Tyres | Inspect and replace | Outings 1 · Wear guide only (Track day 5, road miles 10,000) · Time 5 Years |
| 4 | Engine oil and filter | Service | Wear (Track day 4, road miles 6,000) · Time 12 Months |
| 5 | Gearbox oil | Service | Wear (Track day 10, road miles 20,000) · Time 2 Years |
| 6 | Wheel nut torque check | Service | Outings 1 |
| 7 | Alignment check | Service | Wear (Track day 6) · Time 12 Months |
| 8 | Harness and seat check | Inspect and replace | Outings 1 · Time 5 Years |
| 9 | Battery and kill switch | Service | Time 6 Months |
| 10 | Fire extinguisher service | Service | Time 2 Years |

**Rules:**
- `AddCar`:
  - `Name` is required (trimmed, max 60). Error key `Name`: "Give the car a name."
  - `Registration` is uppercased with spaces removed, max 8. Error key `Registration`.
  - `Year`, when given, is between 1900 and `clock.Today().Year + 1`. Error key `Year`.
  - Make and Model are trimmed, max 40.
  - The car gets `TrackCarTemplate.CreateItems()`.
- `SetStartingPoints`:
  - Each point's item must belong to the car. Otherwise the whole command is `NotFound`.
  - A `LastDone` after today is rejected with key `Items[i].LastDone`: "That date is in the future."
  - Points with `LastDone` null are skipped (the item keeps needing a starting point).
  - Items that already have an entry are skipped.
  - New entries are `Done` for Service items and `Replaced` for Inspect-and-replace items, with `RecordedAtUtc = clock.UtcNow()`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class AddCarTests
{
    // Adds_the_eleven_template_items_in_order: names in SortOrder match the table.
    // Harness_tyres_and_pads_are_inspect_and_replace: those four items have Kind InspectAndReplace; the rest Service.
    // Brake_fluid_lasts_three_track_days_ten_sprints_or_twelve_months: its WearLimitRecord Lives == {(1, 3m), (2, 10m)},
    //   RoadMilesLife null, GuideOnly false; its TimeLimitRecord == (Months, 12).
    // Pad_wear_is_a_guide_only: front pads' WearLimitRecord.GuideOnly is true and its OutingsLimitRecord.Count == 1.
    // Two_cars_get_separate_limit_rows: two AddCar calls -> no LimitRecord Id shared between the cars.
    // Registration_is_normalised: " ab12 cde " -> "AB12CDE".
    // Blank_name_is_rejected: Errors["Name"] == "Give the car a name.", no car saved.
    // Year_next_year_plus_one_is_rejected: Clock on 2027-06-01, Year 2029 -> Errors contains "Year".
}

public class ListCarsTests
{
    // Lists_only_my_cars_most_recently_used_first: UserA has cars X (use in May) and Y (use in June) and UserB has Z
    //   -> UserA's list is [Y, X].
}

public class SetStartingPointsTests
{
    // Service_items_get_done_and_inspect_items_get_replaced: brake fluid and front pads both dated 2027-03-01
    //   -> entries (Done) and (Replaced).
    // Not_sure_leaves_the_item_without_an_entry: LastDone null -> no entry; GetSetupItems still lists it.
    // Future_date_is_rejected: Clock on 2027-06-01, LastDone 2027-06-02 -> Errors key "Items[0].LastDone", nothing saved.
    // Another_users_car_is_not_found: UserB on UserA's car -> Found false, nothing saved.
    // Item_from_a_different_car_is_not_found: an ItemId from UserA's other car -> Found false.
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Cars"`
Expected: build fails, because the handlers are not defined.

- [ ] **Step 3: Implement the template, handlers and rules above, and register the handlers**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Cars"`
Expected: PASS (14 tests).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add a car from the track-car template and record when items were last done"
```

---

### Task 6: Odometer readings

**Files:**
- Create in `src/Scrutineer.Web/Features/Usage/`: `CheckOdometerReading.cs`, `RecordOdometer.cs`, `GetCarHeader.cs`
- Test in `tests/Scrutineer.Web.Tests/Usage/`: `CheckOdometerReadingTests.cs`, `RecordOdometerTests.cs`

**Interfaces (produces):**
- `public sealed class CheckOdometerReading(ScrutineerDbContext db)` with `Task<string?> Execute(int carId, DateOnly date, int miles, int? ignoreReadingId = null, CancellationToken ct = default)`. It returns an error message or null. The caller has already checked that the car is owned.
- `public sealed record RecordOdometerCommand(int CarId, DateOnly Date, int Miles);`
- `public sealed class RecordOdometer(ScrutineerDbContext db, Clock clock, CheckOdometerReading check)` with `Task<CommandResult> Execute(string userId, RecordOdometerCommand command, CancellationToken ct = default)`.
- `public sealed record CarHeader(int CarId, string CarName, DateOnly Today);` and `public sealed class GetCarHeader(ScrutineerDbContext db, Clock clock)` with `Task<CarHeader?> Execute(string userId, int carId, CancellationToken ct = default)`. It serves pages that only need to know the car is the user's, such as the odometer page.

**Rules:**
- `Miles` must be between 0 and 2,000,000: "Enter the mileage shown on the odometer."
- `Miles` must be at least the highest reading dated on or before `Date`: "That's lower than the {miles:N0} miles recorded on {date:d MMM yyyy}."
- `Miles` must be at most the lowest reading dated after `Date`: "That's higher than the {miles:N0} miles recorded on {date:d MMM yyyy}."
- The reading with `ignoreReadingId` is left out of both comparisons.
- `RecordOdometer` rejects a date after today (key `Date`: "That date is in the future."). It puts the check's message under key `Miles`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class CheckOdometerReadingTests
{
    // Existing readings: 1 Mar 10,000 and 1 May 12,000.
    // [TestCase("2027-04-01", 11000, null)]                                  between them -> fine
    // [TestCase("2027-06-01", 11999, "That's lower than the 12,000 miles recorded on 1 May 2027.")]
    // [TestCase("2027-04-01", 12500, "That's higher than the 12,000 miles recorded on 1 May 2027.")]
    // [TestCase("2027-05-01", 12000, null)]                                  same day, same reading -> fine
    // Editing_a_reading_ignores_its_own_value: changing the 1 May reading to 11,500 with ignoreReadingId = its id -> null.
}

public class RecordOdometerTests
{
    // Saves_a_reading: Found and Succeeded, one OdometerRecord (2027-06-01, 12,345).
    // Lower_reading_is_rejected_under_Miles: Errors["Miles"] starts with "That's lower than".
    // Future_date_is_rejected: Clock on 2027-06-01, Date 2027-06-02 -> Errors["Date"].
    // Another_users_car_is_not_found: Found false, nothing saved.
    // Car_header_is_null_for_another_users_car (GetCarHeader).
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Odometer"`
Expected: build fails, because the handlers are not defined.

- [ ] **Step 3: Implement and register**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Odometer"`
Expected: PASS (10 tests).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Record odometer readings, rejecting ones out of order with their neighbours"
```

---

### Task 7: Log a use

**Files:**
- Create in `src/Scrutineer.Web/Features/Usage/`: `LogUse.cs`, `GetLogUseDefaults.cs`
- Test in `tests/Scrutineer.Web.Tests/Usage/`: `LogUseTests.cs`, `GetLogUseDefaultsTests.cs`

**Interfaces (produces):**
- `public sealed record LogUseCommand(int CarId, int UseTypeId, DateOnly Date, string? Venue, Intensity Intensity, int? Odometer, string? Notes);`
- `public sealed class LogUse(ScrutineerDbContext db, Clock clock, CheckOdometerReading check)` with `Task<CommandResult> Execute(string userId, LogUseCommand command, CancellationToken ct = default)`.
- `public sealed record UseTypeOption(int Id, string Name);`
- `public sealed record LogUseDefaults(int CarId, string CarName, IReadOnlyList<UseTypeOption> UseTypes, int SelectedUseTypeId, IReadOnlyList<string> RecentVenues, DateOnly Today);`
- `public sealed class GetLogUseDefaults(ScrutineerDbContext db, Clock clock)` with `Task<LogUseDefaults?> Execute(string userId, int carId, CancellationToken ct = default)`.

**Rules:**
- `LogUse`:
  - The use type must be visible to the user. Key `UseTypeId`: "Choose what kind of outing it was."
  - The date can't be after today. Key `Date`.
  - `Venue` and `Notes` are trimmed; empty becomes null. Venue max 100, notes max 1000.
  - An `Odometer`, when given, must pass `CheckOdometerReading`. Key `Odometer`.
  - On success it saves a `UseRecord` with `RecordedAtUtc = clock.UtcNow()`. When an odometer is given, it also saves an `OdometerRecord` for the same date.
- `GetLogUseDefaults`:
  - `UseTypes` come in `SortOrder`.
  - `SelectedUseTypeId` is the car's latest use's type (by date, then `RecordedAtUtc`), else Track day.
  - `RecentVenues` are this user's venues across all cars, latest first, distinct, at most 10. Take the latest 200 uses that have a venue, then de-duplicate in memory.

- [ ] **Step 1: Write the failing tests**

```csharp
public class LogUseTests
{
    // Logs_a_track_day: saved UseRecord (TrackDay, 2027-06-01, "Snetterton", Typical), RecordedAtUtc == the fake clock's now.
    // Odometer_creates_a_reading_too: Odometer 12,400 -> an OdometerRecord (2027-06-01, 12,400).
    // Odometer_lower_than_an_earlier_reading_is_rejected: Errors["Odometer"], and neither the use nor a reading is saved.
    // Unknown_use_type_is_rejected: UseTypeId 99 -> Errors["UseTypeId"].
    // Blank_venue_is_stored_as_null: Venue "  " -> Venue null.
    // Just_after_midnight_in_summer_today_is_not_the_future: (Review Focus 5) clock at 2027-06-01T23:30Z, Date 2027-06-02 -> Succeeded.
    // Another_users_car_is_not_found: Found false.
}

public class GetLogUseDefaultsTests
{
    // Preselects_the_last_used_type: the car's latest use was a Sprint -> SelectedUseTypeId 2.
    // Defaults_to_track_day_with_no_uses -> 1.
    // Recent_venues_are_distinct_latest_first_across_my_cars:
    //   uses at Snetterton (Jun), Curborough (May), Snetterton (Apr) on two of UserA's cars, plus UserB at Brands
    //   -> ["Snetterton", "Curborough"].
    // Another_users_car_is_null.
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~LogUse"`
Expected: build fails, because the handlers are not defined.

- [ ] **Step 3: Implement and register**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~LogUse"`
Expected: PASS (11 tests).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Log a use with type, venue, intensity and an optional odometer reading"
```

---

### Task 8: Owners'-language wording

**Files:**
- Create in `src/Scrutineer.Web/Features/Checklist/`: `WordingContext.cs`, `DescribeLimit.cs`, `DescribeChecklistItem.cs`
- Test in `tests/Scrutineer.Web.Tests/Checklist/`: `DescribeLimitTests.cs`, `DescribeChecklistItemTests.cs`

**Interfaces (produces):**
- `public sealed record UseTypeNames(string Singular, string Plural);` holds lowercase names, e.g. ("track day", "track days").
- `public sealed record WordingContext(DateOnly Today, int TypicalUseTypeId, IReadOnlyDictionary<int, UseTypeNames> Names)` with `public static WordingContext From(CarEvaluation evaluation, IReadOnlyCollection<UseTypeRecord> useTypes)`. `From` takes `Today` and `TypicalUseTypeId` from `evaluation.Context` and lowercases `Name` and `PluralName`. `GetChecklist` and `GetItemDetail` both build the context this way.
- `public sealed record LatestOuting(DateOnly Date, string UseTypeName, string? Venue);`
- `public sealed record ItemWording(string Headline, string? Note);`
- `public sealed class DescribeLimit` with `string Execute(LimitResult result, WordingContext context)`.
- `public sealed class DescribeChecklistItem(DescribeLimit describeLimit)` with `ItemWording Execute(ItemKind kind, ServiceItemResult result, LatestOuting? latest, WordingContext context)`.

**`DescribeLimit` rules** (n means `floor(TypicalOutingsLeft)`, clamped at 0; names come from the typical use type):

| Limit, situation | Text |
|---|---|
| any limit, NeedsStartingPoint | `not done yet` |
| Wear, not guide-only, Overdue | `overdue` |
| Wear with a typical share, n ≥ 1 | `about {n} {singular if n == 1 else plural} left`, or `roughly ...` when guide-only |
| Wear with a typical share, n < 1 (not overdue, or guide-only) | `less than 1 {singular} left` |
| Wear with no typical share but a road life | `about {floor(max(0, 1 − WearUsed) × RoadMilesLife):N0} road miles left` (`roughly` when guide-only) |
| Wear otherwise | `{round(WearUsed × 100)}% used` |
| Outings, Overdue | `overdue` |
| Outings, Due | `do before next use` |
| Outings, Ok, Count 1 | `after every outing`, or `after every {singular}` when the filter holds exactly one type |
| Outings, Ok, Count > 1 | `{OutingsLeft} more {outing(s) or that type's singular/plural}` |
| Time, Overdue | `overdue since {DueDate:d MMM yyyy}` |
| Time, due date is today / tomorrow | `due today` / `due tomorrow` |
| Time, 2–31 days away | `due in {days} days` |
| Time, further away | `due in {whole months} month(s)`, or `due in {whole years} years` from 24 months on |

**`DescribeChecklistItem` rules:**
1. The deciding limit is the worst-status non-guide limit; ties go to the earliest in the item's list. With no non-guide limits, it is the first limit.
2. Headline:
   - If the item is Inspect and replace, the deciding limit is Outings and its status is Due or Overdue: `check after {latest.Venue ?? latest.UseTypeName}`, or `check before next use` when there's no latest outing.
   - If the item's status is NeedsStartingPoint: `when was this last done?`.
   - Otherwise: `DescribeLimit` of the deciding limit.
3. Note: if the item has a guide-only Wear limit with a baseline, `DescribeLimit` of it (e.g. `roughly 2 track days left`); otherwise null.

- [ ] **Step 1: Write the failing tests**

Write one `[TestCase]` or `[Test]` per table row in `DescribeLimitTests`, building `LimitResult`s by hand (no database). Include these:
- 2.9999995 typical outings left reads `about 2 track days left`.
- 1 reads `about 1 track day left`.
- 0.4 reads `less than 1 track day left`.
- A guide-only result with `TypicalOutingsLeft` −0.5 reads `less than 1 track day left`, not `overdue`.
- Typical type Sprint with 3 left reads `about 3 sprints left`.
- A time limit due on 30 Sep, seen from 1 Jun, reads `due in 3 months`.
- A time limit due on 1 Jun 2030, seen from 1 Jun 2027, reads `due in 3 years`.
- An outings filter {Sprint} with Count 3 and 2 left reads `2 more sprints`.

`DescribeChecklistItemTests`:
- `Inspection_due_names_the_latest_venue`: pads with Outings Due and a guide wear limit, latest at Snetterton. Expect Headline `check after Snetterton` and Note `roughly 2 track days left`.
- `Inspection_due_without_a_venue_names_the_use_type`: Headline `check after sprint`.
- `Overdue_beats_ok_when_choosing_the_headline`: wear Ok and time Overdue. Expect the time limit's text.
- `Needs_a_starting_point_asks_when_it_was_last_done`.
- `Guide_only_overdue_wear_never_becomes_the_headline`: wear guide-only (less than 1 left) and outings Ok. Expect Headline `after every outing`.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Describe"`
Expected: build fails, because the types are not defined.

- [ ] **Step 3: Implement and register** (both stateless; register them as singletons)

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Describe"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Describe limits and checklist items in owners' terms"
```

---

### Task 9: The checklist and ticking an item

**Files:**
- Create in `src/Scrutineer.Web/Features/Checklist/`: `GetChecklist.cs`, `GetTickForm.cs`, `TickServiceItem.cs`
- Test in `tests/Scrutineer.Web.Tests/Checklist/`: `GetChecklistTests.cs`, `TickServiceItemTests.cs`
- Modify: `tests/Scrutineer.Web.Tests/Infrastructure/TestDatabase.cs` (add `Task<int> AddTemplateCarAsync(string ownerId, string name = "Elise")`, which inserts a car with `TrackCarTemplate.CreateItems()`)

**Interfaces (produces):**
- `public sealed record ChecklistLine(int ItemId, string Name, ItemKind Kind, DueStatus Status, string Headline, string? Note);`
- `public sealed record ChecklistView(int CarId, string CarName, IReadOnlyList<CarSummary> OtherCars, IReadOnlyList<ChecklistLine> Lines)` with `int ToDoCount => Lines.Count(l => l.Status >= DueStatus.Due)`.
- `public sealed class GetChecklist(ScrutineerDbContext db, EvaluateCar evaluate, DescribeChecklistItem describe)` with `Task<ChecklistView?> Execute(string userId, int carId, CancellationToken ct = default)`.
- `public sealed record TickFormView(int ItemId, int CarId, string ItemName, ItemKind Kind, DateOnly Today);`
- `public sealed class GetTickForm(ScrutineerDbContext db, Clock clock)` with `Task<TickFormView?> Execute(string userId, int itemId, CancellationToken ct = default)`.
- `public sealed record TickCommand(int ItemId, LogOutcome Outcome, DateOnly Date, int? Odometer, string? Notes, string? PartUsed);`
- `public sealed class TickServiceItem(ScrutineerDbContext db, Clock clock)` with `Task<CommandResult<int>> Execute(string userId, TickCommand command, CancellationToken ct = default)`. It returns the item's car id, so the page can go back to the checklist.

**Rules:**
- `GetChecklist`:
  - Lines are ordered Overdue, then Due, then NeedsStartingPoint, then Ok. Within a status they keep `SortOrder`, then name.
  - `WordingContext` comes from `WordingContext.From(evaluation, visibleUseTypes)`.
  - `LatestOuting` is the car's latest use by date, then `RecordedAtUtc`.
  - `OtherCars` is the user's other cars, ordered by name.
- `TickServiceItem`:
  - Service items accept only `Done`; Inspect-and-replace items accept only `Checked` or `Replaced`. Key `Outcome`: "Choose what you did."
  - The date can't be after today. Key `Date`.
  - `Odometer`, when given, must be 0–2,000,000. Key `Odometer`.
  - Notes and part are trimmed, max 1000 and 100.
  - `RecordedAtUtc = clock.UtcNow()`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class GetChecklistTests
{
    // New_car_needs_starting_points_everywhere: a fresh template car -> 11 lines, all NeedsStartingPoint, ToDoCount 0.
    // Overdue_comes_first_then_due_then_starting_points_then_ok:
    //   brake fluid Done 1 Jan 2027; track days on 10 Feb, 10 Mar, 10 Apr and 20 May (brake fluid Overdue);
    //   wheel nuts Done 1 May (Due after the 20 May outing); battery Done 1 May (Ok); the rest have no entries.
    //   Clock on 1 Jun 2027.
    //   -> first line "Brake fluid", second "Wheel nut torque check", last line "Battery and kill switch".
    // Pads_due_after_an_outing_say_check_after_the_venue: front pads Replaced 1 Mar; a use at Snetterton on 1 May
    //   -> pads line Status Due, Headline "check after Snetterton".
    // Lists_my_other_cars_for_the_switcher: UserA has Elise and Caterham -> the Elise view's OtherCars == [Caterham].
    // Another_users_car_is_null.
}

public class TickServiceItemTests
{
    // Checked_fine_the_same_evening_clears_the_inspection: (Review Focus 1)
    //   front pads Replaced 1 Mar; LogUse a track day dated 1 Jun at 18:00 UTC; then at 21:00 UTC tick front pads
    //   Checked dated 1 Jun -> GetChecklist shows front pads Status Ok.
    // Replaced_resets_the_guide_wear_too: pads Replaced today -> the guide wear note reads "roughly 4 track days left".
    // Done_on_a_service_item_resets_it: brake fluid overdue, tick Done today -> Ok.
    // Checked_is_refused_for_a_service_item: Errors["Outcome"].
    // Done_is_refused_for_an_inspect_item: Errors["Outcome"].
    // Future_date_is_rejected: Errors["Date"].
    // Another_users_item_is_not_found: Found false, nothing saved.
}
```

Tests that need a use go through `LogUse` with a fake clock, so `RecordedAtUtc` is set the way the app sets it. Advance the `FakeTimeProvider` between the two calls.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Checklist"`
Expected: build fails, because the handlers are not defined.

- [ ] **Step 3: Implement and register**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Checklist"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Build the before-next-use checklist and log work by ticking items"
```

---

### Task 10: Item detail, edit how long an item lasts, add and remove items

**Files:**
- Create in `src/Scrutineer.Web/Features/Items/`: `ItemForm.cs`, `BuildItemLimits.cs`, `GetItemDetail.cs`, `GetItemForm.cs`, `GetNewItemForm.cs`, `UpdateServiceItem.cs`, `AddServiceItem.cs`, `RemoveServiceItem.cs`
- Test in `tests/Scrutineer.Web.Tests/Items/`: `BuildItemLimitsTests.cs`, `UpdateServiceItemTests.cs`, `AddAndRemoveServiceItemTests.cs`, `GetItemDetailTests.cs`

**Interfaces (produces):**
- `public sealed class ItemForm` with settable properties:
  - `string Name`
  - `ItemKind Kind`
  - `Dictionary<int, decimal?> WearLife` (keyed by use type id)
  - `int? RoadMilesLife`
  - `bool WearGuideOnly`
  - `int? OutingsCount`
  - `List<int> OutingsUseTypeIds` (empty = any type)
  - `int? TimeAmount`
  - `TimeUnit TimeUnit` (default `Months`)

  It also has `static ItemForm FromRecord(ServiceItemRecord item)`. An item has at most one limit of each kind; the form holds one of each.
- `public sealed record ItemLimitsResult(IReadOnlyList<LimitRecord> Limits, IReadOnlyDictionary<string, string> Errors);`
- `public sealed class BuildItemLimits` with `ItemLimitsResult Execute(ItemForm form, IReadOnlyCollection<int> knownUseTypeIds)`. It is pure and builds new, unsaved records.
- `public sealed record LimitLine(string Kind, string Description, bool GuideOnly, int? PercentUsed);`
- `public sealed record EntryLine(int EntryId, DateOnly Date, LogOutcome Outcome, int? Odometer, string? Notes, string? PartUsed);`
- `public sealed record ItemDetailView(int ItemId, int CarId, string Name, ItemKind Kind, DueStatus Status, IReadOnlyList<LimitLine> Limits, IReadOnlyList<EntryLine> Entries);`
- `public sealed class GetItemDetail(ScrutineerDbContext db, EvaluateCar evaluate, DescribeLimit describe)` with `Task<ItemDetailView?> Execute(string userId, int itemId, CancellationToken ct = default)`. Entries come latest first.
- `public sealed record ItemFormView(int ItemId, int CarId, ItemForm Form, IReadOnlyList<UseTypeOption> UseTypes);`
- `public sealed class GetItemForm(ScrutineerDbContext db)` with `Task<ItemFormView?> Execute(string userId, int itemId, CancellationToken ct = default)`.
- `public sealed class GetNewItemForm(ScrutineerDbContext db)` with `Task<ItemFormView?> Execute(string userId, int carId, CancellationToken ct = default)`. It returns `ItemId` 0, a blank form (Kind Service) and the visible use types, or null when the car isn't the user's.
- `public sealed class UpdateServiceItem(ScrutineerDbContext db, BuildItemLimits build)` with `Task<CommandResult> Execute(string userId, int itemId, ItemForm form, CancellationToken ct = default)`. It replaces the item's limits wholesale; entries are kept.
- `public sealed class AddServiceItem(ScrutineerDbContext db, BuildItemLimits build)` with `Task<CommandResult<int>> Execute(string userId, int carId, ItemForm form, CancellationToken ct = default)`. It returns the new item id, with `SortOrder` = max + 1.
- `public sealed class RemoveServiceItem(ScrutineerDbContext db)` with `Task<CommandResult<int>> Execute(string userId, int itemId, CancellationToken ct = default)`. It returns the car id and deletes the item's limits and entries.

**`BuildItemLimits` rules** (error keys are the form field names):

| Field | Rule | Message |
|---|---|---|
| `Name` | required, trimmed, max 80 | "Give the item a name." |
| `WearLife[{id}]` | blank, or 0 < value ≤ 1000; id must be a known use type | "Enter a number of outings above 0, or leave it blank." |
| `RoadMilesLife` | blank, or 1–500,000 | "Enter road miles above 0, or leave it blank." |
| `OutingsCount` | blank, or 1–1000 | "Enter how many outings, 1 or more, or leave it blank." |
| `TimeAmount` | blank, or 1–1000 | "Enter how many days, months or years, 1 or more, or leave it blank." |
| (form, key `""`) | at least one limit that isn't guide-only | "Say how long this item lasts: outings, road miles or time." |

- A Wear limit is created only if some life or road miles is filled in. `WearGuideOnly` applies to it.
- Outings and Time limits are never guide-only from this form.

`PercentUsed` is `round(WearUsed × 100)` for Wear limits with a baseline, otherwise null. `Kind` text is `Wear`, `Outings` or `Time`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class BuildItemLimitsTests
{
    // Brake_fluid_form_builds_wear_and_time: WearLife {1: 3, 2: 10}, TimeAmount 12 Months
    //   -> a WearLimitRecord with 2 Lives, and a TimeLimitRecord (Months, 12); no errors.
    // [TestCase(0)] [TestCase(-1)] Zero_or_negative_life_is_rejected(decimal life) -> Errors["WearLife[1]"].
    // Zero_road_miles_is_rejected -> Errors["RoadMilesLife"].
    // Zero_outings_is_rejected -> Errors["OutingsCount"].
    // Everything_blank_is_rejected -> Errors[""] == "Say how long this item lasts: outings, road miles or time."
    // Guide_only_wear_alone_is_rejected: WearLife {1: 4}, WearGuideOnly true, nothing else -> Errors[""].
    // Unknown_use_type_is_rejected: WearLife {99: 3} -> Errors["WearLife[99]"].
    // Blank_name_is_rejected -> Errors["Name"].
}

public class UpdateServiceItemTests
{
    // Changing_brake_fluid_to_two_track_days_applies_to_past_uses: Done 1 Mar, 2 track days since; Ok with life 3
    //   -> update to life 2 -> GetChecklist shows brake fluid Due.
    // Invalid_form_changes_nothing: TimeAmount 0 -> Errors["TimeAmount"], and the stored limits are unchanged.
    // Form_round_trips_through_FromRecord: FromRecord(brake fluid) has WearLife[1] == 3, WearLife[2] == 10,
    //   TimeAmount 12, TimeUnit Months.
    // Another_users_item_is_not_found.
}

public class AddAndRemoveServiceItemTests
{
    // Adds_a_clutch_item_last: name "Clutch", Service, WearLife {1: 20} -> new item SortOrder 11.
    // Removing_an_item_deletes_its_entries: remove brake fluid after one tick -> no item, no entries, no limits for it.
    // Another_users_car_or_item_is_not_found (both handlers).
}

public class GetItemDetailTests
{
    // Shows_percentage_used_for_wear: brake fluid Done, 1 Typical track day since, life 3 -> wear LimitLine PercentUsed 33.
    // Entries_latest_first.
    // Another_users_item_is_null.
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Items"`
Expected: build fails, because the types are not defined.

- [ ] **Step 3: Implement and register**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Items"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Show item detail and let owners change, add and remove items in their own terms"
```

---

### Task 11: History, with edit and delete

**Files:**
- Create in `src/Scrutineer.Web/Features/History/`: `GetCarHistory.cs`, `GetUseForEdit.cs`, `UpdateUse.cs`, `DeleteUse.cs`, `GetReadingForEdit.cs`, `UpdateOdometerReading.cs`, `DeleteOdometerReading.cs`, `GetEntryForEdit.cs`, `UpdateLogEntry.cs`, `DeleteLogEntry.cs`
- Test in `tests/Scrutineer.Web.Tests/History/`: `GetCarHistoryTests.cs`, `UseEditTests.cs`, `ReadingEditTests.cs`, `EntryEditTests.cs`

**Interfaces (produces):**
- `public enum HistoryKind { Use, Odometer, Maintenance }`
- `public sealed record HistoryRow(HistoryKind Kind, int Id, DateOnly Date, string Summary);`
- `public sealed record CarHistoryView(int CarId, string CarName, IReadOnlyList<HistoryRow> Rows);`
- `public sealed class GetCarHistory(ScrutineerDbContext db)` with `Task<CarHistoryView?> Execute(string userId, int carId, CancellationToken ct = default)`.
  - Rows are newest date first. Within a date: uses and entries by `RecordedAtUtc` descending, then readings. The sort happens in memory.
  - Summaries:
    - Use: `"{Use type} at {Venue}, {intensity lowercased}"`, or without `at ...` when there's no venue.
    - Odometer: `"Odometer {Miles:N0}"`.
    - Maintenance: `"{Item name}: {done | checked, fine | replaced}"`.
- Edit queries each return null when not found or not owned:
  - `GetUseForEdit` returns `UseEditView(int Id, int CarId, int UseTypeId, DateOnly Date, string? Venue, Intensity Intensity, string? Notes, IReadOnlyList<UseTypeOption> UseTypes)`.
  - `GetReadingForEdit` returns `ReadingEditView(int Id, int CarId, DateOnly Date, int Miles)`.
  - `GetEntryForEdit` returns `EntryEditView(int Id, int CarId, string ItemName, ItemKind Kind, DateOnly Date, LogOutcome Outcome, int? Odometer, string? Notes, string? PartUsed)`.
- Commands each return `CommandResult<int>` carrying the car id:
  - `UpdateUse(db, clock)` takes `UpdateUseCommand(int Id, int UseTypeId, DateOnly Date, string? Venue, Intensity Intensity, string? Notes)`.
  - `DeleteUse(db)` takes the id.
  - `UpdateOdometerReading(db, clock, CheckOdometerReading check)` takes `UpdateReadingCommand(int Id, DateOnly Date, int Miles)`.
  - `DeleteOdometerReading(db)` takes the id.
  - `UpdateLogEntry(db, clock)` takes `UpdateEntryCommand(int Id, DateOnly Date, LogOutcome Outcome, int? Odometer, string? Notes, string? PartUsed)`.
  - `DeleteLogEntry(db)` takes the id.
  - The `Execute` signature is `(string userId, <command or int id>, CancellationToken ct = default)`.
- Updates use the same validation, keys and messages as `LogUse`, `RecordOdometer` and `TickServiceItem`. The odometer check passes `ignoreReadingId` = the reading being edited. Updates never change `RecordedAtUtc`.

- [ ] **Step 1: Write the failing tests**

```csharp
// GetCarHistoryTests
//   Mixes_uses_readings_and_entries_newest_first: a use 1 Jun (Snetterton, Typical), a reading 1 Jun (12,400),
//     a brake fluid Done 2 Jun -> rows [Maintenance "Brake fluid: done", Use "Track day at Snetterton, typical",
//     Odometer "Odometer 12,400"].
//   Another_users_car_is_null.
// UseEditTests
//   Changing_intensity_changes_wear: Heavy -> brake fluid wear PercentUsed goes from 33 to 50 (via GetItemDetail).
//   Delete_removes_the_use.
//   Another_users_use_is_not_found_for_get_update_and_delete.
// ReadingEditTests
//   Editing_checks_against_neighbours_not_itself: readings 10,000 (1 Mar), 12,000 (1 May); edit 1 May to 11,000
//     -> succeeds; edit 1 May to 9,000 -> Errors["Miles"] mentions 10,000.
//   Delete_removes_the_reading.
//   Another_users_reading_is_not_found.
// EntryEditTests
//   Changing_outcome_to_checked_on_a_service_item_is_refused: Errors["Outcome"].
//   Moving_a_done_date_earlier_counts_more_uses: brake fluid Done 1 May, track days 10 Apr and 20 Apr; move to 1 Apr
//     -> wear PercentUsed rises from 0 to 67.
//   Delete_entry_leaves_the_item_needing_a_starting_point (when it was the only entry).
//   Another_users_entry_is_not_found.
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~History"`
Expected: build fails, because the handlers are not defined.

- [ ] **Step 3: Implement and register**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~History"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Show a car's history and let owners correct or delete uses, readings and entries"
```

---

### Task 12: Pages, part 1: layout, home and checklist, add car and setup, log a use, odometer

**Files:**
- Delete: the template's `Components/Pages/Home.razor` (the garage index takes `/`)
- Modify: `src/Scrutineer.Web/Components/Layout/MainLayout.razor` (replace the template sidebar with a top bar: app name linking to `/`, "History" and "Account" links, sign out), `src/Scrutineer.Web/wwwroot/app.css`, `src/Scrutineer.Web/Components/Routes.razor` (keep the template's not-found page)
- Create in `src/Scrutineer.Web/Components/Garage/`: `_Imports.razor` (`@attribute [Authorize]`), `Index.razor` (`/`), `CarHome.razor` (`/cars/{CarId:int}`), `AddCarPage.razor` (`/cars/add`), `SetupPage.razor` (`/cars/{CarId:int}/setup`), `LogUsePage.razor` (`/cars/{CarId:int}/log`), `OdometerPage.razor` (`/cars/{CarId:int}/odometer`), `ChoiceButtons.razor` (radio group rendered as Bootstrap `btn-check` buttons)
- Create in `tests/Scrutineer.Web.Tests/Infrastructure/`: `ScrutineerAppFactory.cs`, `FormPost.cs`
- Test in `tests/Scrutineer.Web.Tests/Pages/`: `HomePageTests.cs`, `AddCarPageTests.cs`, `LogUsePageTests.cs`, `OdometerPageTests.cs`

**Page rules:**
- Every page uses static SSR forms: `<EditForm Model=... FormName="..." method="post">` with `[SupplyParameterFromForm]`, and `<AntiforgeryToken />` (EditForm adds it). Pages get the user from `ICurrentUser`.
- A null view or a `NotFound` result calls `NavigationManager.NotFound()` (404). A successful command redirects with `NavigationManager.NavigateTo`. Validation errors show beside their field, using the handler's error keys.
- `/` redirects to `/cars/add` when the user has no cars, otherwise to the first car from `ListCars`.
- `/cars/{id}` shows:
  - a header `"{CarName} · {ToDoCount} to do before next use"`, or `"{CarName} · nothing to do before next use"` when the count is 0
  - two large buttons, **Log a use** and **Odometer**
  - the checklist: Overdue lines marked `!` in red, Due lines amber, starting-point lines grey with a link to `/cars/{id}/setup`, Ok lines plain. Each line links to `/items/{ItemId}/tick` when Due or Overdue, otherwise to `/items/{ItemId}`.
  - a car switcher listing `OtherCars` when there are any
  - links to History (`/cars/{id}/history`) and Add an item (`/cars/{id}/items/add`)
- `/cars/add` has fields Name, Registration, Make, Model, Year. On success it goes to `/cars/{id}/setup`. It shows the line "Each item starts with typical values for a track car. You can change any of them later."
- `/cars/{id}/setup` has one date field per `SetupItem`, labelled "Last done" (Service) or "Last replaced" (Inspect and replace), with hint "Leave blank if you're not sure." It has **Save** and **Skip**, and both go to `/cars/{id}`.
- `/cars/{id}/log`:
  - type as `ChoiceButtons` with the last-used type preselected
  - date (today), venue (`<input list>` with a `<datalist>` of recent venues)
  - how hard as `ChoiceButtons` Light / Typical / Heavy with Typical preselected
  - odometer and notes (both optional)
  - one **Save**, which goes back to `/cars/{id}`
- `/cars/{id}/odometer` has miles and a date (today) and a **Save** that goes back to `/cars/{id}`.
- `app.css`: tap targets at least 48px tall, full-width primary buttons on narrow screens, status colours, and content max width 40rem.

**Test infrastructure (produces):**
- `public sealed class ScrutineerAppFactory : WebApplicationFactory<Program>` (add `public partial class Program;` to `Program.cs` if `Program` isn't visible):
  - Environment `Testing`.
  - Replaces `DbContextOptions<ScrutineerDbContext>` with SQLite on one open in-memory connection, calls `EnsureCreated()`, and seeds `UserA` and `UserB`.
  - Adds an authentication scheme `Test` that signs in the user named in the `X-Test-User` header, made `DefaultAuthenticateScheme`. The challenge stays Identity's cookie redirect.
  - Replaces `TimeProvider` with a `FakeTimeProvider` exposed as a property.
  - Exposes `ScrutineerDbContext NewContext()` for arranging and asserting.
- `HttpClient CreateClientFor(string? userId)` turns off auto-redirect.
- `static class FormPost` has `Task<HttpResponseMessage> PostAsync(HttpClient client, string url, string formName, IDictionary<string, string> fields)`. It GETs the page, reads `__RequestVerificationToken` from the HTML, and posts the fields plus `_handler` = formName and the token.

- [ ] **Step 1: Write the failing tests**

```csharp
// HomePageTests
//   Anonymous_visitors_are_sent_to_sign_in: GET /cars/1 with no user -> 302, Location contains "/Account/Login".
//   Another_users_car_is_404: UserB GETs UserA's /cars/{id} -> 404.
//   Root_sends_a_new_user_to_add_a_car: GET / -> 302 to /cars/add.
//   Car_home_lists_overdue_before_ok: (arrange as in GetChecklistTests) -> the HTML index of "Brake fluid"
//     is before the index of "Battery and kill switch", and the body contains "to do before next use".
// AddCarPageTests
//   Adding_a_car_goes_to_setup: post Name "Elise" -> 302 to /cars/{newId}/setup; the car has 11 items.
//   Blank_name_shows_the_message: post Name "" -> 200 and the body contains "Give the car a name."
// LogUsePageTests
//   Logging_a_track_day_returns_to_the_checklist: post UseTypeId 1, Date today, Venue "Snetterton", Intensity Typical
//     -> 302 to /cars/{id}; one UseRecord saved.
//   Last_used_type_is_preselected: after a Sprint, GET /cars/{id}/log -> the Sprint radio input is checked.
// OdometerPageTests
//   Lower_reading_shows_the_message: existing 12,000; post 11,000 -> 200 with "That's lower than the 12,000 miles".
```

The form field names posted in these tests are the page models' property names. Each page test reads the page's actual `FormName` from the markup it creates.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Pages"`
Expected: build fails or the tests fail with 404s, because the pages don't exist yet.

- [ ] **Step 3: Implement the layout, CSS and pages**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Pages"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add the home checklist, add-car and setup, log-a-use and odometer pages"
```

---

### Task 13: Pages, part 2: tick, item detail and editing, history and corrections

**Files:**
- Create in `src/Scrutineer.Web/Components/Garage/`:
  - `TickPage.razor` (`/items/{ItemId:int}/tick`)
  - `ItemDetailPage.razor` (`/items/{ItemId:int}`)
  - `EditItemPage.razor` (`/items/{ItemId:int}/edit`)
  - `AddItemPage.razor` (`/cars/{CarId:int}/items/add`)
  - `RemoveItemPage.razor` (`/items/{ItemId:int}/remove`)
  - `ItemLimitsFields.razor` (the shared "Lasts about" fields)
  - `HistoryPage.razor` (`/cars/{CarId:int}/history`)
  - `EditUsePage.razor` (`/uses/{Id:int}/edit`)
  - `EditReadingPage.razor` (`/readings/{Id:int}/edit`)
  - `EditEntryPage.razor` (`/entries/{Id:int}/edit`)
- Test in `tests/Scrutineer.Web.Tests/Pages/`: `TickPageTests.cs`, `ItemPagesTests.cs`, `HistoryPagesTests.cs`

**Page rules:**
- **Tick page:**
  - Service items show one **Done** choice, preselected. Inspect-and-replace items show **Checked, fine** and **Replaced**, with nothing preselected.
  - Then date (today) and optional odometer, notes and part used, with one **Save** that goes back to `/cars/{carId}`.
  - A "Details" link goes to `/items/{id}`.
- **Item detail:**
  - name and status
  - one row per limit: description, "(estimate)" when guide-only, and "{PercentUsed}% used" when set
  - **Tick**, **Edit how long it lasts** and **Remove** buttons
  - entries latest first, each linking to `/entries/{id}/edit`
- **Edit and Add item:**
  - Name and Kind (two choice buttons: "Service" and "Inspect and replace").
  - The fields read: "Lasts about [ ] track days [ ] sprints [ ] hillclimbs [ ] test days (blank = worked out from track days)", "or [ ] road miles", "a rough guide only (never makes it due)" checkbox, "or every [ ] outings" (with optional type checkboxes), "or [ ] [days|months|years]".
  - The form-level error (key `""`) shows above the fields.
  - On success, Edit goes to `/items/{id}` and Add goes to `/cars/{carId}`.
- **Remove item:** a confirm page: "Remove {name} and its {n} log entries? This can't be undone." It has **Remove** (post) and **Cancel** (link back) and goes to `/cars/{carId}` afterwards.
- **History:** rows grouped by date, newest first. Each row links to its edit page by `Kind`.
- **Edit pages (use, reading, entry):**
  - the same fields as their create forms, plus a **Delete** button
  - **Delete** goes to `?delete=1` on the same URL, which renders "Delete this {use|reading|entry}? This can't be undone." with **Yes, delete** (post) and **Cancel**
  - after save or delete, go to `/cars/{carId}/history`

- [ ] **Step 1: Write the failing tests**

```csharp
// TickPageTests
//   Inspect_item_offers_checked_and_replaced: GET /items/{frontPads}/tick -> body contains "Checked, fine" and "Replaced",
//     and does not contain the Done choice.
//   Ticking_returns_to_the_checklist_and_clears_the_item: post Checked for due front pads -> 302 to /cars/{id};
//     GET /cars/{id} no longer shows "check after".
//   Another_users_item_is_404.
// ItemPagesTests
//   Edit_with_everything_blank_shows_the_form_message: post an empty form
//     -> 200 with "Say how long this item lasts: outings, road miles or time."
//   Edit_with_zero_shows_the_field_message_not_an_error_page: TimeAmount 0 -> 200 (not 500) with the TimeAmount message.
//   Remove_asks_before_deleting: GET /items/{id}/remove -> body contains "This can't be undone."; the item still exists.
//   Detail_shows_percentage_used: brake fluid after 1 track day -> body contains "33% used".
// HistoryPagesTests
//   Delete_needs_confirmation: GET /uses/{id}/edit?delete=1 -> body contains "Delete this use?"; the use still exists;
//     post the confirm form -> 302 to /cars/{carId}/history and the use is gone.
//   Another_users_use_edit_page_is_404.
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Pages"`
Expected: the new tests fail with 404s.

- [ ] **Step 3: Implement the pages**

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter "FullyQualifiedName~Pages"`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add tick, item detail and edit, and history correction pages"
```

---

### Task 14: Sign-in protection, closed registration, and the README

**Files:**
- Modify: `src/Scrutineer.Web/Program.cs`
- Create: `src/Scrutineer.Web/Features/Shared/SignInRateLimit.cs`, `README.md`
- Test: `tests/Scrutineer.Web.Tests/Pages/AccountProtectionTests.cs`

**Interfaces (produces):**
- `public static class SignInRateLimit { public static IServiceCollection AddSignInRateLimit(this IServiceCollection services); }` sets a global limiter that limits only `POST /Account/Login`. It is a fixed window of 10 per minute, partitioned by remote IP address (`"unknown"` when absent), with rejection status 429. Every other request gets `RateLimitPartition.GetNoLimiter`. `Program.cs` calls it and `app.UseRateLimiter()` after routing. The policy is copied from MaintainMyAuto's DVSA policy, adapted from per user to per address.

- [ ] **Step 1: Write the failing tests**

```csharp
// AccountProtectionTests
//   Eleventh_sign_in_post_in_a_minute_is_refused: 10 posts to /Account/Login (wrong password) are not 429; the 11th is 429.
//   Registration_is_closed_by_default: GET /Account/Register -> body contains "Registration is closed.";
//     posting the register form creates no user.
//   Five_wrong_passwords_lock_the_account: seed a user with a known password; 5 wrong posts, then the right password
//     -> still not signed in (the response doesn't set the Identity cookie), and the user's LockoutEnd is in the future.
```

Each test creates its own `ScrutineerAppFactory`, so the rate-limit window and lockout counts don't leak between tests. Seed the lockout test's user with `UserManager.CreateAsync` (lockout enabled). The factory runs in the `Testing` environment, where registration is closed unless a test turns it on. Lockout uses Identity's defaults (5 attempts, 5 minutes). These tests sign in through the real cookie scheme, not the `Test` header.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/Scrutineer.Web.Tests --filter AccountProtectionTests`
Expected: the rate-limit test fails (no 429). The registration and lockout tests pass if Task 2 did its part; if they fail, fix Task 2's wiring here.

- [ ] **Step 3: Implement the rate limit**

- [ ] **Step 4: Write `README.md`**

Write it in plain prose with one command per block. It covers:
- what Scrutineer is (one line, from the spec's intent)
- that local development uses SQL Server LocalDB, and that production reads `ConnectionStrings__Scrutineer` from App Service configuration
- `dotnet ef database update --project src/Scrutineer.Web`
- `dotnet run --project src/Scrutineer.Web`
- `dotnet test Scrutineer.slnx`
- `Scrutineer:Registration:Open` (closed by default; open it to create the owner's account, then close it)
- where the spec and plans live

- [ ] **Step 5: Run the whole suite and the migration check**

Run: `dotnet test Scrutineer.slnx && dotnet ef migrations has-pending-model-changes --project src/Scrutineer.Web`
Expected: all tests pass, 0 build warnings, no pending model changes.

- [ ] **Step 6: Commit**

```bash
git add -A
git commit -m "Rate-limit sign-in, keep registration closed by default, and add the README"
```

- [ ] **Step 7: Owner's manual check (after the plan, on a real phone)**

Apply the migration to LocalDB (`dotnet ef database update --project src/Scrutineer.Web`), open registration in `appsettings.Development.json`, and run the app on the local network (`dotnet run --project src/Scrutineer.Web --urls http://0.0.0.0:5000`). Then, from a phone:
1. Register.
2. Add the Elise and set a few "last done" dates.
3. Log a track day.
4. Tick the front pads "Checked, fine".
5. Confirm they leave the to-do count.

Close registration again afterwards.
