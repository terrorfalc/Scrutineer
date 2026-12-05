# Scrutineer Domain (Due Calculation) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Create the new Scrutineer repo and its pure domain library that works out, for one service item on one car, whether it is OK, due before next use, overdue, or needs a starting point.

**Architecture:** A .NET 10 class library (`Scrutineer.Domain`) with no EF/ASP.NET references, plus an NUnit test project. Inputs are plain records (uses, odometer readings, log entries, limits); one evaluator per kind of limit (wear, outings, time) is dispatched by `ServiceItemEvaluator`, which takes the worst status of the non-guide limits. Nothing is stored; everything is worked out from the raw records on each call.

**Tech Stack:** .NET 10 SDK, C#, NUnit 4 (`dotnet new nunit`), constraint-model asserts (`Assert.That`).

**Spec:** `docs/superpowers/specs/2026-11-30-track-car-maintenance-design.md` (sections 5.1–5.4 drive this plan, and the numbers behind 5.5; the display wording and rounding in 5.5, the 5.6 template defaults, the section 6 screens and the section 7 web/hosting belong to later plans).

**Reuse:** no MaintainMyAuto code is copied in this plan. Only its due-calculation shape carries over (one evaluator per kind of limit, item status = worst limit); the model changed too much for the code or tests to transfer. The spec's "Reused from MaintainMyAuto" table lists what later plans copy.

**Plan sequence:** 1) this plan — repo + domain. 2) Web app core: Identity, cars, template seed, log a use, odometer, checklist, tick, history. 3) Photos, email, DVSA reg lookup, hosting/CI.

## Global Constraints

- New repo at `C:\Users\jboth\source\repos\terrorfalc\Scrutineer`; MaintainMyAuto is not modified apart from where this plan and the spec live today.
- `Scrutineer.Domain` references no EF Core, ASP.NET or other infrastructure packages.
- Tests use NUnit 4 with constraint-model asserts (`Assert.That(actual, Is.EqualTo(expected))`), not the classic `Assert.AreEqual`.
- Dates are `DateOnly`; wear amounts are `decimal`; mileages are `int`.
- Wear comparisons (remaining vs 0, remaining vs one typical outing) round both sides to 6 decimal places first, so lives like 3 track days (thirds) hit their limits exactly.
- A use on the same date as a log entry counts as after that entry (uses with `Date >= baseline.Date` count).
- Owner's code style: single responsibility; class names one verb + one noun, no Manager/Helper/Processor; flag any constructor needing more than ~3 dependencies.
- Seeded use type ids: Track day = 1, Sprint = 2, Hillclimb = 3, Test day = 4. Track-day equivalents: 1, 0.3, 0.3, 1. Intensity multipliers: Light 0.5, Typical 1, Heavy 1.5. Due-soon window for time limits: 14 days.

## Review Focus

1. **Exact-limit boundary with thirds:** a 3-track-day life is OK after 2 days, Due after 3, Overdue after 4 — never Overdue after 3 because of decimal rounding. Test in Task 6.
2. **Odometer going backwards** (baseline entry reading above the current reading, e.g. a typo or replaced clocks): road miles are 0, not negative. Test in Task 4.
3. **A use on the same day as the service** counts after it, and a use the day before doesn't. Tests in Tasks 6 and 7.
4. **An item whose only limits are guide-only** (or whose guide-only wear is overdue) is OK, not Overdue or Needs a starting point. Test in Task 9.
5. **Month-end time limits:** 1 month after 31 Jan is 28 Feb. Test in Task 8.

---

### Task 1: New repo, solution and projects

**Files:**
- Create: `Scrutineer/.gitignore`, `Scrutineer/Scrutineer.slnx`, `Scrutineer/src/Scrutineer.Domain/Scrutineer.Domain.csproj`, `Scrutineer/tests/Scrutineer.Domain.Tests/Scrutineer.Domain.Tests.csproj`, `Scrutineer/global.json`
- Copy in: `Scrutineer/docs/superpowers/specs/2026-11-30-track-car-maintenance-design.md`, `Scrutineer/docs/superpowers/plans/2026-12-05-scrutineer-domain.md` (from MaintainMyAuto `docs/superpowers/`)

**Interfaces:**
- Produces: projects `Scrutineer.Domain` (root namespace `Scrutineer.Domain`) and `Scrutineer.Domain.Tests` (references the domain project).

- [ ] **Step 1: Create the folder, git repo and projects**

```bash
mkdir /c/Users/jboth/source/repos/terrorfalc/Scrutineer && cd /c/Users/jboth/source/repos/terrorfalc/Scrutineer
git init -b main
dotnet new gitignore
dotnet new globaljson --sdk-version 10.0.100 --roll-forward latestFeature
dotnet new sln -n Scrutineer
dotnet new classlib -n Scrutineer.Domain -o src/Scrutineer.Domain -f net10.0
dotnet new nunit -n Scrutineer.Domain.Tests -o tests/Scrutineer.Domain.Tests -f net10.0
dotnet sln add src/Scrutineer.Domain tests/Scrutineer.Domain.Tests
dotnet add tests/Scrutineer.Domain.Tests reference src/Scrutineer.Domain
```

