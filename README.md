# VCI Integrated Administrative Management System (VCI-IAMS)

## Phase 1: Accounting & Financial Management - Chart of Accounts & Fiscal Periods

### Overview
This is the first implementation phase of the VCI-IAMS project for Valencia Colleges (Bukidnon), Inc. This phase establishes the foundational accounting structures including Chart of Accounts and Fiscal Periods management.

### Technology Stack
- **Backend**: C# / ASP.NET Core 8.0 MVC
- **Database**: MySQL 8.0+
- **ORM**: Entity Framework Core 8.0
- **Data Access**: Dapper (for stored procedures)
- **UI Framework**: Bootstrap 5 (responsive web design)

### Project Structure
```
VCI-IAMS/
├── Database/
│   ├── 01_CreateDatabase.sql          - Database creation
│   ├── 02_CreateCoreTables.sql        - Core/shared tables
│   ├── 03_CreateAccountingTables.sql  - Accounting specific tables
│   ├── 04_CreateStoredProcedures.sql  - CRUD stored procedures
│   ├── 05_CreateFunctionsAndViews.sql - Database functions and views
│   └── 06_SeedData.sql                - Initial seed data
└── src/
    └── VCIIAMS.Web/
        ├── Controllers/               - MVC Controllers
        ├── Models/                    - Entity models
        ├── Services/                  - Business logic layer
        ├── Data/                      - DbContext
        └── Views/                     - Razor views
```

### Database Setup

#### 1. Create the MySQL database
For a fresh installation, run the entire `Database/MySQL_Migration.sql` script once
using a MySQL 8.0 client that supports `DELIMITER` (such as MySQL Workbench). The
`vciiams` database must not already exist. Stop on the first SQL error; do not use
the client's force/continue-on-error option. If installation fails, investigate
the partial database before retrying. Do not run this installer on an existing
installation.

The installer includes the access-control and user-creation schema and permission
baseline. It seeds essential account types, journal types, roles, and an admin
account, but no departments, chart of accounts, or accounting balances. Configure
the real chart and departments before use. The installer does not change MySQL
global settings; a DBA must ensure that the deployment account can create the
database, tables, views, and stored routines, including when binary logging is enabled.

`Database/10_AccessControl.sql` and `Database/11_UserCreation.sql` are separate
upgrades for compatible existing installations, not additional steps for a fresh
install. Back up and verify the existing schema first. The access-control upgrade
preserves users and role assignments but replaces permission mappings for this
application's codes with the baseline.

#### 2. Default Admin Credentials
The initial username is `admin`; it has no usable password until set using the
password-reset command below. Its email is a placeholder and must be updated for
the deployment.

### Features Implemented

#### Chart of Accounts Management
✅ Hierarchical account structure with parent-child relationships  
✅ Account type classification (Asset, Liability, Equity, Revenue, Expense)  
✅ Header accounts for grouping and detail accounts  
✅ Opening balance tracking  
✅ Complete CRUD operations via stored procedures  
✅ Audit logging for all changes  

#### Fiscal Periods Management
✅ Fiscal year creation with automatic period generation  
✅ Monthly, quarterly, and custom period support  
✅ Period opening and closing functionality  
✅ Date range validation and overlapping prevention  
✅ Complete CRUD operations via stored procedures  
✅ Audit logging for all changes  

#### Trial Balance
The Trial Balance report summarizes posted journal lines through the selected entry
date, including reversed original entries and their posted reversals. Account links
open the General Ledger with the same cutoff date. Chart-of-accounts opening balance
fields are not included; record opening balances as balanced journal entries to
include them in the ledger and report.

#### Trial Balance snapshots

For existing installations without snapshots, select the existing MySQL database
in MySQL Workbench and run `Database/09_TrialBalanceSnapshots.sql`. New installations
already receive the snapshot tables and triggers from `Database/MySQL_Migration.sql`.
The migration account needs permission to create tables and triggers. Back up the
database before applying schema changes.

