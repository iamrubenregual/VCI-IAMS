using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VCIIAMS.Web.Controllers;
using VCIIAMS.Web.Data;
using VCIIAMS.Web.Security;
using VCIIAMS.Web.Services;

if (args.Length != 1 || args[0] != "--create-and-drop-test-database")
    throw new InvalidOperationException("Set VCIIAMS_SNAPSHOT_TEST_CONNECTION and pass --create-and-drop-test-database. The connection must point to a MySQL server and an existing database whose table structures can be copied.");
var connectionString = Environment.GetEnvironmentVariable("VCIIAMS_SNAPSHOT_TEST_CONNECTION")
    ?? throw new InvalidOperationException("VCIIAMS_SNAPSHOT_TEST_CONNECTION is required.");
var original = new MySqlConnectionStringBuilder(connectionString);
if (string.IsNullOrWhiteSpace(original.Database))
    throw new InvalidOperationException("The connection must name the source database.");
var root = new DirectoryInfo(Directory.GetCurrentDirectory());
while (root != null && !File.Exists(Path.Combine(root.FullName, "Database", "09_TrialBalanceSnapshots.sql")))
    root = root.Parent;
if (root == null)
    throw new InvalidOperationException("Repository root not found.");
var testDatabase = "vci_tb_test_" + Guid.NewGuid().ToString("N");
var test = new MySqlConnectionStringBuilder(connectionString) { Database = testDatabase };
var admin = new MySqlConnectionStringBuilder(connectionString) { Database = "" };
var created = false;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
static async Task Execute(MySqlConnection connection, string sql)
{
    await using var command = new MySqlCommand(sql, connection);
    await command.ExecuteNonQueryAsync();
}
static async Task Migrate(MySqlConnection connection, string path)
{
    var delimiter = ";";
    var statement = new StringBuilder();
    foreach (var raw in await File.ReadAllLinesAsync(path))
    {
        var line = raw.Trim();
        if (line.Length == 0 || line.StartsWith("--")) continue;
        if (line.StartsWith("DELIMITER ", StringComparison.OrdinalIgnoreCase))
        {
            Check(statement.Length == 0, "Incomplete migration statement");
            delimiter = line["DELIMITER ".Length..].Trim();
            continue;
        }
        statement.AppendLine(raw);
        if (line.EndsWith(delimiter, StringComparison.Ordinal))
        {
            var sql = statement.ToString().TrimEnd();
            await Execute(connection, sql[..^delimiter.Length]);
            statement.Clear();
        }
    }
    Check(statement.Length == 0, "Incomplete migration");
}
static ApplicationDbContext Context(string connectionString)
{
    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))).Options;
    return new ApplicationDbContext(options);
}

var freshInstall = (await File.ReadAllTextAsync(Path.Combine(root.FullName, "Database", "MySQL_Migration.sql"))).Replace("\r\n", "\n");
var upgrade = (await File.ReadAllTextAsync(Path.Combine(root.FullName, "Database", "09_TrialBalanceSnapshots.sql"))).Replace("\r\n", "\n").Trim();
Check(freshInstall.Contains(upgrade, StringComparison.Ordinal), "Fresh install snapshot schema differs from the upgrade migration");