Delete the template's `Class1.cs` and `UnitTest1.cs`. Enable `<Nullable>enable</Nullable>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in both csproj files.

- [ ] **Step 2: Copy the spec and this plan into `docs/superpowers/`** (same relative paths as in MaintainMyAuto).

- [ ] **Step 3: Verify it builds and the empty test run passes**

Run: `dotnet test`
Expected: build succeeds, "No test is available" or 0 tests, exit code 0.

- [ ] **Step 4: Commit**

```bash
git add -A
git commit -m "Create Scrutineer solution with domain and test projects, add design and plan"
```

---

### Task 2: Usage records, intensity and life per use type

**Files:**
- Create: `src/Scrutineer.Domain/Usage/Intensity.cs`, `Usage/IntensityScale.cs`, `Usage/UseType.cs`, `Usage/UseTypeIds.cs`, `Usage/Use.cs`, `Usage/OdometerReading.cs`
- Create: `src/Scrutineer.Domain/Items/ItemKind.cs`, `Items/LogOutcome.cs`, `Items/LogEntry.cs`, `Items/ServiceItem.cs`
- Create: `src/Scrutineer.Domain/Limits/Limit.cs` (holds `Limit`, `WearLimit`, `OutingsLimit`, `TimeLimit`, `TimeUnit`)
- Create: `src/Scrutineer.Domain/Wear/UseTypeLifeResolver.cs`
- Test: `tests/Scrutineer.Domain.Tests/TestData.cs`, `tests/Scrutineer.Domain.Tests/Wear/UseTypeLifeResolverTests.cs`, `tests/Scrutineer.Domain.Tests/Usage/IntensityScaleTests.cs`

**Interfaces:**
- Produces:
  - `public enum Intensity { Light, Typical, Heavy }`
  - `public sealed record IntensityScale(decimal Light, decimal Typical, decimal Heavy)` with `public static IntensityScale Default { get; }` = (0.5, 1, 1.5) and `public decimal MultiplierFor(Intensity intensity)`
  - `public sealed record UseType(int Id, string Name, decimal TrackDayEquivalent)`
  - `public static class UseTypeIds { public const int TrackDay = 1, Sprint = 2, Hillclimb = 3, TestDay = 4; }`
  - `public sealed record Use(DateOnly Date, int UseTypeId, Intensity Intensity)`
  - `public sealed record OdometerReading(DateOnly Date, int Miles)`
  - `public enum ItemKind { Service, InspectAndReplace }`
  - `public enum LogOutcome { Done, Checked, Replaced }`
  - `public sealed record LogEntry(DateOnly Date, LogOutcome Outcome, int? Odometer = null)`
  - `public sealed record ServiceItem(ItemKind Kind, IReadOnlyList<Limit> Limits, IReadOnlyList<LogEntry> Entries)`
  - `public abstract record Limit(bool GuideOnly)`
  - `public sealed record WearLimit(IReadOnlyDictionary<int, decimal> LifeByUseType, int? RoadMilesLife = null, bool GuideOnly = false) : Limit(GuideOnly)`
  - `public sealed record OutingsLimit(int Count, IReadOnlySet<int>? UseTypeIds = null, bool GuideOnly = false) : Limit(GuideOnly)`
  - `public enum TimeUnit { Days, Months, Years }`
  - `public sealed record TimeLimit(TimeUnit Unit, int Amount, bool GuideOnly = false) : Limit(GuideOnly)`
  - `public sealed class UseTypeLifeResolver { public decimal? LifeFor(WearLimit limit, int useTypeId, IReadOnlyDictionary<int, UseType> useTypes); }`
  - Test helper `TestData.UseTypes` (`IReadOnlyDictionary<int, UseType>` with the four seeded types and equivalents 1, 0.3, 0.3, 1) and `TestData.D(int year, int month, int day)` returning `DateOnly`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class IntensityScaleTests
{
    [TestCase(Intensity.Light, 0.5)]
    [TestCase(Intensity.Typical, 1.0)]
    [TestCase(Intensity.Heavy, 1.5)]
    public void Default_scale_has_the_placeholder_multipliers(Intensity intensity, double expected)
        => Assert.That(IntensityScale.Default.MultiplierFor(intensity), Is.EqualTo((decimal)expected));
}

public class UseTypeLifeResolverTests
{
    private readonly UseTypeLifeResolver _sut = new();

