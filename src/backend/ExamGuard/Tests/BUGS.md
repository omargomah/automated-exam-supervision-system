# Known Bugs & Open Questions

## Fixed Bugs
1. **`Entity.operator ==`** (`Domain/Entities/Entity.cs`) — returned `false` when both sides were `null`. Fixed and verified.
2. **`ApplicationUser.Create`** (`Domain/Entities/ApplicationUser.cs`) — did not validate/trim `fName` and `lName` like `UpdateProfile`. Fixed and verified.
3. **`RegisterExamAdminCommandHandler`** (`Application/Auth/RegisterExamAdminCommand/RegisterExamAdminCommandHandler.cs`) — threw `NullReferenceException` when `SaveChangesAsync() == 0`. Fixed and verified.
4. **`CreateUserCommandHandler`** (`Application/Auth/CreateUserCommand/CreateUserCommandHandler.cs`) — returned `deleteResult.Error!` (`null`) when domain user creation failed and rollback succeeded. Fixed and verified.
5. **`IdentityService.RefreshTokenAsync`** (`Infrastructure/Services/IdentityService.cs`) — sent theft warning for normally expired tokens instead of revoked tokens. Fixed and verified.
6. **`Classroom.Create` / `Classroom.Update`** (`Domain/Entities/Classroom.cs`) — `Create` lacked validation and `Update` lacked `MaxCapacity` check. Fixed and verified with shared `Validate` helper using `Classroom.InvalidCapacity`.
7. **`Error.Equals`** (`Domain/Shared/Error.cs`) — compared `other.Message == other.Message`. Fixed and verified.
8. **`IngestTelemetryCommandHandler`** (`Application/TelemetryCommandsAndQueries/Commands/IngestTelemetry/IngestTelemetryCommandHandler.cs`) — cooldown check used `DateTime.UtcNow`. Fixed and verified.
9. **`CancellationToken` forwarding** — forwarded `cancellationToken` across `CreateUserCommandHandler`, `RegisterExamAdminCommandHandler`, `CreateExamSessionCommandHandler`, `LoginCommandHandler`, `ConfirmEmailCommandHandler`, `IIdentityService` (`LoginUserAsync`, `ConfirmEmailAsync`), `IdentityService` (`LoginUserAsync`, `ConfirmEmailAsync`, `RefreshTokenAsync`, `ResetPasswordAsync`, `LogoutAsync`), and `IRefreshTokenRepository`/`RefreshTokenRepository` (`DeleteRefreshTokensByUserIdAsync`).
10. **Deterministic `DateTime? utcNow` support in Domain entities** — added optional `DateTime? utcNow = null` (defaulting to `DateTime.UtcNow`) to `AlertEvent.Review`, `AuditLog.Create`, `Device.UpdateStatus`, `Device.RecordHeartbeat`, `Camera.Create`, `Camera.Calibrate`, `TelemetryNode.Create`, `CameraAlert.Create`, `TelemetryAlert.Create`, `RefreshToken.Create`, `RefreshToken.Revoke`, plus `RefreshToken.IsExpiredAt(DateTime utcNow)` and `RefreshToken.IsActiveAt(DateTime utcNow)`.

---

## Remaining Known Bugs
None. All tracked items have been resolved.