await using var adminConnection = new MySqlConnection(admin.ConnectionString);
await adminConnection.OpenAsync();
try
{
    await Execute(adminConnection, $"CREATE DATABASE `{testDatabase}` CHARACTER SET utf8mb4");
    created = true;
    await using var connection = new MySqlConnection(test.ConnectionString);
    await connection.OpenAsync();
    foreach (var table in new[] { "Users", "Roles", "UserRoles", "Permissions", "RolePermissions", "ChartOfAccounts", "JournalEntries", "JournalEntryLines", "Departments" })
    {
        var escapedSource = original.Database.Replace("`", "``");
        await Execute(connection, $"CREATE TABLE `{table}` LIKE `{escapedSource}`.`{table}`");
    }
    var migration = Path.Combine(root.FullName, "Database", "09_TrialBalanceSnapshots.sql");
    await Migrate(connection, migration);
    await Migrate(connection, migration);

    await Execute(connection, """
        INSERT INTO Users (UserId, Username, Email, PasswordHash, PasswordSalt, FirstName, LastName, CreatedBy)
        VALUES (1,'maker','maker@example.invalid','unused','unused','Maker','Test','test'),
               (2,'approver','approver@example.invalid','unused','unused','Approver','Test','test'),
               (3,'reader','reader@example.invalid','unused','unused','Reader','Test','test'),
               (4,'locked','locked@example.invalid','unused','unused','Locked','Test','test'),
               (5,'roleless','roleless@example.invalid','unused','unused','Roleless','Test','test');
        UPDATE Users SET IsLocked=1 WHERE UserId=4;
        INSERT INTO ChartOfAccounts (AccountId, AccountCode, AccountName, AccountTypeId, CreatedBy)
        VALUES (1,'100','Cash',1,'test'),(2,'200','Payable',1,'test');
        INSERT INTO JournalEntries (JournalEntryId,JournalNumber,FiscalPeriodId,EntryDate,JournalEntryTypeId,Description,Status,CreatedBy)
        VALUES (1,'J1',1,'2026-01-01',1,'Original','REVERSED','test'),
               (2,'J2',1,'2026-02-01',1,'Reversal','POSTED','test'),
               (3,'J3',1,'2026-01-01',1,'Draft','DRAFT','test');
        INSERT INTO JournalEntryLines (JournalEntryLineId,JournalEntryId,LineNumber,AccountId,DebitAmount,CreditAmount,Description,CreatedBy)
        VALUES (1,1,1,1,100,0,'Original detail','test'),(2,1,2,2,0,100,'Original detail','test'),
               (3,2,1,1,0,100,'Reversal detail','test'),(4,2,2,2,100,0,'Reversal detail','test'),
               (5,3,1,1,999,0,'Draft detail','test'),(6,3,2,2,0,999,'Draft detail','test');
        """);
    await using var roleCodeCheck = new MySqlCommand("SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=DATABASE() AND table_name='Roles' AND column_name='RoleCode'", connection);
    if (Convert.ToInt32(await roleCodeCheck.ExecuteScalarAsync()) != 0)
        await Execute(connection, "INSERT INTO Roles (RoleId,RoleCode,RoleName,CreatedBy) VALUES (1,'SR_ACCT','Senior Accountant','test'),(2,'CHIEF_ACCT','Chief Accountant','test'),(3,'AUDITOR','Auditor','test')");
    else
        await Execute(connection, "INSERT INTO Roles (RoleId,RoleName,CreatedBy) VALUES (1,'Senior Accountant','test'),(2,'Chief Accountant','test'),(3,'Auditor','test')");
    await Execute(connection, "INSERT INTO UserRoles (UserId,RoleId,AssignedBy) VALUES (1,1,'test'),(2,2,'test'),(3,3,'test'),(4,2,'test')");
    await Execute(connection, """
        INSERT INTO Permissions (PermissionId, PermissionCode, PermissionName, Module, ActionType)
        VALUES (1, 'TB_VIEW', 'View trial balance', 'ACCOUNTING', 'VIEW'),
               (2, 'TB_SNAPSHOT_CREATE', 'Create snapshots', 'ACCOUNTING', 'CREATE'),
               (3, 'TB_SNAPSHOT_APPROVE', 'Approve snapshots', 'ACCOUNTING', 'APPROVE');
        INSERT INTO RolePermissions (RoleId, PermissionId, AssignedBy)
        VALUES (1,1,'test'),(1,2,'test'),(2,1,'test'),(2,2,'test'),(2,3,'test'),(3,1,'test');
        """);

    await using var ctx = Context(test.ConnectionString);
    var service = new TrialBalanceSnapshotService(ctx, new AccessControlService(ctx));
    var maker = await service.GetAccessAsync(1) ?? throw new InvalidOperationException("Maker not found");
    var approver = await service.GetAccessAsync(2) ?? throw new InvalidOperationException("Approver not found");
    var reader = await service.GetAccessAsync(3) ?? throw new InvalidOperationException("Reader not found");
    Check(maker.CanSave && !maker.CanApprove && approver.CanSave && approver.CanApprove && !reader.CanSave && !reader.CanApprove, "Role checks failed");
    Check(await service.GetAccessAsync(4) == null, "Locked user allowed");
    Check(await service.GetAccessAsync(5) == null, "Roleless user allowed");
    Check(await service.CreateAsync(new DateTime(2025, 1, 1), maker) == null, "Empty snapshot saved");
    var date = new DateTime(2026, 1, 31);
    var snapshot = await service.CreateAsync(date, maker) ?? throw new InvalidOperationException("Snapshot not saved");
    Check(snapshot.Version == 1 && snapshot.Accounts.Count == 2, "Unexpected snapshot accounts");
    Check(snapshot.Accounts.Single(a => a.AccountId == 1).NetBalance == 100 && snapshot.Accounts.Single(a => a.AccountId == 2).NetBalance == -100, "Original, cutoff or draft handling incorrect");
    Check(await service.ApproveAsync(snapshot.Id, maker) != null, "Self-approval accepted");
    Check(await service.ApproveAsync(snapshot.Id, approver) == null, "Approval failed");
    Check(await service.ApproveAsync(snapshot.Id, approver) != null, "Duplicate approval accepted");
    await Execute(connection, "UPDATE ChartOfAccounts SET AccountName='Changed' WHERE AccountId=1; UPDATE JournalEntryLines SET DebitAmount=50 WHERE JournalEntryLineId=1;");
    var persisted = await service.GetAsync(snapshot.Id) ?? throw new InvalidOperationException("Missing snapshot");
    var frozen = await service.GetAccountAsync(snapshot.Id, persisted.Accounts.Single(a => a.AccountId == 1).Id) ?? throw new InvalidOperationException("Missing details");
    Check(frozen.AccountName == "Cash" && frozen.NetBalance == 100 && frozen.Details.Single().DebitAmount == 100, "Snapshot changed with source");
    try { await Execute(connection, $"UPDATE TrialBalanceSnapshotAccounts SET NetBalance=0 WHERE Id={frozen.Id}"); throw new InvalidOperationException("Snapshot update allowed"); }
    catch (MySqlException ex) when (ex.SqlState == "45000") { }
    try { await Execute(connection, $"INSERT INTO TrialBalanceSnapshotAccounts (SnapshotId,AccountId,AccountCode,AccountName,NetBalance) VALUES ({snapshot.Id},9,'9','Late',0)"); throw new InvalidOperationException("Post-seal insert allowed"); }
    catch (MySqlException ex) when (ex.SqlState == "45000") { }
    try { await Execute(connection, $"INSERT INTO TrialBalanceSnapshotDetails (SnapshotAccountId,JournalEntryLineId,JournalEntryId,JournalNumber,EntryDate,EntryStatus,LineNumber,DebitAmount,CreditAmount) VALUES ({frozen.Id},99,1,'Late','2026-01-01','POSTED',1,1,0)"); throw new InvalidOperationException("Post-seal detail insert allowed"); }
    catch (MySqlException ex) when (ex.SqlState == "45000") { }
    try { await Execute(connection, $"DELETE FROM TrialBalanceSnapshotApprovals WHERE SnapshotId={snapshot.Id}"); throw new InvalidOperationException("Approval deletion allowed"); }
    catch (MySqlException ex) when (ex.SqlState == "45000") { }

    async Task<int> CreateVersion()
    {
        await using var c = Context(test.ConnectionString);
        var s = await new TrialBalanceSnapshotService(c, new AccessControlService(c)).CreateAsync(date, maker);
        return s?.Version ?? throw new InvalidOperationException("Concurrent save failed");
    }
    var versions = await Task.WhenAll(CreateVersion(), CreateVersion());
    Check(versions.Order().SequenceEqual(new[] { 2, 3 }), "Concurrent versioning failed");
    var unbalanced = await service.CreateAsync(date, maker) ?? throw new InvalidOperationException("Unbalanced snapshot missing");
    Check(await service.ApproveAsync(unbalanced.Id, approver) != null, "Unbalanced snapshot approved");
    var afterReversal = await service.CreateAsync(new DateTime(2026, 2, 28), maker) ?? throw new InvalidOperationException("Reversal snapshot missing");
    Check(afterReversal.Accounts.Single(a => a.AccountId == 1).NetBalance == -50 && afterReversal.Accounts.Single(a => a.AccountId == 1).Details.Count == 2, "Posted reversal not included");

    Check(typeof(TrialBalanceSnapshotsController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
        .Cast<AuthorizeAttribute>().Any(a => a.Policy == PermissionPolicies.TrialBalanceView),
        "Snapshot controller lacks trial-balance view authorization");
    foreach (var action in new[] { "Create", "Approve" })
    {
        var method = typeof(TrialBalanceSnapshotsController).GetMethod(action)!;
        Check(Attribute.IsDefined(method, typeof(HttpPostAttribute)) && Attribute.IsDefined(method, typeof(ValidateAntiForgeryTokenAttribute)), "Mutation lacks POST or antiforgery protection");
        var policy = action == "Create" ? PermissionPolicies.TrialBalanceSnapshotCreate : PermissionPolicies.TrialBalanceSnapshotApprove;
        Check(method.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Any(a => a.Policy == policy),
            $"{action} lacks its permission policy");
    }
    TrialBalanceSnapshotsController Controller(int id)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, id.ToString()) }, "test"))
        };
        return new TrialBalanceSnapshotsController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, new TestTempDataProvider())
        };
    }
    Check(await Controller(3).Create(date) is ObjectResult { StatusCode: 403 }, "Reader could save");
    Check(await Controller(1).Approve(snapshot.Id) is ObjectResult { StatusCode: 403 }, "Senior accountant could approve");
    Check(await Controller(1).Create(null) is BadRequestObjectResult, "Missing date accepted");
    Check(await Controller(4).Index() is ObjectResult { StatusCode: 403 }, "Locked user could view");
    Check(await Controller(5).Index() is ObjectResult { StatusCode: 403 }, "Roleless user could view");
    Check(await Controller(1).Create(date) is RedirectToActionResult, "Authorized maker could not save");
    await Execute(connection, "UPDATE Permissions SET IsActive=0 WHERE PermissionId=2");
    await using var refreshed = Context(test.ConnectionString);
    var refreshedService = new TrialBalanceSnapshotService(refreshed, new AccessControlService(refreshed));
    var afterRevocation = await refreshedService.GetAccessAsync(1);
    Check(afterRevocation != null && !afterRevocation.CanSave, "Inactive permission still allowed snapshot creation");
    Console.WriteLine("Snapshot integration checks passed.");
}
finally
{
    if (created)
        await Execute(adminConnection, $"DROP DATABASE `{testDatabase}`");
}

public class TestTempDataProvider : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