    [Test]
    public void Uses_the_items_own_life_for_the_type()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3, [UseTypeIds.Sprint] = 10 });
        Assert.That(_sut.LifeFor(limit, UseTypeIds.Sprint, TestData.UseTypes), Is.EqualTo(10m));
    }

    [Test]
    public void Falls_back_to_track_day_life_divided_by_the_types_equivalent()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 });
        Assert.That(_sut.LifeFor(limit, UseTypeIds.Sprint, TestData.UseTypes), Is.EqualTo(10m));
    }

    [Test]
    public void Returns_null_when_neither_the_type_nor_track_day_has_a_life()
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.Sprint] = 10 });
        Assert.That(_sut.LifeFor(limit, UseTypeIds.Hillclimb, TestData.UseTypes), Is.Null);
        Assert.That(_sut.LifeFor(limit, UseTypeIds.TrackDay, TestData.UseTypes), Is.Null);
    }
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test`
Expected: build fails — `IntensityScale`, `WearLimit`, `UseTypeLifeResolver` not defined.

- [ ] **Step 3: Create the records and enums listed under Interfaces, and implement `UseTypeLifeResolver.LifeFor`**

`LifeFor`: the item's own entry for the type if present; otherwise the item's Track day life ÷ `useTypes[useTypeId].TrackDayEquivalent`; otherwise null.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test`
Expected: PASS (6 test cases).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add usage, item and limit records with life-per-use-type lookup"
```

---

### Task 3: Baseline selection (which log entry resets a limit)

**Files:**
- Create: `src/Scrutineer.Domain/Baselines/BaselineSelector.cs`
- Test: `tests/Scrutineer.Domain.Tests/Baselines/BaselineSelectorTests.cs`

**Interfaces:**
- Consumes: `ItemKind`, `Limit` subtypes, `LogEntry`, `LogOutcome` (Task 2).
- Produces: `public sealed class BaselineSelector { public LogEntry? Select(ItemKind kind, Limit limit, IReadOnlyList<LogEntry> entries); }`

- [ ] **Step 1: Write the failing tests**

```csharp
public class BaselineSelectorTests
{
    private readonly BaselineSelector _sut = new();
    private static readonly LogEntry ReplacedMar = new(TestData.D(2027, 3, 1), LogOutcome.Replaced);
    private static readonly LogEntry CheckedMay = new(TestData.D(2027, 5, 1), LogOutcome.Checked);
    private static readonly WearLimit Wear = new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 4 });

    [Test]
    public void Service_item_uses_the_latest_entry_for_any_limit()
    {
        var entries = new[] { new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done), new LogEntry(TestData.D(2027, 5, 1), LogOutcome.Done) };
        Assert.That(_sut.Select(ItemKind.Service, new TimeLimit(TimeUnit.Months, 12), entries)!.Date, Is.EqualTo(TestData.D(2027, 5, 1)));
    }

    [Test]
    public void Checked_resets_the_inspection_limit()
        => Assert.That(_sut.Select(ItemKind.InspectAndReplace, new OutingsLimit(1), new[] { ReplacedMar, CheckedMay }), Is.EqualTo(CheckedMay));

    [Test]
    public void Only_replaced_resets_wear_and_time_on_inspect_items()
    {
        var entries = new[] { ReplacedMar, CheckedMay };
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, Wear, entries), Is.EqualTo(ReplacedMar));
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, new TimeLimit(TimeUnit.Years, 5), entries), Is.EqualTo(ReplacedMar));
    }

    [Test]
    public void Returns_null_when_no_entry_resets_the_limit()
    {
        Assert.That(_sut.Select(ItemKind.Service, Wear, Array.Empty<LogEntry>()), Is.Null);
        Assert.That(_sut.Select(ItemKind.InspectAndReplace, Wear, new[] { CheckedMay }), Is.Null);
    }
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter BaselineSelectorTests`
Expected: build fails — `BaselineSelector` not defined.

- [ ] **Step 3: Implement `BaselineSelector.Select`**

Filter entries that reset the limit (Service: all; InspectAndReplace: `Replaced` always, `Checked` only for `OutingsLimit`), then take the latest by `Date`; null if none.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test --filter BaselineSelectorTests`
Expected: PASS (4 tests).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add baseline selection with inspect-and-replace reset rules"
```

---

### Task 4: Road miles since the baseline

**Files:**
- Create: `src/Scrutineer.Domain/Baselines/RoadMilesCalculator.cs`
- Test: `tests/Scrutineer.Domain.Tests/Baselines/RoadMilesCalculatorTests.cs`

**Interfaces:**
- Consumes: `LogEntry`, `OdometerReading` (Task 2).
- Produces: `public sealed class RoadMilesCalculator { public int Calculate(LogEntry baseline, IReadOnlyList<OdometerReading> readings); }`

- [ ] **Step 1: Write the failing tests**

```csharp
public class RoadMilesCalculatorTests
{
    private readonly RoadMilesCalculator _sut = new();
    private static OdometerReading R(int m, int d, int miles) => new(TestData.D(2027, m, d), miles);

