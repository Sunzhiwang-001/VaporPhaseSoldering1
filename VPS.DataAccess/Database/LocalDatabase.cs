using SQLite;
using VPS.Core.Models;
using VPS.DataAccess.Database.Entities;

namespace VPS.DataAccess.Database;

/// <summary>
/// 本地 SQLite 数据库入口，统一负责连接和表结构初始化。
/// </summary>
public sealed class LocalDatabase
{
    private readonly SQLiteAsyncConnection _connection;

    /// <summary>
    /// 根据数据库路径创建数据库连接。
    /// </summary>
    public LocalDatabase(string databasePath)
    {
        _connection = new SQLiteAsyncConnection(databasePath);
    }

    /// <summary>
    /// 获取底层 SQLite 异步连接。
    /// </summary>
    public SQLiteAsyncConnection Connection => _connection;

    /// <summary>
    /// 初始化当前项目所需的数据表。
    /// </summary>
    public async Task InitializeAsync()
    {
        await DropLegacyTableWithoutIdAsync(nameof(BatchInfo));
        await DropLegacyTableWithoutIdAsync(nameof(TemperatureSample));
        await DropTableWithoutPrimaryKeyAsync(nameof(AlarmRecord));
        await DropTableWithoutPrimaryKeyAsync(nameof(OperationLog));
        await DropTableWithoutPrimaryKeyAsync(nameof(UserAccount));

        await Task.WhenAll(
            _connection.CreateTableAsync<RecipeEntity>(),
            _connection.CreateTableAsync<RecipeStepEntity>(),
            _connection.CreateTableAsync<AlarmRecord>(),
            _connection.CreateTableAsync<OperationLog>(),
            _connection.CreateTableAsync<BatchInfo>(),
            _connection.CreateTableAsync<TemperatureSample>(),
            _connection.CreateTableAsync<UserAccount>());

        await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Temp_BatchZoneTime ON TemperatureSample(BatchNo, ZoneNo, Timestamp)");
        await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Batch_No ON BatchInfo(BatchNo)");

        // 旧表存在但缺 Status 列时，ALTER 迁移而非重建（保留历史数据）
        await EnsureColumnAsync(nameof(BatchInfo), nameof(BatchInfo.Status), "INTEGER DEFAULT 0");

        // Status 字段索引（按状态筛选批次）
        await _connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Batch_Status ON BatchInfo(Status)");

        // 启动清理僵尸批次：上次强退/断电残留的 Running 批次标为 Aborted
        // 只标记不删除，历史曲线仍可查
        await _connection.ExecuteAsync(
            "UPDATE BatchInfo SET Status = ?, FinishedAt = ? WHERE Status = ?",
            (int)BatchStatus.Aborted, DateTime.Now, (int)BatchStatus.Running);
    }

    /// <summary>
    /// 旧表存在但缺少指定列时，用 ALTER TABLE ADD COLUMN 迁移，避免重建丢数据。
    /// </summary>
    private async Task EnsureColumnAsync(string tableName, string columnName, string columnDef)
    {
        var columns = await _connection.QueryAsync<TableColumnInfo>($"PRAGMA table_info(\"{tableName}\")");
        if (columns.Any(c => string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase)))
            return;
        await _connection.ExecuteAsync($"ALTER TABLE \"{tableName}\" ADD COLUMN \"{columnName}\" {columnDef}");
    }

    private async Task DropLegacyTableWithoutIdAsync(string tableName)
    {
        var exists = await _connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?",
            tableName);

        if (exists == 0)
            return;

        var columns = await _connection.QueryAsync<TableColumnInfo>($"PRAGMA table_info(\"{tableName}\")");
        if (columns.Any(column => string.Equals(column.Name, "Id", StringComparison.OrdinalIgnoreCase)))
            return;

        await _connection.ExecuteAsync($"DROP TABLE IF EXISTS \"{tableName}\"");
    }

    private async Task DropTableWithoutPrimaryKeyAsync(string tableName)
    {
        var exists = await _connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = ?",
            tableName);

        if (exists == 0)
            return;

        var columns = await _connection.QueryAsync<TableColumnInfo>($"PRAGMA table_info(\"{tableName}\")");
        var idColumn = columns.FirstOrDefault(c => string.Equals(c.Name, "Id", StringComparison.OrdinalIgnoreCase));
        if (idColumn is { PrimaryKey: > 0 })
            return;

        await _connection.ExecuteAsync($"DROP TABLE IF EXISTS \"{tableName}\"");
    }

    private sealed class TableColumnInfo
    {
        [Column("name")]
        public string Name { get; set; } = string.Empty;
        [Column("pk")]
        public int PrimaryKey { get; set; }
    }
}