The live Trial Balance can be saved as a new snapshot version for its as-of date.
The save recalculates from the current posted journal lines, capturing account
names, balances and journal details together. Saved snapshots and their approvals
cannot be changed through the application or ordinary SQL updates/deletes; database
administrators can alter schema and privileges and must be controlled separately.
Viewing snapshots requires trial-balance view permission; saving and approving
require their respective snapshot permissions. In the baseline, Super Admin,
Finance Director, Chief Accountant, and Senior Accountant may save; only the first
three may approve. Approval requires a different user from the creator and a
non-empty, balanced snapshot. Active role permissions are checked on each request.
Create and assign another authorized user before attempting approval if necessary.

For integration checks, run the following from the repository root with a MySQL
connection to a database containing the application tables:

```powershell
$env:VCIIAMS_SNAPSHOT_TEST_CONNECTION = '<test server connection string>'
dotnet run --project tests\VCIIAMS.SnapshotTests -- --create-and-drop-test-database
```

The test user needs permission to create and drop a temporary database and create
tables and triggers. Tests copy table structures, not data, and remove their
randomly named test database afterward. If the test process is forcibly stopped,
an administrator may need to remove its `vci_tb_test_` database.

### Running the Application

#### Authentication

The login page uses the MySQL `Users` table and ASP.NET Core Identity password hashes.
Set the initial admin password (or reset an existing user's password) by running
this from `src/VCIIAMS.Web` with the intended database connection configured:

```powershell
dotnet run -- --reset-password admin
```

Enter and confirm a password of at least 12 characters in the interactive terminal.
Use HTTPS when signing in. Existing user accounts can request roles from **My Access
Requests**. Only an existing Super Admin can approve or reject requests; approval
creates the user's role assignment. Super Admin access itself can only be approved
by a different existing Super Admin.

Pages and actions are checked against active role permissions on each request.
Auditors have read-only accounting access. Cashier and Department Head roles have
dashboard-only access because their dedicated workflows and department-level data
scoping are not present.
Super Admins can use **Create User** to provision a roleless account with a temporary
password. Share that password securely; the user must change it at first sign-in and
sign in again before requesting roles. Self-registration is not provided. Super Admins
can revoke role assignments with a recorded reason; the last active Super Admin cannot
be revoked. The user-creation migration grants `USER_CREATE` to the active installation's
`Super Admin` role; confirm that role exists before running it and check the migration's
final result. Restart the application after applying the migration.

Database role assignments and permission mappings are read live. Login attempt rate
limiting and automatic account lockout are not implemented. Remove the login form's
prefilled credentials before deployment.

#### Prerequisites
- .NET 8.0 SDK
- MySQL 8.0+
- Visual Studio 2022 or VS Code

#### Steps
1. Run `MySQL_Migration.sql` once on a server without a `vciiams` database
2. Update connection string in `appsettings.json`
3. Run `dotnet restore` in the src/VCIIAMS.Web folder and set the admin password as above
4. Run `dotnet run` to start the application
5. Navigate to `https://localhost:5001`

#### Access from the local network

Stop the local instance and run `dotnet run --launch-profile LAN` from
`src/VCIIAMS.Web`. Other devices can connect to `https://<server-ip>:5001`;
port 5000 redirects to HTTPS. The Windows firewall must allow inbound TCP ports
5000 and 5001 from the local network. The development HTTPS certificate is for
localhost and will not be trusted for the server IP on other devices; use a
certificate trusted by those devices and matching the server name for secure access.
The LAN profile exposes the app to the network; use a trusted certificate and
appropriate network restrictions.

---

**Project**: VCI-IAMS  
**Client**: Valencia Colleges (Bukidnon), Inc.  
**Phase**: 1 - Accounting & Financial Management  
**Version**: 1.0.0  
**Date**: August 2026