    [Test]
    public void Uses_the_entrys_own_odometer()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done, 10_000), new[] { R(6, 1, 10_500) }), Is.EqualTo(500));

    [Test]
    public void Otherwise_uses_the_latest_reading_on_or_before_the_entry()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done),
            new[] { R(2, 1, 9_000), R(3, 1, 9_200), R(6, 1, 10_000) }), Is.EqualTo(800));

    [Test]
    public void Otherwise_uses_the_first_reading_after_the_entry()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done),
            new[] { R(4, 1, 9_500), R(6, 1, 10_000) }), Is.EqualTo(500));

    [Test]
    public void No_readings_means_no_road_miles()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done), Array.Empty<OdometerReading>()), Is.EqualTo(0));

    [Test]
    public void Never_negative_when_the_baseline_reading_is_above_the_current_one()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done, 12_000), new[] { R(6, 1, 11_000) }), Is.EqualTo(0));

    [Test]
    public void Current_reading_is_the_highest_on_the_latest_date()
        => Assert.That(_sut.Calculate(new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Done, 9_000),
            new[] { R(6, 1, 10_000), R(6, 1, 10_100) }), Is.EqualTo(1_100));
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter RoadMilesCalculatorTests`
Expected: build fails — `RoadMilesCalculator` not defined.

- [ ] **Step 3: Implement `RoadMilesCalculator.Calculate`**

Baseline odometer = `baseline.Odometer` ?? latest reading with `Date <= baseline.Date` (ties: highest) ?? earliest reading with `Date > baseline.Date` (ties: lowest). Current = latest reading by date (ties: highest). Return `Math.Max(0, current - baselineOdometer)`, or 0 if either is missing.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test --filter RoadMilesCalculatorTests`
Expected: PASS (6 tests).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add road miles since baseline from odometer readings"
```

---

### Task 5: Wear share and the typical outing

**Files:**
- Create: `src/Scrutineer.Domain/Due/DueContext.cs`, `src/Scrutineer.Domain/Wear/WearShare.cs`, `src/Scrutineer.Domain/Wear/WearShareCalculator.cs`, `src/Scrutineer.Domain/Due/TypicalUseTypeSelector.cs`
- Test: `tests/Scrutineer.Domain.Tests/Wear/WearShareCalculatorTests.cs`, `tests/Scrutineer.Domain.Tests/Due/TypicalUseTypeSelectorTests.cs`

**Interfaces:**
- Consumes: `WearLimit`, `Use`, `UseType`, `IntensityScale`, `UseTypeLifeResolver` (Task 2).
- Produces:
  - `public sealed record DueContext(DateOnly Today, IReadOnlyDictionary<int, UseType> UseTypes, IntensityScale Intensity, int TypicalUseTypeId, int DueSoonDays = 14)`
  - `public sealed record WearShare(decimal Used, decimal? TypicalOutingShare)`
  - `public sealed class WearShareCalculator(UseTypeLifeResolver lifeResolver) { public WearShare Calculate(WearLimit limit, IReadOnlyList<Use> usesSinceBaseline, int roadMilesSinceBaseline, DueContext context); }`
  - `public sealed class TypicalUseTypeSelector { public int Select(IReadOnlyList<Use> uses, DateOnly today); }`
  - Test helper `TestData.Context(DateOnly today, int typical = UseTypeIds.TrackDay)` → `DueContext` with `TestData.UseTypes` and `IntensityScale.Default`.

- [ ] **Step 1: Write the failing tests**

```csharp
public class WearShareCalculatorTests
{
    private readonly WearShareCalculator _sut = new(new UseTypeLifeResolver());
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static Use U(int type, Intensity i = Intensity.Typical) => new(TestData.D(2027, 5, 1), type, i);
    private static WearLimit Life(params (int type, decimal life)[] lives) => new(lives.ToDictionary(x => x.type, x => x.life));

    [Test]
    public void Mixed_use_adds_up()
    {
        var uses = Enumerable.Repeat(U(UseTypeIds.TrackDay), 3).Concat(Enumerable.Repeat(U(UseTypeIds.Sprint), 10)).ToList();
        var used = _sut.Calculate(Life((UseTypeIds.TrackDay, 4), (UseTypeIds.Sprint, 12)), uses, 0, Ctx).Used;
        Assert.That(Math.Round(used, 6), Is.EqualTo(1.583333m));
    }
    [TestCase(Intensity.Light, 0.125)]
    [TestCase(Intensity.Heavy, 0.375)]
    public void Intensity_scales_the_share(Intensity intensity, double expected)
        => Assert.That(_sut.Calculate(Life((UseTypeIds.TrackDay, 4)), new[] { U(UseTypeIds.TrackDay, intensity) }, 0, Ctx).Used, Is.EqualTo((decimal)expected));

    [Test]
    public void Road_miles_use_up_their_share_only_when_a_road_life_is_set()
    {
        Assert.That(_sut.Calculate(new WearLimit(new Dictionary<int, decimal>(), 6_000), Array.Empty<Use>(), 3_000, Ctx).Used, Is.EqualTo(0.5m));
        Assert.That(_sut.Calculate(Life((UseTypeIds.TrackDay, 3)), Array.Empty<Use>(), 3_000, Ctx).Used, Is.EqualTo(0m));
    }

