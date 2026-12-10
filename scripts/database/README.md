# HMS Database Scripts & Migration Instructions

## Policy
- **Target Database:** `HMS` on `(localdb)\MSSQLLocalDB`
- **Never** automatically drop, delete, or recreate the existing `HMS` database.
- All schema changes are managed incrementally through EF Core Code First migrations in `src/HMS.Infrastructure/Persistence/Migrations`.

## Common EF Core Commands (Run from Repository Root)

1. **Add a migration:**
   ```powershell
   dotnet ef migrations add <MigrationName> --project src\HMS.Infrastructure --startup-project src\HMS.API --output-dir Persistence\Migrations
   ```

2. **Apply pending migrations to LocalDB (`HMS`):**
   ```powershell
   dotnet ef database update --project src\HMS.Infrastructure --startup-project src\HMS.API
   ```

3. **Generate an idempotent SQL deployment script:**
   ```powershell
   dotnet ef migrations script --idempotent --project src\HMS.Infrastructure --startup-project src\HMS.API --output scripts\database\HMS_Idempotent.sql
   ```
