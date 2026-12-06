# Track Car Maintenance App — Design

Date: 30 Nov 2026 (revised 5 Dec 2026). Status: approved by the owner, 5 Dec 2026.
Source documents: "Track Car Maintenance App — Feasibility and Vision" (28 Nov 2026) and `docs/track-mode-brief.md` in the MaintainMyAuto repo. Where this document differs from the brief, this document wins (see "Changes from the brief").

Working name: **Scrutineer** (a codename for the repo and namespaces only; the product name is still open). Scrutineering is the technical check a car passes before a sprint, hillclimb or race, which is close to what the "before next use" checklist does. "Track Mode" is not used: it was a label for a mode inside MaintainMyAuto, and it clashes with the drive-mode setting on many performance cars.

## 1. Intent

**"Tell it how you used the car; it tells you what to do before you use it next."**

Owners who maintain their own track cars track wear in spreadsheets, notebooks or not at all, because track cars wear by use, not by calendar, and general maintenance apps only count dates and road miles. Logging stops within a month because it's a chore at the end of a long day.

The loop the whole product serves:

1. Set the car up once from a template, which comes with sensible defaults for how long each item lasts (e.g. "brake fluid: about 3 track days, or 12 months"). The owner can change any of them later, in the same terms.
2. After using the car, log it in a few taps: "Track day, Snetterton, typical day", "Sprint, Curborough, heavy", or a new odometer reading after road driving.
3. The app shows what's due before the next use, as a checklist to work through in the garage.
4. Ticking an item logs the work and resets that item. Logging is a side effect of doing the checklist.

**What it's good at, and what it isn't.** The app is strongest where owners genuinely lose track: fluids changed on intervals that track use shortens, items that age (extinguisher, harness, battery), and checks due before every outing. Pads and tyres are replaced on condition, not on a schedule, and their wear varies too much by circuit, weather and driver to predict; the app prompts the owner to inspect them after every outing and shows its wear estimate only as a rough guide.

**Who it's for:** first, the owner's own Lotus Elise. Then DIY owners of dedicated or semi-dedicated track cars (Elises, Caterhams, MX-5s, Type Rs, 911s), including people who mix use types, e.g. a friend who does both sprints and track days, or owners who also drive the car on the road.

**Success:**
- **Every track day and sprint the owner does gets logged.** If not, fix the logging loop before showing anyone else.

**Cheap check worth doing alongside the build:** ask the sprinting friend and two or three track day regulars how they keep track today, and what they forgot or did late last season. If the answers are mostly fluids and checks, the design is aimed correctly; if they're mostly something else, revisit this document.

## 2. Goals, non-goals, anti-goals

**Goals (first version)**
- Add a car (UK reg lookup or manual) and apply the track-car template.
- Log a use (type, date, venue, how hard, optional odometer) in a few taps on a phone.
- Log an odometer reading on its own for road driving.
- "Before next use" checklist: everything due, overdue first; ticking logs the work.
- Limits per item that mix wear (from uses and road miles), number of outings, and time, whichever comes first.
- Every item starts with sensible defaults from the template, so a new car works with no tuning. When the owner wants to change one, it's in owners' terms ("lasts about 3 track days"); the app never asks for a factor or a formula.
- Works well on a phone screen and can be saved to the home screen.
- Stays flexible: new use types, new kinds of limit and new units can be added without reworking the core.

**Non-goals for now (deliberately later)**
- Monetisation of any kind: no payments, no free/premium split, no paywall checks. (Owner decision, 30 Nov.)
- Logging while offline. The owner logs at home after the event. *(Revised 5 Dec 2026: pages already viewed can be read offline, see 6.1; saving still needs signal.)*
- App store listings (Google Play via a wrapper is possible later; the App Store needs more work).
- An optional "next outing" date so the checklist can warn early enough to order parts. Worth adding soon after the first version.
- Recording pad depth or tyre tread measurements and predicting from them.
- User-defined use types; kilometres; per-circuit data; email reminders; voice/photo AI logging; sharing the log with a buyer; data-logger imports.
- Migrating data from MaintainMyAuto (nobody else uses it; the owner re-enters their own car).