    [Test]
    public void Sprint_falls_back_to_track_day_life_via_its_equivalent()
        => Assert.That(Math.Round(_sut.Calculate(Life((UseTypeIds.TrackDay, 3)), new[] { U(UseTypeIds.Sprint) }, 0, Ctx).Used, 6), Is.EqualTo(0.1m));

    [Test]
    public void A_type_with_no_life_does_not_wear_the_item()
        => Assert.That(_sut.Calculate(Life((UseTypeIds.Sprint, 10)), new[] { U(UseTypeIds.TrackDay) }, 0, Ctx).Used, Is.EqualTo(0m));

    [Test]
    public void Typical_outing_share_is_one_typical_outing_of_the_typical_type_or_null()
    {
        Assert.That(Math.Round(_sut.Calculate(Life((UseTypeIds.TrackDay, 3)), Array.Empty<Use>(), 0, Ctx).TypicalOutingShare!.Value, 6), Is.EqualTo(0.333333m));
        Assert.That(_sut.Calculate(Life((UseTypeIds.Sprint, 10)), Array.Empty<Use>(), 0, Ctx).TypicalOutingShare, Is.Null);
    }
}

public class TypicalUseTypeSelectorTests
{
    private readonly TypicalUseTypeSelector _sut = new();
    private static readonly DateOnly Today = TestData.D(2027, 6, 1);
    private static Use U(int y, int m, int type) => new(TestData.D(y, m, 1), type, Intensity.Typical);

    [Test] public void Defaults_to_track_day() => Assert.That(_sut.Select(Array.Empty<Use>(), Today), Is.EqualTo(UseTypeIds.TrackDay));

    [Test] public void Picks_the_most_logged_type_in_the_last_12_months()
        => Assert.That(_sut.Select(new[] { U(2027, 2, 2), U(2027, 3, 2), U(2027, 4, 1) }, Today), Is.EqualTo(UseTypeIds.Sprint));

    [Test] public void Ignores_uses_older_than_12_months()
        => Assert.That(_sut.Select(new[] { U(2026, 5, 2), U(2026, 5, 2), U(2026, 5, 2), U(2027, 4, 1) }, Today), Is.EqualTo(UseTypeIds.TrackDay));

