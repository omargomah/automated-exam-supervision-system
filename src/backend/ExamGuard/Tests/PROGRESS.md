# Test Suite Progress

## Completed Layers
- [x] **Step 1: Project Setup & Relocation** — `Domain.UnitTests`, `Application.UnitTests`, `Infrastructure.UnitTests`, `Api.UnitTests`, `MapsterTestFixture` (Application & API), `FixedTimeProvider`, relocated both misplaced files from `Architecture/`.
- [x] **Domain.UnitTests** — Entities, ValueObjects, Shared (`207` tests).
- [x] **Application.UnitTests** — `ValidationBehaviors`, `RegisterMapsterConfigurationsOfApplicationLayer`, all command/query/notification handlers, all 20 FluentValidation validators (`157` tests).
- [x] **Infrastructure.UnitTests** — `Sha256ApiKeyHasher`, `TelemetryAlertClassifier`, `IdentityService` (incl. `RefreshTokenAsync` cases), `UnitOfWork`, `Repository<T>`, and custom repository queries via SQLite in-memory (`33` tests).
- [x] **Api.UnitTests** — `ClaimsPrincipalExtensions`, `GlobalExceptionHandler`, `RegisterMapsterConfigurationsOfAPILayer`, `SignalRAlertNotifier`, `SignalRExamSessionNotifier`, `AlertHub`, `ExamSessionHub`, `ExamSessionExpiryBackgroundService`, `ExamSessionStartBackgroundService`, all 8 controllers (`46` tests).
- [x] **Architecture** — 5 layer dependency rules + 5 naming/handler/validator/controller/repository rules (`10` tests).

## Not Tested / Deferred (with reason)
- `Infrastructure/Services/CloudinaryService.cs` — constructs `new Cloudinary(...)` directly (no interface/wrapper).
- `Infrastructure/Services/EmailService.cs` — constructs `new SmtpClient()` directly (no interface/wrapper).
- EF Configurations / Migrations / Seeders / Options / DTOs / Constants — pure schema/data/configuration declarations.

## SQL Server vs SQLite Notes
The following repository behaviors should also be verified against SQL Server in integration tests:
- Check constraints using `LEN(...)` (shimmed via custom SQLite scalar function in `SqliteDbContextFactory`).
- `TryStartSessionAsync` and `DeleteRefreshTokensByUserIdAsync` (`ExecuteUpdateAsync` / `ExecuteDeleteAsync` SQL generation & concurrency behavior).
- `GetIdsOfAllProctorsAsync` (collation/case sensitivity on `NormalizedName` and `Email` / `Name` string comparisons).
- Concurrency tokens (`rowversion` / `DbUpdateConcurrencyException`) in `UnitOfWork.SaveChangesAsync`.
- TPC inheritance mappings (`AlertEvent` -> `CameraAlert`/`TelemetryAlert`, `Device` -> `Camera`/`TelemetryNode`).