**Anti-goals (would make it a failure even if it works)**
- Lap timing, telemetry, setup sheets, fuel logs, cost tracking, team accounts. Each makes it clever rather than useful.
- Asking for anything the owner doesn't know at the end of a day: session counts, track miles, wear factors.
- Confident predictions the owner learns not to trust. Where wear can't be predicted (pads, tyres), the app says "check" rather than "due".
- Defaults presented as authoritative advice. Every default is a visible, editable starting point.

## 3. Constraints

- **Solo developer.** Most at home in C#/.NET.
- **Platform:** any phone browser, plus desktop. No app stores, no Mac.
- **Hosting cost:** under about £10/month all-in (app, database, photo storage, email). Exact host is chosen when deploying.
- **Domain logic must stay unit-testable** and free of UI/database concerns.
- **Code style (owner's rules):** strict single responsibility in the business layer; prefer single-public-method command/handler classes; class names one verb + one noun, no Manager/Helper/Processor; flag constructors needing more than ~3 dependencies.
- **Security basics from the MaintainMyAuto audit** carry over (see section 7).

## 4. Approaches considered

**Tech stack**

| | Approach | Trade-off |
|---|---|---|
| **A (chosen)** | **Lean .NET 10 app with server-rendered pages** (Blazor static SSR), one web project plus a pure domain library, ASP.NET Identity, SQL Server (Azure SQL), hosted on Azure | Fastest for a C# developer; the due calculation and its tests carry over; no live connection to drop on a phone. Rich in-page interactivity is harder than in a JS framework, and little of the stack is new to learn. |
| B | .NET API + TypeScript front end (React or SvelteKit) | Best phone feel and a chance to learn a current front-end stack, but two languages, two builds and shared sign-in: more work to get to a first version. |
| C | All TypeScript (SvelteKit/Next.js, Postgres, hosted auth) | Rich ecosystem, but everything in a new language; free hosting tiers often bar commercial use or pause idle projects. |

Ruled out: native/app-store apps (no Mac, store fees and review); offline-first PWA (not needed, see non-goals).

**Refactor MaintainMyAuto vs fresh repo:** chosen **fresh repo**. Measured on 30 Nov: of roughly 9,000 hand-written lines (plus ~2,700 lines of scaffolded Identity pages), about 1,000–1,500 would carry into this product. The WASM client and its HTTP API layer (~4,500 lines) become unnecessary with server-rendered pages, and the four-module structure, the DVSA background refresh and the free-form schedule editor are weight this product doesn't need. Refactoring would mean unpicking all of that before building anything.

**How wear is measured** (revised 5 Dec)

| | Approach | Trade-off |
|---|---|---|
| Count outings | "Every 3 track days" per type | Simple, but mixed use slips through: 3 track days + 10 sprints reaches neither "4 track days" nor "12 sprints". |
| Hard miles with factors | Miles × a hard-miles factor per item and use type | Handles mixed use, but asks owners for session counts, miles per session and factors they can't know. |
| **Wear share (chosen)** | Owner says how long an item lasts per use type and in road miles; each outing and each road mile uses up a share | Same arithmetic as hard miles (one common currency, mixed use adds up, per-item differences kept), but every input is something owners already think in. |

**Reused from MaintainMyAuto** (copied into the new repo, never referenced as a project):

| What | From | Used in | How |
|---|---|---|---|
| Due-calculation *shape*: one evaluator per kind of limit, picked by kind; per-limit status; item status = worst limit | `Modules.Servicing/Domain/Services/MaintenanceDueCalculation` | Domain plan | Pattern only. The code is rewritten, because the model changed (wear share, reset rules, guide-only limits, four statuses). The old tests target the old types and are not carried over. |
| "Today" in Europe/London via `TimeProvider`, falling back to UTC if the zone is missing | `Modules.Servicing/Application/LocalDateProvider.cs` | Web plan | Copy almost as is. |
| Current signed-in user | `Web/Services/Security/CurrentUser.cs` | Web plan | Copy and simplify: with server-rendered pages only, it can read the user from `HttpContext`. |
| Ownership checks (not-owned looks like not-found) | `Web/Services/Security/*OwnershipGuard.cs` | Web plan | Idea only: one check via the car replaces three guards. |
| Identity options (password length 8 with digit/upper/lower, unique email, lockout) | `Modules.Users/StartupExtensions.cs` | Web plan | Copy the settings. |
| Rate-limit policy (fixed window per user, 10 per minute) | `Web/Program.cs` | Web plan / services plan | Copy, applied to sign-in and the reg lookup. |
| DVSA vehicle lookup (VES client, OAuth token client and handler, config) | `MaintainMyAuto.Utility/HttpClients` (~320 lines) | Services plan | Copy, minus the MOT history client. |

Not reused: the four modules and their contracts, the WASM client and its HTTP API layer, the MudBlazor UI, the Azure Functions, the SQL Server migrations, and the pipeline (rebuilt for the new host).

## 5. Domain model

### 5.1 Concepts

- **Car**: belongs to one user. Registration (optional), make, model, year, a display name ("Elise").
- **Use type**: a row of reference data, not code. Seeded: Track day only. *(Revised 6 Dec 2026: the owner is the only user and doesn't do sprints, hillclimbs or test days, so those were removed; logged sprints and hillclimbs became light track days, and test days became track days of the same intensity, each with a note saying what it was logged as. The domain still handles any number of types, so they can come back as rows. With one type, the screens ask no type question: logging has no type buttons, and an outings count reads in track days with no filter by type.)* Each has a `TrackDayEquivalent`: how much of a typical track day's wear one outing of this type causes, used only when an item has no life of its own for the type. The table leaves room for user-owned rows later (nullable owner), without changing existing data.
- **Intensity**: how hard an outing was. Three values: Light, Typical, Heavy, each with a multiplier (placeholders: 0.5, 1, 1.5). Defaults to Typical.
- **Use** (one outing): car, use type, date, venue (free text, recent venues suggested), intensity, optional odometer reading, optional notes.
- **Odometer reading**: car, date, reading. Logged on its own for road driving, or created from a use's optional odometer.
- **Service item** (a part or check on a car): name, kind (**Service** or **Inspect and replace**), and its limits. Created from the template, all editable.
- **Maintenance log entry**: car, service item, date, outcome (**Done**, or for inspect-and-replace items **Checked** or **Replaced**), optional odometer, optional notes, optional photo, optional part used. Created by ticking a checklist item (or by "when was this last done?" during setup).
- **Template**: a named set of service items with default kinds and limits. First version: one template, "Track car".

### 5.2 Wear share (the core measure)

This is the "x miles × a hard-miles factor" idea, with the factor worked out from answers owners can actually give. A **wear limit** on an item holds the item's life in owners' terms:

- `Life[useType]`: how many outings of that type it lasts at typical intensity (e.g. 3 track days, 10 sprints). Optional per type.
- `RoadMilesLife`: how many road miles it lasts (e.g. 6,000). Optional.

Each outing and each road mile uses up a share of that life; the item is worn out at 1 (100%).

```
lifeFor(type)       = item.Life[type] ?? item.Life[TrackDay] / type.TrackDayEquivalent
share(use)          = intensity.Multiplier / lifeFor(use.Type)
share(roadMiles)    = roadMiles / item.RoadMilesLife            (0 if no road life is set)
used                = Σ share(use) for uses after the baseline + share(road miles since the baseline)
remaining           = 1 − used
```

If neither `Life[TrackDay]` nor a life for the use's type is set, that use type does not wear the item. If `RoadMilesLife` is not set, road driving doesn't wear it (e.g. a harness).

Mixed use adds up naturally: a friend whose pads last 4 track days or 12 sprints, after 3 track days and 10 sprints, has used 3/4 + 10/12 = 158% and is well past due.

**Road miles and the baseline odometer.** The baseline is the most recent log entry that resets this limit (see 5.3). Its odometer is the entry's own reading if recorded, else the latest reading on or before its date, else the first reading after it. Current odometer is the latest reading. If there are no readings, road miles are 0.

**Calculated on the fly, never stored:** wear and status are worked out from the raw records each time, so editing an item's life, an intensity multiplier or a past use applies retroactively. *(Designer's call.)*

**Driving to the track is double-counted** (the odometer includes the track miles too). Accepted: the extra share is tiny next to a track day's share, and it errs towards earlier maintenance. *(Designer's call.)*