    [Test] public void Breaks_ties_by_the_most_recent_use()
        => Assert.That(_sut.Select(new[] { U(2027, 3, 1), U(2027, 5, 2) }, Today), Is.EqualTo(UseTypeIds.Sprint));
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter "WearShareCalculatorTests|TypicalUseTypeSelectorTests"`
Expected: build fails — types not defined.

- [ ] **Step 3: Implement both classes**

`Calculate`: `Used` = Σ over uses of `multiplier / life` (skip uses whose life is null) + `road / RoadMilesLife` when `RoadMilesLife` is set. `TypicalOutingShare` = `IntensityScale.Typical / LifeFor(limit, context.TypicalUseTypeId)`, null when that life is null.
`Select`: uses with `Date > today.AddMonths(-12)`, group by type, highest count; ties go to the type with the latest use; Track day when there are none.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test --filter "WearShareCalculatorTests|TypicalUseTypeSelectorTests"`
Expected: PASS (11 test cases).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add wear share calculation and typical outing selection"
```

---

### Task 6: Wear limit status

**Files:**
- Create: `src/Scrutineer.Domain/Due/DueStatus.cs`, `Due/CarUsage.cs`, `Due/LimitResult.cs`, `Limits/ILimitEvaluator.cs`, `Limits/WearLimitEvaluator.cs`
- Test: `tests/Scrutineer.Domain.Tests/Limits/WearLimitEvaluatorTests.cs`

**Interfaces:**
- Consumes: `WearShareCalculator`, `DueContext` (Task 5); `RoadMilesCalculator` (Task 4).
- Produces:
  - `public enum DueStatus { Ok = 0, NeedsStartingPoint = 1, Due = 2, Overdue = 3 }` (higher = worse)
  - `public sealed record CarUsage(IReadOnlyList<Use> Uses, IReadOnlyList<OdometerReading> Readings)`
  - `public sealed record LimitResult(Limit Limit, DueStatus Status, decimal? WearUsed = null, decimal? TypicalOutingsLeft = null, int? OutingsLeft = null, DateOnly? DueDate = null)`
  - `public interface ILimitEvaluator { bool Handles(Limit limit); LimitResult Evaluate(Limit limit, LogEntry baseline, CarUsage usage, DueContext context); }`
  - `public sealed class WearLimitEvaluator(WearShareCalculator wearShare, RoadMilesCalculator roadMiles) : ILimitEvaluator`

- [ ] **Step 1: Write the failing tests**

```csharp
public class WearLimitEvaluatorTests
{
    private readonly WearLimitEvaluator _sut = new(new WearShareCalculator(new UseTypeLifeResolver()), new RoadMilesCalculator());
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static readonly LogEntry Baseline = new(TestData.D(2027, 1, 1), LogOutcome.Done, 10_000);
    private static readonly WearLimit ThreeTrackDays = new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 });
    private static CarUsage Days(int n, int type = UseTypeIds.TrackDay, params OdometerReading[] readings)
        => new(Enumerable.Range(1, n).Select(i => new Use(TestData.D(2027, 2, i), type, Intensity.Typical)).ToList(), readings);
    [TestCase(2, DueStatus.Ok)]
    [TestCase(3, DueStatus.Due)]
    [TestCase(4, DueStatus.Overdue)]
    public void Three_track_day_life_hits_its_limit_exactly(int trackDays, DueStatus expected)
        => Assert.That(_sut.Evaluate(ThreeTrackDays, Baseline, Days(trackDays), Ctx).Status, Is.EqualTo(expected));

    [Test]
    public void Reports_used_share_and_typical_outings_left()
    {
        var result = _sut.Evaluate(ThreeTrackDays, Baseline, Days(1), Ctx);
        Assert.That(Math.Round(result.WearUsed!.Value, 6), Is.EqualTo(0.333333m));
        Assert.That(Math.Round(result.TypicalOutingsLeft!.Value, 6), Is.EqualTo(2m));
    }

    [Test]
    public void Same_day_use_counts_and_earlier_use_does_not()
    {
        var usage = new CarUsage(new[]
        {
            new Use(TestData.D(2026, 12, 31), UseTypeIds.TrackDay, Intensity.Typical),
            new Use(TestData.D(2027, 1, 1), UseTypeIds.TrackDay, Intensity.Typical),
            new Use(TestData.D(2027, 2, 1), UseTypeIds.TrackDay, Intensity.Typical),
        }, Array.Empty<OdometerReading>());
        Assert.That(Math.Round(_sut.Evaluate(ThreeTrackDays, Baseline, usage, Ctx).WearUsed!.Value, 6), Is.EqualTo(0.666667m));
    }
    [TestCase(16_000, DueStatus.Due)]
    [TestCase(16_500, DueStatus.Overdue)]
    public void Road_miles_count_towards_wear(int current, DueStatus expected)
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 }, 6_000);
        Assert.That(_sut.Evaluate(limit, Baseline, Days(0, UseTypeIds.TrackDay, new OdometerReading(TestData.D(2027, 5, 1), current)), Ctx).Status, Is.EqualTo(expected));
    }
    [TestCase(9, DueStatus.Ok)]
    [TestCase(10, DueStatus.Due)]
    public void When_the_typical_type_does_not_wear_the_item_it_is_due_at_zero_remaining(int sprints, DueStatus expected)
    {
        var limit = new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.Sprint] = 10 });
        Assert.That(_sut.Evaluate(limit, Baseline, Days(sprints, UseTypeIds.Sprint), Ctx).Status, Is.EqualTo(expected));
    }
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter WearLimitEvaluatorTests`
Expected: build fails — `WearLimitEvaluator` not defined.

- [ ] **Step 3: Implement `WearLimitEvaluator`**

Uses since baseline = `Date >= baseline.Date`. `remaining = 1 - Used`. With both sides rounded to 6 dp: Overdue if `remaining < 0`; Due if `remaining < TypicalOutingShare` (or `remaining <= 0` when `TypicalOutingShare` is null); else Ok. `WearUsed = Used`; `TypicalOutingsLeft = remaining / TypicalOutingShare` (null when the share is null). `Handles` = `limit is WearLimit`.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test --filter WearLimitEvaluatorTests`
Expected: PASS (9 test cases).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add wear limit status with due-before-next-use threshold"
```

---

### Task 7: Outings limit status

**Files:**
- Create: `src/Scrutineer.Domain/Limits/OutingsLimitEvaluator.cs`
- Test: `tests/Scrutineer.Domain.Tests/Limits/OutingsLimitEvaluatorTests.cs`

**Interfaces:**
- Consumes: `ILimitEvaluator`, `LimitResult`, `CarUsage`, `DueStatus` (Task 6).
- Produces: `public sealed class OutingsLimitEvaluator : ILimitEvaluator`

- [ ] **Step 1: Write the failing tests**

```csharp
public class OutingsLimitEvaluatorTests
{
    private readonly OutingsLimitEvaluator _sut = new();
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static readonly LogEntry Baseline = new(TestData.D(2027, 3, 1), LogOutcome.Checked);
    private static CarUsage Uses(params (int m, int d, int type)[] uses)
        => new(uses.Select(u => new Use(TestData.D(2027, u.m, u.d), u.type, Intensity.Typical)).ToList(), Array.Empty<OdometerReading>());
    [TestCase(0, DueStatus.Ok, 1)]
    [TestCase(1, DueStatus.Due, 0)]
    [TestCase(2, DueStatus.Overdue, 0)]
    public void Every_outing_check(int outings, DueStatus expected, int left)
    {
        var usage = Uses(Enumerable.Range(1, outings).Select(i => (4, i, UseTypeIds.TrackDay)).ToArray());
        var result = _sut.Evaluate(new OutingsLimit(1), Baseline, usage, Ctx);
        Assert.That(result.Status, Is.EqualTo(expected));
        Assert.That(result.OutingsLeft, Is.EqualTo(left));
    }

