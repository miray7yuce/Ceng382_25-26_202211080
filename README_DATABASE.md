# Database Setup – CateringApp (Yummy-Yey)

Two options are available. **Option A** is recommended because EF Core manages
the schema automatically; **Option B** is useful when you want a clean database
without installing .NET tooling.

---

## Option A — EF Core migrations (recommended)

### Prerequisites
- .NET 10 SDK installed
- SQL Server or LocalDB running
- `dotnet-ef` tool installed globally:
  ```
  dotnet tool install --global dotnet-ef
  ```

### Steps

1. Set the connection string in `CateringApp/appsettings.json` (see format below).
2. From the repository root, run:
   ```
   dotnet ef database update --project CateringApp
   ```
   This applies all three migrations in order:
   - `20260417125247_InitialCreate` – all base tables
   - `20260518090054_AddCategoryToCaterer` – adds `Category` column to `Caterers`
   - `20260518093047_AddChatMessages` – adds `ChatMessages` table

3. Start the application. On first run, `RoleSeeder` automatically creates the
   three roles (`Admin`, `Caterer`, `User`) and the default admin account
   (`admin@yummyyey.com` / `Admin123!`).

---

## Option B — Run `database_setup.sql` directly

Use this when you want to create the database without the .NET SDK.

### SQL Server Management Studio (SSMS)

1. Open SSMS and connect to your SQL Server instance.
2. Open `database_setup.sql` (File → Open → File…).
3. Click **Execute** (F5).

The script creates `CateringAppDb`, all 16 tables, every index, all foreign-key
constraints, and inserts the three seed roles. It also writes the three migration
IDs into `__EFMigrationsHistory` so that running `dotnet ef database update`
afterwards is a no-op.

### sqlcmd (command line)

```
sqlcmd -S (localdb)\mssqllocaldb -i database_setup.sql
```

Replace `(localdb)\mssqllocaldb` with your server name as needed.

> **Admin account** – the default admin user (`admin@yummyyey.com`) is created
> by the application's `RoleSeeder` on first startup, because ASP.NET Identity
> must hash the password at runtime. Start the app at least once after running
> the SQL script to complete the seed.

---

## Connection string format

In `CateringApp/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CateringAppDb;Trusted_Connection=True;MultipleActiveResultSets=true"
}
```

| Scenario | Server value |
|---|---|
| LocalDB (default) | `(localdb)\\mssqllocaldb` |
| SQL Server Express | `localhost\\SQLEXPRESS` |
| Full SQL Server | `localhost` or `YOUR_SERVER_NAME` |
| SQL Server with port | `localhost,1433` |
| SQL auth (no Windows auth) | Replace `Trusted_Connection=True` with `User Id=sa;Password=…` |

---

## Verifying the setup

Run these queries in SSMS or sqlcmd after setup:

```sql
USE CateringAppDb;

-- Should return 16 rows (all application tables + EF history table)
SELECT name FROM sys.tables ORDER BY name;

-- Should return 3 rows: Admin, Caterer, User
SELECT Name, NormalizedName FROM AspNetRoles;

-- Should return 3 rows after first app startup
SELECT MigrationId FROM __EFMigrationsHistory;
```

If you used Option A (EF migrations), all three checks should pass immediately.  
If you used Option B (SQL script), the `__EFMigrationsHistory` rows are present
but the admin user row in `AspNetUsers` will not appear until the application
runs for the first time.