**Same-day ordering:** a use on the same date as a log entry counts as after the entry if it was recorded after it, and as before it if it was recorded before it. Owners log at home after the event, so a check ticked the same evening clears the item. When the order isn't known, the use counts as after (errs towards earlier maintenance). *(Revised 5 Dec 2026.)*

### 5.3 Kinds of limit

An item has one or more limits; the first one reached wins.

| Kind | Meaning | Typical use |
|---|---|---|
| **Wear** | Life in outings per use type and/or road miles (5.2) | Fluids and oil; pads and tyres as a guide only |
| **Outings** | Every N outings, of any type or only chosen types | Checks before every outing: wheel nut torque, harness; pad and tyre inspection |
| **Days / Months / Years** | Time since last done | Fluids and harnesses that age in storage; extinguisher service |

- Each kind is its own strategy (as in MaintainMyAuto), so a new kind (e.g. engine hours) is a contained addition.
- A limit can be marked **guide only**: it is calculated and shown but never makes the item Due or Overdue.
- Which log entries reset a limit: for **Service** items, any entry resets every limit. For **Inspect and replace** items, *Checked* resets the inspection (Outings) limit only, and *Replaced* resets all of them. A *Done* entry left from when the item was a Service item counts like *Replaced*, so changing an item's kind keeps its history. *(Revised 6 Dec 2026.)*

