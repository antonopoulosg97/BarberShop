# BarberShop – Booking API

Portfolio project: ASP.NET Core Web API (.NET 10, controllers) for booking appointments at a barbershop.

## How we work

- **The user writes the code.** Claude explains, answers questions and reviews. Claude does not write, scaffold or change code files unless explicitly asked to.
- **No action without consent.** Before running any command or action (build, docker, dotnet ef, git, editing files), Claude says what it wants to do and why, and waits for an explicit "yes". Approval covers only that specific action.
  - **Exception:** reading files inside this project needs no permission (user's decision).
- Communicate with the user in English.
- The user is a junior developer (no professional experience yet). Explanations must be ones the user can defend in a job interview.
- **One step at a time, analysed fully:** the step we are working on is analysed completely (consequences, what can go wrong). Topics from future steps are not opened.
- **No unnecessary complexity (YAGNI).** Do not propose layers, files or abstractions "for the future". Give one clear recommendation, not a list of options.
- In reviews, comment only on what has been written, not as if it were finished. Re-read the file before repeating a suggestion.
- **Code suggestions are always shown as a diff** (```diff block: `+` green = added, `-` red = removed, unchanged lines for context). Shown in the chat only. Applying them to a file needs its own explicit "yes" ("do it for me" is not a yes).
- Never show passwords from `.env` / secrets in the chat.

## Scope

- CRUD for barbers, customers and treatments.
- Calculation of available slots and appointment booking without double bookings.
- Confirmation/cancellation emails.
- **No login/JWT** (on purpose, authentication is shown in another project of the user). Mention this in the README.
- Database in Docker (docker-compose only for the database, the API runs locally). The future API service and the database healthcheck exist as comments in `docker-compose.yml`.

## Tables

| Table | Fields | Relationships |
|---|---|---|
| Barbers | Id, Firstname, Lastname, IsDeleted | 1:N WorkingHours, TimeOffs, Appointments, Slots · N:N Treatments |
| Customers | Id, Firstname, Lastname, Email, PhoneNumber, IsDeleted | 1:N Appointments |
| Treatments | Id, Name, Description, Price (decimal 6,2), DurationMin, IsDeleted | 1:N Appointments · N:N Barbers |
| BarbersTreatments | BarberId, TreatmentId (composite PK) | EF automatic join table (no class) |
| WorkingHours | Id, BarberId, DayOfWeek, StartTime, EndTime (TimeOnly) | N:1 Barber |
| ShopHours | Id (int), DayOfWeek, OpenTime, CloseTime | – (seed) |
| Holidays | Id (int), Name, Month, Day | – (seed) |
| TimeOffs | Id, BarberId, StartDate, EndDate (DateOnly), Reason | N:1 Barber |
| Appointments | Id, BarberId, CustomerId, TreatmentId, Status (enum stored as string), Start, End (DateTime, Greek local time) | 1:N Slots |
| Slots | Id, AppointmentId, BarberId, Start (DateTime) | N:1 Appointment (Cascade), N:1 Barber |

### Constraints (all explicitly named)
- `UQ_Slots_BarberId_Start`: prevents double bookings at database level (and overlaps too, since every appointment is split into 15' slots).
- `UQ_WorkingHours_BarberId_DayOfWeek`, `UQ_ShopHours_DayOfWeek`, `UQ_Holidays_Month_Day`.
- `UQ_Customers_Email` with filter `[IsDeleted] = 0` (a deleted customer does not "hold" the email).
- Check: `CK_TimeOffs_EndDate_StartDate` (`>=`), `CK_WorkingHours_EndTime_StartTime` (`>`), `CK_Treatments_Price` (`> 0`), `CK_Treatments_DurationMin` (`> 0`), `CK_Appointments_End_Start` (`>`).
- All FKs are `NoAction`, except Slots → Appointments and the join table (`Cascade`).
- Naming: `FK_<Table>_<Target>_<Col>`, `IX_` for plain indexes, `UQ_` for unique, `CK_` for check.

## Design decisions

- **BaseEntity** (abstract): `Guid Id`, `DateTime CreatedAt`, `DateTime? UpdatedAt`. Inherited by the entities managed through the API. Exceptions: the join table, Slot (its own `Guid Id`), Holiday and ShopHours (`int Id`, static seed data, no audit and no IDOR protection needed).
  - Only `Guid Id`, for IDOR protection since there is no login. EF generates a sequential Guid on `Add()`, so **no** `Guid.NewGuid()`.
  - Auditing by overriding `SaveChanges` (4 overloads) → `ApplyAuditInfo()`: `Added` → `CreatedAt`, `Modified` → `UpdatedAt` (UTC). `UpdatedAt` stays `null` until the first change.
- **Soft delete** with `bool IsDeleted` on Barber, Treatment, Customer (not on BaseEntity).
- **Delete policy** (user's decision, 2026-12-03): soft delete for business records (Barber, Customer, Treatment, TimeOff); appointments are never deleted (`Cancelled` is the history). Real delete stays for WorkingHours, the BarbersTreatments join rows and Slots (technical data; the history lives on the appointment). "Soft delete everything" is not a rule: e.g. GDPR may require a real delete of personal data.
  - In `ApplyAuditInfo`, `case Deleted`: if the entity has a property `nameof(Barber.IsDeleted)` (checked with `entry.Metadata.FindProperty`), `Remove()` becomes `Modified` + `IsDeleted = true` + `UpdatedAt`. Other entities are deleted normally.
  - **No** Global Query Filter (because of the required relationships from Appointment). Explicit `.Where(x => !x.IsDeleted)` where needed.
- **Treatments:** one treatment per appointment. Combinations are separate package treatments.
- **Working hours:** fixed weekly schedule per barber (DayOfWeek), within ShopHours. Closed day = no row.
- **Deleting or changing working hours** (user's decision, 2026-12-14): existing appointments are **never** cancelled; they are kept and honoured. Only new bookings follow the new hours (availability reads the current `WorkingHours`). Kept appointments keep their slots, so no double booking. To remove one, the boss cancels it individually (`POST /appointments/{id}/cancel`). `WorkingHoursService` stays plain CRUD (no `TimeProvider`).
- **ShopHours (seed):** Tuesday–Friday alternating 8–18 / 10–20, Saturday 8–16, Sunday 8–14, Monday closed.

## API architecture

- **Controller → Service → `BarberContext`. No repositories** (the DbContext is already a Unit of Work and the DbSets are repositories). Complex queries via extension methods on `IQueryable` or private methods in the service. Small services with a single responsibility (e.g. `HolidayService`, `AvailabilityService`, `AppointmentService`).
- **DTOs:** folder `DTO/` (flat, no subfolders), suffix `DTO` (user's choice). One `<Entity>UpsertDTO` for create and update when the fields are the same, plus `<Entity>ReadDTO`. No Id in the Upsert DTO (EF sets the record's Id, on update it comes from the URL). Ids of **other** records (e.g. `BarberId` on an appointment) are included normally. The ReadDTO contains no `IsDeleted`, audit fields or navigations. Validations match the database limits.
- **Mapping:** AutoMapper, profile in `Configuration/`. Collections (`List<Entity> → List<ReadDTO>`) need no extra map.
- **Pagination:** only for collections that grow without limit (Customers). Small bounded catalogs (Treatments, Barbers) return a plain list. Generic wrapper `Core/PaginatedResult<T>` (`Data`, `TotalRecords`, `PageNumber`, `PageSize`, computed `TotalPages`), built with its constructor (not AutoMapper).
- **Enums:** folder `Enums/`. All enums start at 1 (user's choice), so 0 is never a valid value. Exception: the built-in `System.DayOfWeek` (Sunday = 0), since the rule is for our own enums.
  - `JsonStringEnumConverter` registered **globally** in `Program.cs`: `AddControllers().AddJsonOptions(...)` (real JSON of requests/responses) **and** `ConfigureHttpJsonOptions(...)` (OpenAPI schema / Swagger dropdowns). Both are needed: the MVC options alone don't change the OpenAPI document. No per-enum attributes. Requests still accept numbers; query binding accepts names and numbers.
  - Swagger UI lists `null` for nullable enums and sends the literal `sortBy=null` → 400. Correct API behaviour; choose `--` to omit the parameter.
- **OpenAPI numbers:** `ConfigureHttpJsonOptions(o => o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict)` in `Program.cs`. The web JSON defaults (`AllowReadingFromString`) make the built-in generator describe numbers as `"type": ["integer", "string"]` + `pattern`. Swagger UI can't validate a type list and reports a filled required field (`year`) as "Required field is not provided". Strict gives plain `integer`/`number`. Only the document changes: controllers use `AddJsonOptions` (still accept `"15"` in a body), query values are parsed by model binding. Minimal API bodies would reject quoted numbers (there are none).
- **Query parameters:** marked explicitly with `[FromQuery]` (user's choice: the source is visible and does not depend on `[ApiController]` inference), on every query parameter. Limits with `[Range]` on the action parameters → automatic 400.
- **Swagger docs:** XML comments on every controller action (`<summary>`, `<param>`, `<returns>`, one `<response>` per `ProducesResponseType`). `GenerateDocumentationFile` + `NoWarn 1591` in the `.csproj` (only controllers are documented; 1591 would warn for every undocumented public member). The built-in OpenAPI generator reads them; no `[EndpointSummary]`.
- **Errors:** custom exceptions (`Exceptions/`) with abstract base `AppException` (`Code`, e.g. `"TreatmentNotFound"`): `EntityNotFoundException` (404), `EntityAlreadyExistsException` (409), `InvalidArgumentException` (400). Handled centrally by `Handlers/GlobalExceptionHandler` (`IExceptionHandler`) → `ProblemDetails` with `TraceId` and `Code`. Unexpected exceptions → 500 with a generic message. `ConflictException` (409, e.g. `SlotConflict`): a request that conflicts with the current state (same status as `EntityAlreadyExistsException`, different meaning, so a different `Code`).

## Slots

- 15-minute grid, **a constant in code:** `public const int SlotMinutes = 15;` inside `Configuration/BookingOptions` (with a comment saying it is a constant, not a setting). Not in appsettings, because changing the grid while future appointments exist breaks overlap detection. Usage: `BookingOptions.SlotMinutes` (also in DTO `[Range]` attributes). **Final decision: do not reopen.**
  - Rule: anything that can change without affecting stored data is a setting (appsettings). Anything structural to how data is stored is a constant.
- Treatment `DurationMin` must be a multiple of `BookingOptions.SlotMinutes` (checked in the service → `InvalidArgumentException`).
- Working hours `StartTime`/`EndTime` must be on the grid: `time.Minute % BookingOptions.SlotMinutes == 0` (private `IsOnSlotGrid` in `WorkingHoursService`). User's decision: seconds/milliseconds are not checked (clients send `HH:mm`). Known trade-off: `09:00:30` would pass.
- **Only occupied** slots are stored in the database. Available slots are **calculated**.
- **Appointment stores its own `Start` / `End`** (snapshot of what was booked, user's decision on 2026-12-02). Slots are only the **calendar lock**: deleted on cancellation, so a cancelled appointment still keeps its time. `End` is stored (not calculated from `Treatment.DurationMin`) so editing a treatment never changes old appointments. Migration `AddAppointmentStartEnd`.
- `Slot.Start` is stored in **Greek local time** (like WorkingHours), not UTC. Audit fields stay UTC ("when it happened"); `Slot.Start` is "a time on the shop's clock". DST changes happen at 03:00–04:00 when the shop is closed. Booking must store it the same way.
- An Appointment and its Slots are saved with a single `SaveChanges` (one transaction). On cancellation: Status = Cancelled and its slots are deleted.
- Available slots algorithm (`GET /api/barbers/{id}/available-slots?date=&treatmentId=`):
  1. Booking window check (from now + MinMinutesAhead, up to MaxDaysAhead).
  2. Holiday? → empty list.
  3. Barber on time off? → empty list.
  4. That day's WorkingHours, 15' grid, minus occupied slots. Keep the start times where **all** required slots are free and within working hours.
- The same checks also run in `POST /api/v1/appointments` (never trust the client). If the unique index is violated (race condition), `DbUpdateException` with SQL error **2601** (unique index; the only number this schema produces) → `ConflictException` (409). Other `DbUpdateException`s are not caught (→ 500).

## Holidays

- Fixed (1/1, 6/1, 25/3, 1/5, 15/8, 28/10, 25/12, 26/12): seed data in Holiday (`HasData`, fixed Ids 1–8).
- Movable: calculated from Orthodox Easter (Meeus Julian + 13 days for Julian → Gregorian, valid 1900–2099, no guard). Not stored.
  - Five movable holidays (user's decision, Easter Sunday included because the shop is open on Sundays; Μεγάλο Σάββατο not included):
    Καθαρά Δευτέρα (Easter − 48), Μεγάλη Παρασκευή (−2), Κυριακή του Πάσχα (0), Δευτέρα του Πάσχα (+1), Αγίου Πνεύματος (+50).
- `IHolidayService` / `HolidayService`: **done**.
  - `DateOnly GetOrthodoxEaster(int year)`: synchronous, pure calculation. `.AddDays(13)` (not `day + 13`) so month overflow is handled.
  - `List<(DateOnly Date, string Name)> GetMovableHolidays(int year)`: synchronous, named tuple with the Greek name (string data; identifiers stay English). Easter is calculated once.
  - `Task<bool> IsHolidayAsync(DateOnly date)`: movable first (in memory, `GetMovableHolidays(date.Year)`, no DB call), then fixed from the database (`AnyAsync` on Month + Day → `EXISTS`).
  - Constructor takes `BarberContext` (only `IsHolidayAsync` uses it). Unit tests (2026 → 12/4, 2027 → 2/5).

## Time off

- Whole days only.
- On creation: save the TimeOff, cancel **every** `Booked` appointment of the barber whose `Start` falls on a day in the range (end day included, past or future), and delete their slots, all in one `SaveChanges`. A time off covers whole days, so there is no "already started" check (unlike `CancelAsync`). `Completed` / `Cancelled` appointments are not touched.
- Emails are sent **after** the save, **only for appointments in the future** (a cancelled past appointment needs no notice). An email failure does not undo the cancellation.
- **Dates can be in the past** (user's decision): the boss may record a sick day afterwards (sick on 24/11, entered on 25/11 with date 24/11). Past `Booked` appointments in the range become `Cancelled` (they didn't happen). No check against today.
- Validation: `EndDate >= StartDate` → 400 (in the service, before `CK_TimeOffs_EndDate_StartDate`). `StartDate` and `EndDate` in the **same year** → else 400 (user's decision: 28/12–3/1 is entered as two time offs, 28/12–31/12 and 1/1–3/1). `Reason` optional, max 200. Overlap with another non-deleted time off of the same barber (`a.StartDate <= new.EndDate && a.EndDate >= new.StartDate`, inclusive because the end day counts) → 409.
- **No `PUT`**: only create and delete (`TimeOffCreateDTO`, no `UpsertDTO`). Changing dates can't undo cancelled appointments, so the client deletes and recreates.
- **Soft delete** (user's decision): migration adds `IsDeleted` to `TimeOffs`; `ApplyAuditInfo` handles `Remove()` automatically. Deleting does **not** restore cancelled appointments, it only frees the days for new bookings. `!IsDeleted` in every `TimeOffs` query, **including the existing time-off check in `AvailabilityService`** (otherwise a deleted time off keeps blocking bookings).
- Endpoints (`TimeOffsController`):
  - Nested `api/v1/barbers/{barberId:guid}/time-offs`: `GET` (barber's list, fixed sort by `StartDate`, no pagination), `GET {id:guid}`, `POST`, `DELETE`. `BarberId` from the URL, not in the DTO.
  - Global `GET /api/v1/time-offs?year=` (absolute route): all barbers, **filtered by year instead of pagination** (user's decision: ~10–30 rows per year). `year`: `[FromQuery, BindRequired, Range(2000, 2100)]` (missing/out of range → 400). A time off is always inside one year, so the filter is `StartDate >= 1/1/year && StartDate <= 31/12/year` (`DateOnly` has no time part, so `<=` leaves no gap, unlike `DateTime`; sargable). Client-chosen sort via enum `TimeOffSortBy` (`StartDate = 1`, `EndDate = 2`, `Lastname = 3`; no `Barber` prefix because only barbers have time off), default `StartDate` (chosen in the service), **no `descending`**, `ThenBy(t => t.Id)` tie-breaker (stable order). Barber sort uses `OrderBy(t => t.Barber.Lastname)` (EF joins in SQL).
- Controller routes: class route is the nested one; only `GetAll` has the absolute route `/api/v1/time-offs` (the class route follows where most actions live). `CreatedAtAction` passes `new { barberId, id }` (both route values are needed, or link generation fails → 500).
- The "cancel appointment and notify" logic is written once and reused.

## Settings (appsettings, Options pattern)

```json
"Booking": { "MaxDaysAhead": 14, "MinMinutesAhead": 30 },
"Email": { "Host": "sandbox.smtp.mailtrap.io", "Port": 587, "FromAddress": "no-reply@barbershop.test", "FromName": "BarberShop" }
```
- `Email:Username` / `Email:Password` are in User Secrets (class `Configuration/EmailOptions`, see step 5).
- Class `Configuration/BookingOptions`: properties `MaxDaysAhead`, `MinMinutesAhead` (from appsettings, via `IOptions<BookingOptions>`) and the constant `const int SlotMinutes = 15` (not read from appsettings, binding ignores `const`).
- Registered with `AddOptions<BookingOptions>().Bind(...).ValidateDataAnnotations().ValidateOnStart()` and `[Range]` on the properties (fail fast).
- `appsettings.Development.json` contains only what differs (e.g. `MinMinutesAhead: 0`).
- "Now" and "today" are calculated in Greek time, not server time.

## Database and secrets

- **SQL Server 2022** in Docker (`barbershop-db`, port 1433, volume `barbershop-data`). The `sa` password is in `.env` (`DB_PASSWORD`), which is not committed.
- Database `Barber`, created by the `InitialCreate` migration.
- **Two accounts (least privilege):**
  - `sa`: only for migrations: `dotnet ef database update --connection "<sa connection string>"`. `migrations add` does not need a connection.
  - `barber`: the API's user, with only `db_datareader` / `db_datawriter` on `Barber`. Connection string in **User Secrets** (`ConnectionStrings:DefaultConnection`).
  - If the volume is deleted, the `barber` user must be recreated.
  - Never call `Database.Migrate()` at startup (`barber` has no DDL rights).
- When the API moves to Docker: `ConnectionStrings__DefaultConnection` as an environment variable in compose. User Secrets stay for F5.

## Stack

- .NET 10, EF Core 10.0.15 (SqlServer + Design), AutoMapper 17 (community license), Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI` only) on top of the built-in OpenAPI document (`/openapi/v1.json`).
- Email via `IEmailService` (MailKit, tested with Mailtrap).
- xUnit for the slot and holiday logic.

## Implementation status

- Models, DbContext (constraints, seed, auditing, soft delete) and migrations `InitialCreate`, `AddAppointmentStartEnd`, `AddTimeOffIsDeleted`: **done and applied**.
- Program.cs: `AddDbContext` (SqlServer), `AddScoped<ITreatmentService, TreatmentService>()`, `AddScoped<IBarberService, BarberService>()`, `AddScoped<ICustomerService, CustomerService>()`, `AddScoped<IWorkingHoursService, WorkingHoursService>()`, `AddScoped<IHolidayService, HolidayService>()`, `AddScoped<IAvailabilityService, AvailabilityService>()`, `AddScoped<IAppointmentService, AppointmentService>()`, `AddScoped<ITimeOffService, TimeOffService>()`, `AddScoped<IEmailService, EmailService>()`, `AddSingleton(TimeProvider.System)`, `AddControllers().AddJsonOptions(JsonStringEnumConverter)` + `ConfigureHttpJsonOptions(JsonStringEnumConverter)` + `ConfigureHttpJsonOptions(NumberHandling = Strict)`, `AddAutoMapper(cfg => cfg.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"], typeof(MapperConfig))`, `AddExceptionHandler<GlobalExceptionHandler>`, `AddProblemDetails` (before `Build()`), `AddOptions<BookingOptions>().Bind().ValidateDataAnnotations().ValidateOnStart()` (same for `EmailOptions`), `UseExceptionHandler()`, `MapOpenApi()` + `UseSwaggerUI` (`/swagger`, Development only).
- Exceptions and GlobalExceptionHandler: done.
- `BookingOptions`: `const int SlotMinutes = 15` plus `MaxDaysAhead`, `MinMinutesAhead` (`[Range]`). `appsettings.json` without `SlotMinutes`.
- AutoMapper 17: profile `Configuration/MapperConfig` (`Treatment → TreatmentReadDTO`, `TreatmentUpsertDTO → Treatment`, `Barber → BarberReadDTO`, `BarberUpsertDTO → Barber`, `Customer → CustomerReadDTO`, `CustomerUpsertDTO → Customer`, `WorkingHours → WorkingHoursReadDTO`, `WorkingHoursUpsertDTO → WorkingHours`, `Appointment → AppointmentReadDTO`, `AppointmentCreateDTO → Appointment`, `TimeOff → TimeOffReadDTO`, `TimeOffCreateDTO → TimeOff`). Flattening (`BarberLastname` → `Barber.Lastname`) only works when the navigation is loaded (`Include`, or explicit loading after an insert). Community license key in User Secrets (`AutoMapper:LicenseKey`), read in Program.cs. In Docker: `AutoMapper__LicenseKey` environment variable.
- **Treatments: done.**
  - DTOs: `TreatmentReadDTO` (Id, Name, Description, Price, DurationMin) and `TreatmentUpsertDTO` (validations: Name 2–50, Description ≤ 200, Price 0.01–9999.99, DurationMin `BookingOptions.SlotMinutes`–480).
  - `ITreatmentService` / `TreatmentService`: async CRUD returning DTOs. Private `GetTreatmentAsync` (tracked, `!IsDeleted`, else `EntityNotFoundException`) and `ValidateDuration` (multiple of `SlotMinutes`, else `InvalidArgumentException`). Create uses `Map<Treatment>(dto)`, Update uses `Map(dto, treatment)` without `Update()`. Delete uses `Remove()` (soft delete via `ApplyAuditInfo`). GetAll uses `AsNoTracking()`, no pagination (small bounded catalog).
  - `TreatmentsController` (`api/v1/treatments`): GET all, GET `{id:guid}`, POST → `201 CreatedAtAction`, PUT `{id:guid}` (full replace, not PATCH), DELETE → `204`. Action names without the `Async` suffix. No try/catch or ModelState checks. `ProducesResponseType` only for statuses that can really happen.
  - Build passes with 0 warnings. Endpoints tested manually in Swagger.
- **Barbers: done.**
  - DTOs: `BarberReadDTO` (Id, Firstname, Lastname) and `BarberUpsertDTO` (Firstname, Lastname: required, 2–30). No `CreatedAt`/hire date in the ReadDTO (audit field ≠ business data).
  - `IBarberService` / `BarberService`: same CRUD pattern as Treatments. Private `GetBarberByIdAsync` (tracked, `!IsDeleted`, else 404) and `GetBarberWithTreatmentsAsync` (same, with `.Include(b => b.Treatments)`).
  - Treatment assignment (in `BarberService`, no separate service):
    - `GetBarberTreatmentsAsync`: projection `.Select(b => b.Treatments.Where(t => !t.IsDeleted).ToList())` with `AsNoTracking()`. Missing barber → 404, barber without treatments → `200 []`.
    - `AddTreatmentToBarberAsync`: barber with `Include` first, then the treatment (`!IsDeleted`, else `TreatmentNotFound`). Already assigned → `EntityAlreadyExistsException` (`409 BarberTreatmentAlreadyExists`). Otherwise `barber.Treatments.Add()`, EF inserts the join row.
    - `RemoveTreatmentFromBarberAsync`: treatment taken from the loaded `barber.Treatments` (no extra query). Not assigned → `404 BarberTreatmentNotFound`. Otherwise `Remove()` from the collection, EF deletes the join row (real delete).
    - Strict design (user's decision): repeated assign → 409, repeated unassign → 404. Server state stays idempotent.
    - `ApplyAuditInfo` uses `ChangeTracker.Entries<BaseEntity>()`, so join rows are not touched.
  - `BarbersController` (`api/v1/barbers`): CRUD like Treatments, plus `GET {barberId:guid}/treatments`, `PUT {barberId:guid}/treatments/{treatmentId:guid}` (200 with the barber's treatment list/404/409), `DELETE {barberId:guid}/treatments/{treatmentId:guid}` (204/404). Route token names must match the parameter names.
  - Tested manually in Swagger.
- **Customers: done.**
  - DTOs done: `CustomerReadDTO` (Id, Firstname, Lastname, Email, PhoneNumber) and `CustomerUpsertDTO` (Firstname, Lastname: required, 2–30 · Email: required, `[EmailAddress]`, max 254 · PhoneNumber: required, exactly 10 digits `^[0-9]{10}$`).
  - `ICustomerService` / `CustomerService`: same CRUD pattern as Treatments/Barbers. Private `GetCustomerByIdAsync` (tracked, `!IsDeleted`, else `404 CustomerNotFound`).
    - Email uniqueness checked in the service with `AnyAsync` (→ `EXISTS`), so a duplicate gives `409 CustomerEmailAlreadyExists` instead of a 500 from the `DbUpdateException`. Condition includes `!IsDeleted` (matches the `UQ_Customers_Email` filter).
    - Update: the check also excludes the customer itself (`c.Id != id`), so a PUT that keeps the same email is allowed. Order: load the customer first (404), then the email check (409): "does it exist?" before "is the change allowed?".
    - Race condition (two requests with the same email at the same moment) is accepted: the unique index is the final safety net (→ 500). Not worth catching for customers; booking will catch `DbUpdateException` → 409.
    - `GetAllAsync(pageNumber, pageSize, CustomerSortBy? sortBy, bool descending)` → `PaginatedResult<CustomerReadDTO>`:
      - Base query `AsNoTracking().Where(!IsDeleted)` reused for `CountAsync()` and the page, so count and items always use the same filter.
      - Sorting chosen by the client: enum `Enums/CustomerSortBy` (`Lastname = 1`, `Firstname = 2`, `Email = 3`) acts as the whitelist (undefined value → 400 from model binding). `sortBy` is nullable: the **service** decides the default (`sortBy ?? CustomerSortBy.Lastname`), the controller only passes through what the client sent (user's decision).
      - `switch` → `Expression<Func<Customer, string>> keySelector` → `OrderBy` / `OrderByDescending`, then always `ThenBy(c => c.Id)` as a tie-breaker (stable pages). `Expression`, not `Func`, so EF translates it to SQL `ORDER BY` (a `Func` would load the whole table into memory). `_` arm kept because the switch must be exhaustive (direct C# calls can pass undefined enum values).
      - `Skip((pageNumber - 1) * pageSize).Take(pageSize)`. A page past the end → `200` with empty `Data`.
    - Mappings in `MapperConfig` and registration in Program.cs: done.
  - `CustomersController` (`api/v1/customers`):
    - `GET` (paginated): `[Range(1, 100000)] pageNumber = 1` (max prevents `int` overflow in `(pageNumber - 1) * pageSize`), `[Range(1, 100)] pageSize = 20`, `CustomerSortBy? sortBy = null`, `bool descending = false`, all `[FromQuery]`. `ProducesResponseType` 200 and 400.
    - `GET {id:guid}` (200/404), POST → `201 CreatedAtAction` (201/400/409), PUT (200/400/404/409), DELETE → `204` (204/404).
    - No 400 on actions without body/query: a non-Guid id fails the `:guid` route constraint → 404.
  - Tested manually in Swagger.
- **WorkingHours: done.**
  - DTOs: `WorkingHoursUpsertDTO` (`StartTime`, `EndTime`, `DayOfWeek`: all **nullable + `[Required]`**, because a missing value type would silently become `00:00` / Sunday; `[EnumDataType(typeof(DayOfWeek))]` rejects undefined days). `WorkingHoursReadDTO` (Id, DayOfWeek, StartTime, EndTime, non-nullable). No `BarberId` in either DTO: it comes from the URL. Entity stays non-nullable.
  - `IWorkingHoursService` / `WorkingHoursService` (own service, every method takes `barberId`):
    - `EnsureBarberExistsAsync` (`AnyAsync`, `!IsDeleted`, else `404 BarberNotFound`). No `Include`: barber data is not needed and WorkingHours has its own DbSet.
    - `GetWorkingHoursByIdAsync(barberId, id)`: tracked, filters by **both** `Id` and `BarberId` (a row of another barber → `404 WorkingHoursNotFound`).
    - GetAll: `AsNoTracking`, `Where` then `OrderBy(DayOfWeek)`, no pagination (max 7 rows). Barber without hours → `200 []`.
    - Create: barber check → `ValidateAsync(barberId, dto, excludeId: null)` → `Map` → `wh.BarberId = barberId` → `Add` → save.
    - Update: row (404) → `ValidateAsync(barberId, dto, excludeId: id)` → `Map(dto, wh)` → save.
    - Delete: real delete (no `IsDeleted`).
    - `ValidateAsync` (shared by Create/Update), order: `EndTime > StartTime` (400) → grid `IsOnSlotGrid` (400) → `ShopHours` for that day: no row = shop closed (400), outside Open/Close (400, message in 24h `HH\:mm`) → same barber + same day, excluding `excludeId` (`409 WorkingHoursDayAlreadyExists`). Closed days come from `ShopHours` data, never hardcoded.
    - One row per barber per day (split shifts = breaks, future extension).
  - `WorkingHoursController` (separate controller, route `api/v1/barbers/{barberId:guid}/working-hours`): GET all (200/404), GET `{id:guid}` (200/404), POST → `201 CreatedAtAction` with `new { barberId, id = wh.Id }` (201/400/404/409), PUT (200/400/404/409), DELETE → `204` (204/404).
  - Registered in Program.cs. Tested manually in Swagger.
- **HolidayService: done** (see Holidays). Registered in Program.cs.
- **Unit tests: all services done (102/102 passing).** Coverage (coverlet, `dotnet test --collect:"XPlat Code Coverage"`): services 90.9%, project without generated code (Migrations, `obj`) 74.0%, whole project as reported 22.7%.
  - Classes: `HolidayServiceTests` (17), `AvailabilityServiceTests` (14), `AppointmentServiceTests` (15), `TimeOffServiceTests` (11), `BarberServiceTests` (12), `CustomerServiceTests` (11), `TreatmentServiceTests` (9), `WorkingHoursServiceTests` (13). 100%: Availability, Holiday, Barber, Treatment, WorkingHours; Customer 96.7%, Appointment 88.1%, TimeOff 87.7%.
  - `TestSupport.cs` (shared): `CreateContext()` (InMemory, unique name, `EnsureCreated` → seed), `CreateMapper()` (DI + `AddAutoMapper(typeof(MapperConfig))`, same profile as the API), `AddAppointment(...)` (direct insert, e.g. past appointments; Cancelled has no slots), `At(date, "HH:mm")`, `FixedTimeProvider` (own `TimeProvider` subclass, no NuGet package), `FakeEmailService` (records emails in `Sent`). Classes use `using static BarberShop.Tests.TestSupport;`.
  - Fixed "now" in service tests: Monday 14/12/2026 10:00 Greek time (08:00 UTC). Shop-hours rules rely on the seed (Monday closed, Tuesday 08–18).
  - Not unit-testable: `EmailService` (real SMTP), the `DbUpdateException` 2601 → 409 path (InMemory doesn't enforce unique indexes), controllers / `GlobalExceptionHandler` / `Program.cs` (would need integration tests with `WebApplicationFactory`).
  - Stop the running API before `dotnet test`, or the build can't overwrite `BarberShop.exe` (MSB3027).
  - Project `BarberShop.Tests` (xUnit, net10.0) next to `BarberShop/`, added to `BarberShop.slnx`, references `BarberShop.csproj`. Package `Microsoft.EntityFrameworkCore.InMemory` 10.0.15 (test project only). Run with `dotnet test` or Test Explorer.
  - `HolidayServiceTests`:
    - `GetOrthodoxEaster_ReturnsCorrectDate` (`[Theory]`): 2024 → 5/5 (crosses April → May after +13), 2025 → 20/4, 2026 → 12/4, 2027 → 2/5.
    - `GetMovableHolidays_2026_ReturnsCorrectDatesAndNames` (`[Fact]`): whole list compared (dates, Greek names, order).
    - `IsHolidayAsync_MovableHoliday_ReturnsTrue` (`[Theory]`, the 5 movable dates of 2026).
    - `IsHolidayAsync_FixedHoliday_ReturnsTrue` (`[Theory]`: 1/1, 25/3, 25/12 of 2026, 28/10/2027).
    - `IsHolidayAsync_NormalDay_ReturnsFalse` (`[Theory]`: 15/3, 11/4 (Μεγάλο Σάββατο, not a holiday), 1/7 of 2026).
  - Pure methods and the movable path use `new HolidayService(null!)` (they never reach the context). Database paths use a private `CreateContext()`: EF Core InMemory with a unique name per test (`Guid.NewGuid()`, isolation) + `EnsureCreated()` (applies the `HasData` seed). InMemory ignores constraints/SQL; fine for this lookup.
  - Naming: `MethodName_Scenario_ExpectedResult`.
- **Next: the booking flow** (not separate CRUD entities; one flow over Appointments, Slots, TimeOffs), in this order:
  1. **Available slots** (`AvailabilityService`): **done**. Calculation only, no CRUD. Tested manually in Swagger.
     - `IAvailabilityService`: one method `Task<List<DateTime>> GetAvailableSlotsAsync(Guid barberId, DateOnly date, Guid treatmentId)` → bookable **start times** in Greek local time. No DTO (calculated values, not an entity).
     - DI: `BarberContext`, `IHolidayService`, `IOptions<BookingOptions>` (stored as `.Value`), `TimeProvider` (testable "now"; tests use a fixed fake clock).
     - Rule: checks that **throw** → private helpers (`EnsureBarberExistsAsync`, `GetTreatmentAsync` (`AsNoTracking`), `EnsureBarberOffersTreatmentAsync` (400 `BarberTreatmentInvalidArgument`), `ValidateBookingWindow` (sync, returns earliest start)). Checks that **return an empty list** → inline in the public method (holiday, time off, working hours).
     - Order: 404s → 400s → empty-list checks → calculation.
     - `ValidateBookingWindow`: `TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), "Europe/Athens")` (never a fixed `+2`, because of DST), `DateOnly` comparison, last day included (`> today + MaxDaysAhead` → 400), returns `greekNow + MinMinutesAhead` as `DateTime`.
     - Occupied slots: one query for the **whole day** (`date.ToDateTime(TimeOnly.MinValue)` → `+1 day`, `>=` / `<`), `Select(s => s.Start)`, `ToHashSetAsync()` → `occupiedStarts`. Range on the raw column, so SQL Server seeks on `UQ_Slots_BarberId_Start`. Whole day rather than working/shop hours (user's decision after discussion): same rows, no extra query, no dependency on `WorkingHours`/`ShopHours`.
     - Candidate loop over the barber's **working hours** (never shop hours: that would offer times when the barber isn't working). `for` from `workStart` in `SlotMinutes` steps while `candidate + DurationMin <= workEnd`. Skip `candidate < earliestStart`. `Enumerable.Range(0, slotsNeeded).All(...)` checks that every needed slot is free. Returns `availableStarts` (already sorted, empty list = `200 []`).
     - Frontend (future): shows a 15' grid over `ShopHours`, green = in the returned list, red = everything else. The API only returns free start times (no booked times exposed). The frontend will need a read-only `ShopHours` endpoint then.
     - `AvailabilitiesController` (separate controller, route `api/v1/barbers/{barberId:guid}/available-slots`): one read-only `GET` (200/400/404). Booking is a separate `POST` (a GET never changes data).
       - `date` and `treatmentId`: `[FromQuery, BindRequired]`. A missing value → automatic 400 instead of a silent default (`0001-01-01` / `Guid.Empty` → misleading 400/404). `[BindRequired]`, not `[Required]`: `[Required]` checks for null, and a non-nullable value type is never null.
       - `date` is sent as `yyyy-MM-dd` (ISO 8601). Query strings are parsed with the invariant culture, so `01/12/2026` would silently mean 12 January.
       - Response: `List<DateTime>` in ISO 8601 (`2026-12-01T10:00:00`). Seconds are kept on purpose: hiding them is the frontend's job, and the client can send the same value back when booking.
     - Comes first because booking reuses the same checks (never trust the client).
  2. **Booking: done.** Tested manually in Swagger.
     - `AppointmentCreateDTO`: `BarberId`, `CustomerId`, `TreatmentId`, `Start` with the C# **`required` keyword**, non-nullable (user's decision). System.Text.Json rejects a missing property → automatic 400 from `[ApiController]`. No `[Required]` (it only checks null, so it's useless on non-nullable value types). No `Id`, no `Status`. `CreateDTO`, not `UpsertDTO` (no `PUT` for appointments).
       - Known difference: `WorkingHoursUpsertDTO` still uses nullable + `[Required]`.
     - `AppointmentReadDTO`: `Id`, `BarberId`, `CustomerId`, `TreatmentId`, `Start`, `End`, `Status`, plus `BarberFirstname`, `BarberLastname`, `CustomerFirstname`, `CustomerLastname`, `TreatmentName` (added 2026-12-03, AutoMapper flattening). Every read query uses `Include(Barber/Customer/Treatment)` + `Map`; `CreateAsync` loads the three navigations after the save with `_context.Entry(appointment).Reference(...).LoadAsync()` (user's decision: return via mapping, not via `GetByIdAsync` or `ProjectTo`).
     - `IAppointmentService` / `AppointmentService` (DI: `IMapper`, `BarberContext`, `IAvailabilityService`, `TimeProvider`):
       - `CreateAsync`, in order: `EnsureCustomerExistsAsync` (404, first because 404s come before 400s) → `GetAvailableSlotsAsync(...)` + `Contains(dto.Start)` (else `409 SlotConflict`; reuses every availability check, no copy) → `DurationMin` with `Select` + `SingleAsync` (not `OrDefault`: a missing row here is a bug, and `0` would silently create an appointment with no slots) → map (`Start` by convention) + `End = Start + DurationMin` → **customer overlap check** → one `Slot` per 15' added to `appointment.Slots` (EF sets `AppointmentId`) → `Add` + one `SaveChangesAsync` (one transaction) inside `try/catch (DbUpdateException) when SqlException 2601` → `409 SlotConflict` ("no longer available").
       - Customer overlap check (added 2026-12-03): a customer can't have two overlapping `Booked` appointments (e.g. barber A and barber B at the same time). `AnyAsync` on same `CustomerId`, `Status == Booked`, `a.Start < newEnd && a.End > newStart` (strict, so back-to-back is allowed) → `409 CustomerConflict`. Service check only, no DB constraint: the race (same customer, two requests in the same milliseconds) is accepted, like the customer email.
       - `GetByIdAsync`: `AsNoTracking` + `Include` of the three navigations (for the names). Returns **every status, including Cancelled** (user's decision: the client should see it was cancelled and when).
     - `AppointmentsController` (`api/v1/appointments`): `GET {id:guid}` (200/404), `POST` → `201 CreatedAtAction` (201/400/404/409).
  3. **Cancel / complete / day lists: done.** Tested manually in Swagger.
     - Endpoints: `POST /api/v1/appointments/{id}/cancel` and `.../complete` (action endpoints, not `DELETE`: the appointment still exists; not `PATCH` status: the server decides, the client doesn't choose the status).
     - `AppointmentService` uses `TimeProvider` for Greek "now" (`Europe/Athens`).
     - `CancelAsync(id)`: only `Booked` **and** `Start` in the future, else 409 (separate codes/messages for wrong status and wrong time). `Status = Cancelled` + slots deleted (tracked, `Include(Slots)`), one `SaveChanges`. 404 before 409.
     - `CompleteAsync(id)`: only `Booked` **and** `Start` already passed, else 409. `Status = Completed`, slots stay. `Start`, not `End` (user's decision): a treatment can finish early, and there is no window where neither cancel nor complete is possible.
     - Both return `200` + `AppointmentReadDTO`.
     - `GetByBarberAndDateAsync(barberId, date)`: all statuses, sorted by `Start`. Barber check first (404), so an unknown barber doesn't get `200 []`.
     - `GetByDateAsync(date)`: the whole shop's appointments for one day, all statuses, sorted by `Start` then `BarberId`. No 404 check (no id to validate), so `200 []` means no appointments.
     - Day filter: half-open range on `Start` (`>= date 00:00`, `< next day 00:00`), computed before the query (sargable). `AsNoTracking` + `Include` of the three navigations (names).
     - `AppointmentsController`: `GET ?date=` (200/400), `GET /api/v1/barbers/{barberId:guid}/appointments?date=` (200/400/404, **absolute route** with leading `/`, kept in `AppointmentsController` so all `IAppointmentService` actions stay together), `POST {id:guid}/cancel` and `/complete` (200/404/409, no 400: no body/query). `date` is `[FromQuery, BindRequired]`.
  4. **TimeOff: done.** Tested manually in Swagger (CRUD, 400/404/409 cases, `Location` header, cancellation of `Booked` appointments only, availability `[]` during the time off and free again after delete).
     - DTOs `TimeOffCreateDTO` (`required` StartDate/EndDate, `Reason` ≤ 200) and `TimeOffReadDTO` (Id, StartDate, EndDate, Reason, BarberId, BarberFirstname, BarberLastname).
     - `ITimeOffService` / `TimeOffService` (DI: `IMapper`, `BarberContext`): `CreateAsync`, `DeleteAsync`, `GetByIdAsync`, `GetByBarberAsync`, `GetAllAsync(year, sortBy)`. Every barber-scoped method runs `EnsureBarberExistsAsync` first and filters by both `Id` and `BarberId`.
     - `CreateAsync` order: barber 404 → `EndDate < StartDate` 400 → different years 400 → overlap 409 (`AnyAsync`, inclusive) → load the barber's `Booked` appointments with `Include(Slots)` (tracked) where `Start >= StartDate 00:00 && Start < (EndDate + 1 day) 00:00` (half-open, computed before the query) → `Cancelled` + `RemoveRange(Slots)` for each → `Add` time off → one `SaveChangesAsync` → explicit load of `Barber` → `Map`.
     - `GetAllAsync`: base `IQueryable`, then a `switch` expression returning `IOrderedQueryable<TimeOff>` (sort keys have different types, `DateOnly` vs `string`, so no single `keySelector`), then `ThenBy(Id)`.
     - `AvailabilityService` time-off check now has `!t.IsDeleted`.
     - `TimeOffsController`: `GET` (200/404), `GET {id:guid}` (200/404), `GET /api/v1/time-offs?year=&sortBy=` (200/400), `POST` → `201 CreatedAtAction` (201/400/404/409), `DELETE {id:guid}` → `204` (204/404). Registered in Program.cs.
     - "Cancel" logic stays duplicated on purpose (`CancelAsync` and `TimeOffService.CreateAsync` both set `Cancelled` + `RemoveRange`): each place has its own email and rules, and a shared method would be an extra abstraction for two lines. Working hours don't cancel (see Design decisions).
  5. **Emails: done.** Tested with Mailtrap. Text in English, plain text.
     - `Configuration/EmailOptions` (`Host`, `Port`, `Username`, `Password`, `FromAddress`, `FromName`, `[Required]`/`[Range]`/`[EmailAddress]`, `= null!`), registered like `BookingOptions` (`ValidateOnStart`). Host/port/from in `appsettings.json` (`"Email"`), username/password in User Secrets (`Email:Username`, `Email:Password`).
     - `IEmailService.SendAsync(toAddress, toName, subject, body)` / `EmailService` (MailKit **5.1**): `MimeMessage` → `SmtpClient` Connect (`StartTls`, 587) / Authenticate / `SendAsync(new SendRequest(message))` / Disconnect. MailKit 5 takes an `ISendRequest`, not a `MimeMessage` (MailKit 4 has vulnerabilities, so not used).
     - Failure: caught in `EmailService`, `LogError`, not rethrown. The booking/cancellation is already saved; an email failure never fails the request.
     - Always sent **after** `SaveChangesAsync`. Texts are built in the calling service (private `Send...EmailAsync(Appointment)`), with `$"""` raw strings and `dd/MM/yyyy` / `HH:mm` + `InvariantCulture`.
     - `AppointmentService`: confirmation in `CreateAsync`, cancellation in `CancelAsync`. `TimeOffService` (now also takes `IEmailService`, `TimeProvider`; query also `Include`s Customer/Barber/Treatment): "barber unavailable" email only for cancelled appointments with `Start > greekNow`. No email on complete or on working-hours changes.
     - Known trade-off: emails are sent inside the request (the client waits). Production would use a background queue.
  - Slots have **no endpoints of their own**: created only by booking, deleted only by cancellation.
  - Step 1 can start now: TimeOffs and Slots tables exist but are empty, so at first all free slots within working hours are returned.
- **Git:** repo initialised on `main`, remote `git@github.com:antonopoulosg97/BarberShop.git`. `.gitignore` excludes `.env`, `bin/`, `obj/`, `.vs/`, `*.user`, `*.suo`, `TestResults/`. `README.md` says the project is a work in progress, lists features as ✅ done / 🚧 in progress, and states that there is no login on purpose. Keep the README's feature list in sync as steps are finished.
  - Commits on `main`: `Initial commit`, booking (step 2), cancel/complete/day lists (step 3), names in appointment responses + time off (step 4), strict OpenAPI numbers + time off tested, emails (step 5), README final. Pushed to `origin/main` (2026-12-14); `main` tracks `origin/main`.

## Open questions

- None.

## Future extensions (not now)

Login/JWT, multiple treatments per appointment, half days off, extraordinary closures (ShopClosure), breaks, Docker for the API, frontend.