    [Test]
    public void Type_filter_ignores_other_types()
        => Assert.That(_sut.Evaluate(new OutingsLimit(1, new HashSet<int> { UseTypeIds.Sprint }), Baseline,
            Uses((4, 1, UseTypeIds.TrackDay), (4, 2, UseTypeIds.TrackDay)), Ctx).Status, Is.EqualTo(DueStatus.Ok));

    [Test]
    public void Same_day_outing_counts_earlier_does_not()
        => Assert.That(_sut.Evaluate(new OutingsLimit(1), Baseline,
            Uses((2, 28, UseTypeIds.TrackDay), (3, 1, UseTypeIds.TrackDay)), Ctx).Status, Is.EqualTo(DueStatus.Due));
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter OutingsLimitEvaluatorTests`
Expected: build fails — `OutingsLimitEvaluator` not defined.

- [ ] **Step 3: Implement `OutingsLimitEvaluator`**

Count uses with `Date >= baseline.Date` whose type is in `UseTypeIds` (all types when null). Overdue if count > `Count`; Due if count >= `Count`; else Ok. `OutingsLeft = Math.Max(0, Count - count)`. `Handles` = `limit is OutingsLimit`.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test --filter OutingsLimitEvaluatorTests`
Expected: PASS (5 test cases).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add outings limit status for per-outing checks"
```

---

### Task 8: Time limit status

**Files:**
- Create: `src/Scrutineer.Domain/Limits/TimeLimitEvaluator.cs`
- Test: `tests/Scrutineer.Domain.Tests/Limits/TimeLimitEvaluatorTests.cs`

**Interfaces:**
- Consumes: `ILimitEvaluator`, `LimitResult`, `DueStatus`, `DueContext` (Tasks 5–6).
- Produces: `public sealed class TimeLimitEvaluator : ILimitEvaluator`

- [ ] **Step 1: Write the failing tests**

```csharp
public class TimeLimitEvaluatorTests
{
    private readonly TimeLimitEvaluator _sut = new();
    private static readonly CarUsage NoUse = new(Array.Empty<Use>(), Array.Empty<OdometerReading>());
    private static LogEntry On(int y, int m, int d) => new(TestData.D(y, m, d), LogOutcome.Done);
    [TestCase(2027, 5, 1, DueStatus.Ok)]
    [TestCase(2027, 5, 20, DueStatus.Due)]
    [TestCase(2027, 6, 1, DueStatus.Due)]
    [TestCase(2027, 6, 2, DueStatus.Overdue)]
    public void Twelve_months_from_1_june(int y, int m, int d, DueStatus expected)
    {
        var result = _sut.Evaluate(new TimeLimit(TimeUnit.Months, 12), On(2026, 6, 1), NoUse, TestData.Context(TestData.D(y, m, d)));
        Assert.That(result.Status, Is.EqualTo(expected));
        Assert.That(result.DueDate, Is.EqualTo(TestData.D(2027, 6, 1)));
    }

    [Test]
    public void One_month_after_31_january_is_28_february()
        => Assert.That(_sut.Evaluate(new TimeLimit(TimeUnit.Months, 1), On(2027, 1, 31), NoUse, TestData.Context(TestData.D(2027, 1, 31))).DueDate, Is.EqualTo(TestData.D(2027, 2, 28)));
    [TestCase(TimeUnit.Days, 30, 2027, 1, 31)]
    [TestCase(TimeUnit.Years, 2, 2029, 1, 1)]
    public void Days_and_years(TimeUnit unit, int amount, int y, int m, int d)
        => Assert.That(_sut.Evaluate(new TimeLimit(unit, amount), On(2027, 1, 1), NoUse, TestData.Context(TestData.D(2027, 1, 1))).DueDate, Is.EqualTo(TestData.D(y, m, d)));
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter TimeLimitEvaluatorTests`
Expected: build fails — `TimeLimitEvaluator` not defined.

- [ ] **Step 3: Implement `TimeLimitEvaluator`**

Due date = baseline date + amount via `AddDays` / `AddMonths` / `AddYears`. Overdue if due date < today; Due if due date <= today + `DueSoonDays`; else Ok. `Handles` = `limit is TimeLimit`.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test --filter TimeLimitEvaluatorTests`
Expected: PASS (7 test cases).

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add time limit status for days, months and years"
```

---

### Task 9: Service item status (whichever comes first)

**Files:**
- Create: `src/Scrutineer.Domain/Due/ServiceItemResult.cs`, `src/Scrutineer.Domain/Due/ServiceItemEvaluator.cs`
- Test: `tests/Scrutineer.Domain.Tests/Due/ServiceItemEvaluatorTests.cs`

**Interfaces:**
- Consumes: `ServiceItem` (Task 2), `BaselineSelector` (Task 3), `ILimitEvaluator` and its three implementations (Tasks 6–8).
- Produces:
  - `public sealed record ServiceItemResult(DueStatus Status, IReadOnlyList<LimitResult> Limits)` — `Limits` in the same order as `ServiceItem.Limits`, including guide-only ones.
  - `public sealed class ServiceItemEvaluator(IEnumerable<ILimitEvaluator> evaluators, BaselineSelector baselines) { public ServiceItemResult Evaluate(ServiceItem item, CarUsage usage, DueContext context); }`
  - Test helper `TestData.Evaluator()` building a `ServiceItemEvaluator` with all three real evaluators.

- [ ] **Step 1: Write the failing tests**

```csharp
public class ServiceItemEvaluatorTests
{
    private readonly ServiceItemEvaluator _sut = TestData.Evaluator();
    private static readonly DueContext Ctx = TestData.Context(TestData.D(2027, 6, 1));
    private static readonly WearLimit FourTrackDaysGuide = new(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 4 }, GuideOnly: true);
    private static CarUsage TrackDays(params (int m, int d)[] dates)
        => new(dates.Select(x => new Use(TestData.D(2027, x.m, x.d), UseTypeIds.TrackDay, Intensity.Typical)).ToList(), Array.Empty<OdometerReading>());