**Pads and tyres** are Inspect-and-replace items: an Outings limit of 1 (inspect after every outing) that drives the checklist, plus a guide-only Wear limit that shows a rough "about 2 track days left" to help plan ordering parts.

### 5.4 Status

Per limit (guide-only limits excluded), then the item takes the worst:

| Status | Wear | Outings | Time |
|---|---|---|---|
| **Overdue** | remaining < 0 | outings since > N | due date before today |
| **Due** (do before next use) | remaining < share of one typical outing | outings since ≥ N | due date within 14 days (configurable) |
| **OK** | otherwise | otherwise | otherwise |
| **Needs a starting point** | no log entry that resets this limit yet | none, and the item has no date it was added | same as wear |

An Outings limit with no resetting entry counts outings since the item was added, so a new check (wheel nut torque) or pads never given a "last replaced" date still come due after the next outing. Wear and time limits can't be guessed from that date, so they still need a starting point; setup lists any item with a limit (a guide included) that has nothing to count from. Items added before this was recorded count from when it was introduced. *(Revised 6 Dec 2026.)*

"One typical outing" = the car's most-logged use type over the last 12 months (default Track day) at Typical intensity. This is what makes the checklist mean "before next use": an item is due if one more normal outing would take it past its limit.

Overall order: Overdue > Due > Needs a starting point > OK.

### 5.5 Display in owners' language

