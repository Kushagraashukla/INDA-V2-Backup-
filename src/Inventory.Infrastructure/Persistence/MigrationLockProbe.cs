using Microsoft.Data.Sqlite;

namespace Inventory.Infrastructure.Persistence;

/// <summary>What a read-only look at the migration lock of a database file found.</summary>
public enum MigrationLockState
{
    /// <summary>No lock row (or no lock table): nothing is migrating and nothing was left behind.</summary>
    NoLock,

    /// <summary>A lock row exists and another process has the database file open: it may be migrating, so waiting is still correct.</summary>
    LockAndFileHeldByAnotherProcess,

    /// <summary>
    /// A lock row exists and no other process has the database file open. A previous migration run most likely did not finish.
    /// This is a diagnosis only: nothing proves the owner is gone, and nothing here clears the row.
    /// </summary>
    LockAndNoOtherProcessHoldsTheFile,

    /// <summary>The check itself could not be completed; callers must behave as if it had not been made.</summary>
    Unknown,
}

/// <summary>
/// Read-only inspection of EF Core's SQLite migration lock (table <c>__EFMigrationsLock</c>), which a migration run leaves behind when
/// the process is killed between acquiring and releasing it (W4.26, W4.28). Entity Framework then waits for the row indefinitely.
/// This probe never writes, never deletes the lock row and never waits: it reports what it sees. Evidence and limits (W4.28): the
/// row alone cannot tell a live owner from a dead one; an exclusive open of the file was refused in every observed live case and
/// granted in every observed killed case, but it is conservative (other programs holding the file also make it refuse), was observed
/// on Windows only, and is not atomic with whatever the caller does next. Power loss was not tested.
/// </summary>
public static class MigrationLockProbe
{
    private const string LockTable = "__EFMigrationsLock";

    public static MigrationLockState Inspect(string databaseFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseFile);
        try
        {
            if (!File.Exists(databaseFile) || !HasLockRow(databaseFile))
            {
                return MigrationLockState.NoLock;
            }

            // Release this process's own pooled handles first, so that only another process can make the open below refuse.
            SqliteConnection.ClearAllPools();
            return IsHeldByAnotherProcess(databaseFile)
                ? MigrationLockState.LockAndFileHeldByAnotherProcess
                : MigrationLockState.LockAndNoOtherProcessHoldsTheFile;
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            return MigrationLockState.Unknown;
        }
    }

    private static bool HasLockRow(string databaseFile)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databaseFile, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        connection.Open();
        using var exists = connection.CreateCommand();
        exists.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        exists.Parameters.AddWithValue("$name", LockTable);
        if (Convert.ToInt64(exists.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) == 0)
        {
            return false;
        }

        using var rows = connection.CreateCommand();
        rows.CommandText = $"SELECT COUNT(*) FROM \"{LockTable}\";";
        return Convert.ToInt64(rows.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture) > 0;
    }

    private static bool IsHeldByAnotherProcess(string databaseFile)
    {
        try
        {
            using var stream = new FileStream(databaseFile, FileMode.Open, FileAccess.Read, FileShare.None);
            return false;
        }
        catch (IOException ex) when (ex is not FileNotFoundException and not DirectoryNotFoundException)
        {
            return true;
        }
    }
}