    [Test]
    public void Worst_limit_wins()
    {
        var item = new ServiceItem(ItemKind.Service,
            new Limit[] { new WearLimit(new Dictionary<int, decimal> { [UseTypeIds.TrackDay] = 3 }), new TimeLimit(TimeUnit.Months, 12) },
            new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Done) });
        var result = _sut.Evaluate(item, TrackDays((2, 1), (3, 1), (4, 1)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Due));
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.Ok));
    }

    [Test]
    public void No_entries_means_needs_a_starting_point()
    {
        var item = new ServiceItem(ItemKind.Service, new Limit[] { new TimeLimit(TimeUnit.Months, 12) }, Array.Empty<LogEntry>());
        var result = _sut.Evaluate(item, TrackDays(), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
        Assert.That(result.Limits[0].Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public void Overdue_guide_only_wear_does_not_make_checked_pads_due()
    {
        var pads = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1), FourTrackDaysGuide },
            new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Replaced), new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked) });
        var result = _sut.Evaluate(pads, TrackDays((2, 1), (2, 10), (2, 15), (2, 20), (2, 25)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Ok));
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.Overdue));
    }

    [Test]
    public void Item_with_only_guide_only_limits_is_ok()
        => Assert.That(_sut.Evaluate(new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { FourTrackDaysGuide }, Array.Empty<LogEntry>()), TrackDays(), Ctx).Status, Is.EqualTo(DueStatus.Ok));

    [Test]
    public void Overdue_outranks_needs_a_starting_point()
    {
        var tyres = new ServiceItem(ItemKind.InspectAndReplace, new Limit[] { new OutingsLimit(1), new TimeLimit(TimeUnit.Years, 5) },
            new[] { new LogEntry(TestData.D(2027, 3, 1), LogOutcome.Checked) });
        var result = _sut.Evaluate(tyres, TrackDays((4, 1), (5, 1)), Ctx);
        Assert.That(result.Status, Is.EqualTo(DueStatus.Overdue));
        Assert.That(result.Limits[1].Status, Is.EqualTo(DueStatus.NeedsStartingPoint));
    }

    [Test]
    public void Throws_when_no_evaluator_handles_a_limit()
    {
        var sut = new ServiceItemEvaluator(Array.Empty<ILimitEvaluator>(), new BaselineSelector());
        var item = new ServiceItem(ItemKind.Service, new Limit[] { new TimeLimit(TimeUnit.Months, 1) }, new[] { new LogEntry(TestData.D(2027, 1, 1), LogOutcome.Done) });
        Assert.Throws<InvalidOperationException>(() => sut.Evaluate(item, TrackDays(), Ctx));
    }
}
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test --filter ServiceItemEvaluatorTests`
Expected: build fails — `ServiceItemEvaluator` not defined.

- [ ] **Step 3: Implement `ServiceItemEvaluator.Evaluate`**

For each limit: select its baseline; no baseline → `LimitResult(limit, NeedsStartingPoint)`; otherwise the single evaluator whose `Handles` is true (none → `InvalidOperationException` naming the limit type). Item status = highest `DueStatus` among non-guide-only results, `Ok` when there are none.

- [ ] **Step 4: Run all tests**

Run: `dotnet test`
Expected: PASS — all tests from Tasks 2–9, 0 failures.

- [ ] **Step 5: Commit**

```bash
git add -A
git commit -m "Add service item status combining limits, whichever comes first"
```