- Wear remaining is shown as outings: "about 2 track days left" = remaining ÷ share of one typical outing, rounded down; "less than 1" below 1. Guide-only wear is labelled as an estimate, e.g. "roughly 2 track days left"; below 1 it reads "nearly at its usual life", and once used up "past its usual life, check closely". Such an item stays OK (a guide never makes it due) but is shown under "Worth a close look" on the car page rather than folded into "All good". *(Revised 6 Dec 2026.)*
- Overdue says how far over, in the same terms: "about 2 track days over", "about 1,500 road miles over", "2 sprints over", "was due 3 May 2027". *(Revised 6 Dec 2026.)*
- Inspect-and-replace items on the checklist read "Check after Snetterton" (the latest outing), not "due".
- Time limits show the date or "in 4 months". Outings limits show "after every outing" / "3 more sprints".
- The percentage used is available on the item's detail page; no factors are shown anywhere.

### 5.6 Template defaults

Track-car template items (from the vision doc), with their kind:

| Item | Kind | Limits (shape; values to be drafted) |
|---|---|---|
| Brake fluid | Service | Wear (track days) · Months |
| Brake pads (front) | Inspect and replace | Outings 1 · Wear guide only |
| Brake pads (rear) | Inspect and replace | Outings 1 · Wear guide only |
| Tyres | Inspect and replace | Outings 1 · Wear guide only · Years (age) |
| Engine oil and filter | Service | Wear (track days, road miles) · Months |
| Gearbox oil | Service | Wear (track days, road miles) · Years |

The owner cut the template to these core consumables (5 Dec 2026). Checks such as wheel nut torque, alignment, harness and seat, battery and kill switch, and fire extinguisher are not in the template; owners add any they want with "Add an item".

Tyres are Inspect and replace so that the per-outing *Checked* doesn't reset the tyre age limit; only *Replaced* does.

**The values are to be drafted by the builder and reviewed by the owner before release.** They are starting points the owner edits per car; the app says so on the setup screen. Placeholder use-type and intensity figures (owner to confirm):

| Use type | Track-day equivalent |
|---|---|
| Track day | 1 |

| Intensity | Multiplier |
|---|---|
| Light | 0.5 |
| Typical | 1 |
| Heavy | 1.5 |

## 6. Screens and flows

Phone first: big tap targets, few fields, sensible defaults, one primary action per screen.

```
HOME                                       LOG A USE
Elise · 3 to do before next use            Date   Today
[ Log a use ]  [ Odometer ]                Venue  Snetterton ▾   (recent ones first)
                                           How hard  [Light] [Typical] [Heavy]
Before next use                            Odometer   (optional)
 ! Brake fluid   overdue                   [ Save ]
 ✓ Front pads    check after Snetterton
                 (roughly 2 track days left)
 · Engine oil    ~1 track day left
 · Gearbox oil   due in 4 months
```

