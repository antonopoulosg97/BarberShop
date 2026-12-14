# BarberShop – Booking API

ASP.NET Core Web API (.NET 10) for booking appointments at a barbershop.

## Features
- CRUD for barbers, customers, treatments and barber working hours ✅
- Greek public holidays (fixed + movable, calculated from Orthodox Easter) ✅
- Available slot calculation (15-minute grid) ✅
- Appointment booking without double bookings (enforced by a unique index) ✅
- Appointment cancellation / completion ✅
- Barber time off (cancels affected appointments) ✅
- Confirmation / cancellation emails (MailKit, tested with Mailtrap) ✅

## Tech stack
.NET 10 · ASP.NET Core (controllers) · EF Core 10 · SQL Server 2022 (Docker) · AutoMapper · Swagger UI · xUnit

## Design notes
- **No authentication on purpose.** Login/JWT is shown in another project; this one focuses on the booking logic. Guid ids are used to make ids hard to guess (IDOR).
- Controller → Service → DbContext (no repository layer: the DbContext is already a Unit of Work).
- Soft delete for barbers, customers and treatments; automatic audit fields (`CreatedAt`, `UpdatedAt`).
- Errors returned as `ProblemDetails` through a global exception handler.
- The API connects with a least-privilege database user (read/write only); migrations run separately with an admin account.

## Running locally
1. Copy `.env.example` to `.env` and set a password.
2. Start the database: `docker compose up -d`
3. Apply migrations (as `sa`): `dotnet ef database update --connection "<sa connection string>"`
4. Set the API's connection string in User Secrets (`ConnectionStrings:DefaultConnection`) the AutoMapper license key (`AutoMapper:LicenseKey`) and the SMTP credentials (`Email:Username`, `Email:Password`, e.g. a Mailtrap sandbox inbox).
5. Run the API and open `/swagger`.

## Tests
`dotnet test`

102 xUnit tests cover the business rules of every service (slot calculation, booking, cancellations, time off, holidays, validation), using an in-memory database, a fixed clock and a fake email service. Line coverage of the services: ~91%.
