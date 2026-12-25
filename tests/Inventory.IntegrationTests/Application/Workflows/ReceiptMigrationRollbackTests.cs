using Inventory.Infrastructure.Persistence;
using Inventory.IntegrationTests.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// Workflow 5: the receipt migrations add seven <c>rcp_*</c> tables and nothing else. Their <c>Down</c> removes exactly those seven
/// (their triggers go with them), leaves every other object and every existing row untouched, and the migration can be applied again.
/// </summary>
public sealed class ReceiptMigrationRollbackTests
{
    private const string WeaponAsset = "20261224172538_AddWeaponAssetIdentity";
    private const string ReceiptWorkflow = "20261224190456_AddReceiptWorkflow";
    private static readonly string[] ReceiptTables = ["rcp_expected_receipt", "rcp_expected_receipt_line", "rcp_board_setting", "rcp_board_setting_member", "rcp_receipt_board_member", "rcp_receipt_check", "rcp_receipt_discrepancy"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Norm(string s) => string.Join(' ', s.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries));

    private static InventoryDbContext Open(string file) => new(new DbContextOptionsBuilder<InventoryDbContext>()
        .UseSqlite(SqliteConnectionStrings.ForRuntime(file)).AddInterceptors(new SqlitePragmaInterceptor()).Options);

    private static async Task<Dictionary<string, string>> DumpAsync(string file)
    {
        SqliteConnection.ClearAllPools();
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT type, name, sql FROM sqlite_master WHERE sql IS NOT NULL AND name NOT LIKE 'sqlite\\_%' ESCAPE '\\'";
        var objects = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            objects[$"{reader.GetString(0)}:{reader.GetString(1)}"] = Norm(reader.GetString(2));
        }

        return objects;
    }

    private static async Task<long> ScalarAsync(string file, string sql)
    {
        SqliteConnection.ClearAllPools();
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        await connection.OpenAsync(Ct);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToInt64(await command.ExecuteScalarAsync(Ct), System.Globalization.CultureInfo.InvariantCulture);
    }

    private const string TableCount = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite\\_%' ESCAPE '\\' AND name NOT LIKE '\\_\\_%' ESCAPE '\\'";

    private static async Task AssertIntegrityAsync(string file)
    {
        Assert.Equal(1, await ScalarAsync(file, "SELECT count(*) FROM pragma_integrity_check WHERE integrity_check = 'ok'"));
        Assert.Equal(0, await ScalarAsync(file, "SELECT count(*) FROM pragma_foreign_key_check"));
    }

    [Fact]
    public async Task Down_removes_only_the_seven_receipt_tables_and_Up_brings_them_back_unchanged()
    {
        using var db = TemporaryDatabase.CreateExisting();
        await using (var context = Open(db.FilePath))
        {
            await context.Database.MigrateAsync(Ct);
        }

        var file = db.FilePath;
        var full = await DumpAsync(file);
        var tablesBefore = await ScalarAsync(file, TableCount);
        var users = await ScalarAsync(file, "SELECT count(*) FROM idn_user");
        Assert.All(ReceiptTables, table => Assert.True(full.ContainsKey($"table:{table}"), table));

        await using (var context = Open(db.FilePath))
        {
            await context.GetService<IMigrator>().MigrateAsync(WeaponAsset, Ct);
        }

        var down = await DumpAsync(file);
        Assert.Equal(tablesBefore - 7, await ScalarAsync(file, TableCount));
        Assert.Equal(0, await ScalarAsync(file, "SELECT count(*) FROM sqlite_master WHERE name LIKE '%rcp\\_%' ESCAPE '\\'"));
        Assert.Equal(users, await ScalarAsync(file, "SELECT count(*) FROM idn_user"));
        Assert.Equal(full.Count - down.Count, full.Keys.Count(k => k.Contains("rcp_", StringComparison.Ordinal)));
        Assert.Empty(full.Where(kv => !kv.Key.Contains("rcp_", StringComparison.Ordinal)).Where(kv => !down.TryGetValue(kv.Key, out var sql) || sql != kv.Value).Select(kv => kv.Key));
        await AssertIntegrityAsync(file);

        await using (var context = Open(db.FilePath))
        {
            await context.Database.MigrateAsync(Ct);
            Assert.False(context.Database.HasPendingModelChanges());
        }

        var up = await DumpAsync(file);
        Assert.Equal(full.Count, up.Count);
        Assert.Empty(full.Where(kv => !up.TryGetValue(kv.Key, out var sql) || sql != kv.Value).Select(kv => kv.Key));
        await AssertIntegrityAsync(file);
    }

    [Fact]
    public async Task Rolling_back_only_the_acceptance_migration_removes_its_table_and_columns_and_keeps_the_receipt_triggers()
    {
        using var db = TemporaryDatabase.CreateExisting();
        await using (var context = Open(db.FilePath))
        {
            await context.GetService<IMigrator>().MigrateAsync(ReceiptWorkflow, Ct);
        }

        var file = db.FilePath;
        var atWorkflow = await DumpAsync(file);
        await using (var context = Open(db.FilePath))
        {
            await context.Database.MigrateAsync(Ct);
            Assert.Contains(await context.Database.SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('rcp_expected_receipt')").ToListAsync(Ct), n => n == "accepted_at");
        }

        var full = await DumpAsync(file);
        Assert.Contains("table:rcp_receipt_discrepancy", full.Keys);
        Assert.Contains("trigger:trg_rcp_receipt_discrepancy_no_delete", full.Keys);

        await using (var context = Open(db.FilePath))
        {
            await context.GetService<IMigrator>().MigrateAsync(ReceiptWorkflow, Ct);
        }

        var down = await DumpAsync(file);
        Assert.DoesNotContain("table:rcp_receipt_discrepancy", down.Keys);
        Assert.Contains("trigger:trg_rcp_expected_receipt_no_delete", down.Keys);
        Assert.Equal(atWorkflow.Keys.Order(StringComparer.Ordinal), down.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(atWorkflow.Where(kv => !kv.Key.StartsWith("table:rcp_expected_receipt", StringComparison.Ordinal)).Where(kv => down[kv.Key] != kv.Value).Select(kv => kv.Key));
        Assert.Equal(0, await ScalarAsync(file, "SELECT count(*) FROM pragma_table_info('rcp_expected_receipt') WHERE name IN ('accepted_at','accepted_by_user_id','custody_at','custody_by_user_id','custody_person_id')"));
        await AssertIntegrityAsync(file);
    }
}