- **Home** (one car at a time; a switcher if the user has more than one): due items first (Overdue, then Due, including inspections), then items needing a starting point, then the rest with what's left. Two primary actions: Log a use, Odometer.
- **Log a use:** type buttons when there's more than one type (last-used type preselected), date defaults to today, venue with recent suggestions, how hard (Typical preselected), optional odometer. One Save.
- **Odometer:** one number field (and date, default today). Rejects a reading lower than an earlier one, with a clear message.
- **Tick an item:** date (default today, with a one-tap shortcut to the last outing's date); optional odometer, notes, photo (phone camera), part used. Then, for Service items, one **Done** button; for Inspect-and-replace items, two: **Checked, fine** and **Replaced**. The button saves: it creates a log entry, which resets the right limits (5.3).
- **All checks fine:** when to-do items are routine checks (made due only by an outings count), the car page offers one button that ticks them all off as fine today. *(Added 6 Dec 2026.)*
- **Cars:** the car page links to adding another car and to editing this one (name, registration, make, model, year), from where it can be removed with all its history after a confirmation. "/" opens the car last looked at on this device. *(Added 6 Dec 2026.)*
- **Add a car:** registration lookup (DVSA) or manual entry → apply "Track car" template, which fills every item's limits with sensible defaults → for each item, "when was this last done?" (date, or "not sure", which leaves it needing a starting point). Setup asks nothing about how long items last; the defaults stand unless the owner changes them.
- **Edit how long an item lasts** (from the item's detail page, any time): the defaults are shown in owners' terms and the owner overwrites what they want:

  ```
  Brake fluid
  Lasts about   [ 3 ] track days                     (optional)
            or  [    ] road miles                    (optional)
            or  [ 12 ] months
  ```

- **Item detail:** its limits (same owners'-terms form), history of log entries, percentage used.
- **Add or remove an item** on a car (e.g. "clutch"): name, kind, and the same "how long does it last?" form. No separate schedule editor beyond this. *(Designer's call.)*
- **History:** a car's uses, odometer readings and log entries in date order; each can be edited or deleted. A day's "checked, fine" entries fold into one row that opens to show each. *(Revised 6 Dec 2026.)*
- **Account:** register, sign in, reset password (ASP.NET Identity pages).

The app has a web manifest and icons so it can be saved to the home screen.

### 6.1 Look and feel, and reading offline *(owner decision, 5 Dec 2026)*

Keep it very simple for the owner at a glance, with progressive disclosure so anyone who wants the detail can drill down. Three layers:

1. **Glance (car page):** a coloured banner (red overdue, amber due, green nothing to do) with the count of things to do before next use; each to-do item is a card that goes straight to ticking it; items needing a starting point follow; everything that's fine is folded into "All good (N)". *Log a use* is one big button pinned to the bottom of the screen; Odometer, History and Add an item are smaller links.
2. **Item page:** a plain-English status, then a bar per limit showing how much of its life is used, with the same wording as the checklist.
3. **How this is worked out** (folded by default on the item page): for each limit, what it's counted from (the starting point), its life in owners' terms, how much is used, what one typical outing uses, and which limit decides the headline; plus the how-hard multipliers.

- **Headline:** the deciding limit is the worst-status non-guide limit; among equals, the one with the most of its life used (closest to running out); then the first.
- **Status is never colour alone:** each status has an icon and a word as well. Dark mode follows the phone's setting.
- **Styling:** Bootstrap stays underneath (the Identity account pages use it) and is re-themed, with a small set of the app's own components (banner, item cards, life bars, pinned action bar).
- **Home-screen app:** manifest and icons, and a small service worker. Pages are fetched from the network first; each page viewed is kept on the phone, so without signal the last copy shows with a note "Offline, showing what you saw at HH:MM". Forms can't save offline. Account pages are never kept, and signing out clears what's kept.

## 7. Technical design (Approach A)

- **Solution:** `src/Scrutineer.Web` (ASP.NET Core, .NET 10, Blazor static SSR with enhanced navigation and forms, Identity, EF Core), `src/Scrutineer.Domain` (pure C#: wear share, limit strategies, status; no EF or ASP.NET references), `tests/Scrutineer.Domain.Tests` (NUnit).
- **Rendering:** static server rendering by default. Interactivity only where a page can't work without it; prefer a few lines of JS over an interactive render mode. Folding uses the browser's own `<details>`; the only scripts are the service worker and the offline note.
- **Use cases** as single-public-method handler classes in the web project (e.g. `LogUse`, `RecordOdometer`, `TickServiceItem`, `AddCar`, `GetChecklist`), each loading what it needs, calling the domain, and saving.
- **Database:** SQL Server via EF Core: Azure SQL in production (the serverless free offer, which auto-pauses when idle; EF's retry-on-failure covers the wake-up), LocalDB in development. One DbContext including Identity. Migrations in the repo. *(Changed from Postgres on 5 Dec 2026: the owner is hosting on Azure.)*
- **Ownership:** every query and command filters by the signed-in user's id via the car. Another user's id behaves exactly like not found (404). One place resolves the current user.
- **Time:** "today" is the date in Europe/London (configurable); dates are date-only values.
- **Photos:** stored in blob storage (Azure Blob or S3-compatible, builder's choice), resized before storage; only the owner can fetch them.
- **Registration** is a config switch. The app defaults to closed; the Azure deployment turns it on (owner's call, 2026-12-06).
- **Email:** a real sender for password reset and email confirmation before anyone other than the owner signs up. Provider is the builder's choice within the cost constraint.
- **Security lessons carried from the audit:** no secrets in the repo (user-secrets locally, environment variables in production); lockout on failed sign-in; minimum password length ≥ 8; unique email; rate limiting on sign-in and the reg lookup; `DetailedErrors` off in production; a global error handler that shows plain-language messages; retry on transient database failures.
- **Hosting** *(decided 6 Dec 2026: the owner is the only user for now, so free tiers wherever possible)*: Azure, described as code in `infra/main.bicep` (Bicep: Azure's own, no state file to keep). A Linux web app on the free App Service tier in UK West (the subscription has no free App Service quota in UK South; the database stays in UK South) (F1: sleeps when idle, daily CPU allowance; B1 is one parameter away), and a serverless Azure SQL database on the free offer (pauses when idle or when the monthly allowance runs out, rather than billing). The app connects as its own managed identity, which is the SQL server's Entra admin; SQL logins are off, so there are no database passwords. The app brings the schema up to date when it starts, so the pipeline never needs database access. Email is not set up while the owner is the only user.
- **CI/CD:** GitHub Actions. Every branch push and pull request builds and runs the tests; every push to main also deploys (Bicep, then the app). GitHub signs in to Azure with a short-lived OIDC token, so no Azure secret is stored in GitHub.

## 8. Testing

- Domain first, test-first:
  - Wear share: per-type life, fallback via track-day equivalent, intensity multipliers, road-miles share, mixed use adding up, a use type that doesn't wear an item, no road life set.
  - Each limit strategy, "whichever comes first", guide-only limits never driving status.
  - Reset rules: Checked resets only the inspection limit; Replaced and Done reset everything.
  - Status thresholds (including "due before next use"), needs-a-starting-point, baseline odometer rules, same-day ordering, the double-count case, display rounding.
- Handlers: ownership (another user's car looks like not found) and the tick-resets-item flow, with SQLite in memory (builder's choice: no Docker needed, and it enforces foreign keys and check constraints, unlike the EF in-memory provider).
- Manual check on a real phone before the owner relies on it: add the Elise, log a track day, tick items.

## 9. Changes from the brief (`docs/track-mode-brief.md`)

- **New product in a fresh repo,** not a mode inside MaintainMyAuto. The brief's open questions 3 and 4 (which module owns usage; passing the usage log across module boundaries) no longer apply: one project, one DbContext.
- **Weighting moves from "deferred" to the core,** as wear share: owners give each item's life per use type and in road miles, and mixed use adds up. A separate "Outings" limit handles per-outing checks.
- **Open question 1 (events vs sessions):** neither sessions nor miles are recorded. Each outing counts once, scaled by how hard it was (Light / Typical / Heavy). The owner doesn't count sessions, and open pit lane days have none to count.
- **Open question 2 (editable use types):** seeded only in the first version; the table allows user-owned types later.
- **Pads and tyres** become inspect-after-every-outing items with a guide-only wear estimate, rather than interval items.
- **Monetisation dropped** from this phase (no premium, no payments).
- **Revised during web planning (5 Dec):** same-day ordering uses recording order; the harness item is Inspect and replace.
- **Shelved from MaintainMyAuto:** DVSA background refresh, MOT history, free-form schedule editor, all-vehicles timeline, Azure Functions.

## 10. Left to the builder

- Blob storage and email providers (not needed while the owner is the only user).
- Draft template values (owner reviews them, section 5.6).
- Test database approach for handler tests.
- Exact page routes and layout details within the flows in section 6.
