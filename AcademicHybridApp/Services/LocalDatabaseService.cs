using System.Text.Json;
using AcademicHybridApp.Models;
using Microsoft.Data.Sqlite;

namespace AcademicHybridApp.Services
{
    public class LocalDatabaseService
    {
        private readonly string _connectionString;
        private readonly SemaphoreSlim _initLock = new(1, 1);
        private bool _initialized;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public LocalDatabaseService()
        {
            SQLitePCL.Batteries_V2.Init();
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "academic_local.db");
            _connectionString = $"Data Source={dbPath}";
        }

        private async Task EnsureInitializedAsync()
        {
            if (_initialized) return;

            await _initLock.WaitAsync();
            try
            {
                if (_initialized) return;

                await using var conn = new SqliteConnection(_connectionString);
                await conn.OpenAsync();

                var sql = @"
                    CREATE TABLE IF NOT EXISTS CacheStore (
                        CacheKey TEXT PRIMARY KEY,
                        PayloadJson TEXT NOT NULL,
                        UpdatedAt TEXT NOT NULL
                    );

                    CREATE TABLE IF NOT EXISTS DraftKonsultasis (
                        LocalId INTEGER PRIMARY KEY AUTOINCREMENT,
                        MahasiswaId INTEGER NOT NULL,
                        JadwalKonsultasiId INTEGER NULL,
                        JadwalLabel TEXT NULL,
                        Topik TEXT NOT NULL,
                        Deskripsi TEXT NOT NULL,
                        CreatedAt TEXT NOT NULL,
                        UpdatedAt TEXT NOT NULL
                    );

                    CREATE TABLE IF NOT EXISTS SyncQueue (
                        LocalId INTEGER PRIMARY KEY AUTOINCREMENT,
                        EntityType TEXT NOT NULL,
                        EntityId INTEGER NOT NULL,
                        Operation TEXT NOT NULL,
                        PayloadJson TEXT NOT NULL,
                        CreatedAt TEXT NOT NULL,
                        SyncStatus TEXT NOT NULL,
                        RetryCount INTEGER NOT NULL DEFAULT 0,
                        LastError TEXT NULL
                    );
                ";

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                await cmd.ExecuteNonQueryAsync();

                _initialized = true;
            }
            finally
            {
                _initLock.Release();
            }
        }

        // ==================== CACHE OPERATIONS ====================

        public async Task SaveCacheAsync<T>(string cacheKey, T payload)
        {
            await EnsureInitializedAsync();
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            var now = DateTime.Now.ToString("O");

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO CacheStore (CacheKey, PayloadJson, UpdatedAt)
                VALUES ($key, $json, $updatedAt)
                ON CONFLICT(CacheKey) DO UPDATE SET
                    PayloadJson = excluded.PayloadJson,
                    UpdatedAt = excluded.UpdatedAt;
            ";
            cmd.Parameters.AddWithValue("$key", cacheKey);
            cmd.Parameters.AddWithValue("$json", json);
            cmd.Parameters.AddWithValue("$updatedAt", now);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<(bool Found, T? Data, DateTime? UpdatedAt)> GetCacheAsync<T>(string cacheKey)
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT PayloadJson, UpdatedAt FROM CacheStore WHERE CacheKey = $key;";
            cmd.Parameters.AddWithValue("$key", cacheKey);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return (false, default, null);

            var json = reader.GetString(0);
            var updatedStr = reader.GetString(1);
            DateTime? updatedAt = DateTime.TryParse(updatedStr, out var dt) ? dt : null;

            try
            {
                var data = JsonSerializer.Deserialize<T>(json, JsonOptions);
                return (true, data, updatedAt);
            }
            catch
            {
                return (false, default, null);
            }
        }

        public async Task<int> GetCacheEntryCountAsync()
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM CacheStore;";
            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        // ==================== DRAFT KONSULTASI ====================

        public async Task<List<DraftKonsultasiModel>> GetDraftsAsync(int mahasiswaId)
        {
            await EnsureInitializedAsync();
            var list = new List<DraftKonsultasiModel>();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT LocalId, MahasiswaId, JadwalKonsultasiId, JadwalLabel, Topik, Deskripsi, CreatedAt, UpdatedAt
                FROM DraftKonsultasis
                WHERE MahasiswaId = $mhsId
                ORDER BY UpdatedAt DESC;
            ";
            cmd.Parameters.AddWithValue("$mhsId", mahasiswaId);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ReadDraft(reader));
            }

            return list;
        }

        public async Task<DraftKonsultasiModel?> GetDraftByIdAsync(int localId)
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT LocalId, MahasiswaId, JadwalKonsultasiId, JadwalLabel, Topik, Deskripsi, CreatedAt, UpdatedAt
                FROM DraftKonsultasis
                WHERE LocalId = $id;
            ";
            cmd.Parameters.AddWithValue("$id", localId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return ReadDraft(reader);
            }

            return null;
        }

        public async Task<int> SaveDraftAsync(DraftKonsultasiModel draft)
        {
            await EnsureInitializedAsync();
            var now = DateTime.Now;
            draft.UpdatedAt = now;

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            if (draft.LocalId <= 0)
            {
                draft.CreatedAt = now;
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO DraftKonsultasis (MahasiswaId, JadwalKonsultasiId, JadwalLabel, Topik, Deskripsi, CreatedAt, UpdatedAt)
                    VALUES ($mhsId, $jadwalId, $jadwalLabel, $topik, $deskripsi, $createdAt, $updatedAt);
                    SELECT last_insert_rowid();
                ";
                cmd.Parameters.AddWithValue("$mhsId", draft.MahasiswaId);
                cmd.Parameters.AddWithValue("$jadwalId", (object?)draft.JadwalKonsultasiId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$jadwalLabel", (object?)draft.JadwalLabel ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$topik", draft.Topik.Trim());
                cmd.Parameters.AddWithValue("$deskripsi", draft.Deskripsi.Trim());
                cmd.Parameters.AddWithValue("$createdAt", draft.CreatedAt.ToString("O"));
                cmd.Parameters.AddWithValue("$updatedAt", draft.UpdatedAt.ToString("O"));

                var newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                draft.LocalId = newId;
                return newId;
            }
            else
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    UPDATE DraftKonsultasis
                    SET JadwalKonsultasiId = $jadwalId,
                        JadwalLabel = $jadwalLabel,
                        Topik = $topik,
                        Deskripsi = $deskripsi,
                        UpdatedAt = $updatedAt
                    WHERE LocalId = $id;
                ";
                cmd.Parameters.AddWithValue("$id", draft.LocalId);
                cmd.Parameters.AddWithValue("$jadwalId", (object?)draft.JadwalKonsultasiId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$jadwalLabel", (object?)draft.JadwalLabel ?? DBNull.Value);
                cmd.Parameters.AddWithValue("$topik", draft.Topik.Trim());
                cmd.Parameters.AddWithValue("$deskripsi", draft.Deskripsi.Trim());
                cmd.Parameters.AddWithValue("$updatedAt", draft.UpdatedAt.ToString("O"));
                await cmd.ExecuteNonQueryAsync();
                return draft.LocalId;
            }
        }

        public async Task DeleteDraftAsync(int localId)
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM DraftKonsultasis WHERE LocalId = $id;";
            cmd.Parameters.AddWithValue("$id", localId);
            await cmd.ExecuteNonQueryAsync();
        }

        private static DraftKonsultasiModel ReadDraft(SqliteDataReader reader)
        {
            return new DraftKonsultasiModel
            {
                LocalId = reader.GetInt32(0),
                MahasiswaId = reader.GetInt32(1),
                JadwalKonsultasiId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                JadwalLabel = reader.IsDBNull(3) ? null : reader.GetString(3),
                Topik = reader.GetString(4),
                Deskripsi = reader.GetString(5),
                CreatedAt = DateTime.TryParse(reader.GetString(6), out var c) ? c : DateTime.Now,
                UpdatedAt = DateTime.TryParse(reader.GetString(7), out var u) ? u : DateTime.Now
            };
        }

        // ==================== SYNC QUEUE ====================

        public async Task<int> EnqueueSyncAsync(SyncQueueItem item)
        {
            await EnsureInitializedAsync();
            item.CreatedAt = DateTime.Now;
            item.SyncStatus = "Pending";

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO SyncQueue (EntityType, EntityId, Operation, PayloadJson, CreatedAt, SyncStatus, RetryCount, LastError)
                VALUES ($entityType, $entityId, $operation, $payloadJson, $createdAt, $syncStatus, $retryCount, $lastError);
                SELECT last_insert_rowid();
            ";
            cmd.Parameters.AddWithValue("$entityType", item.EntityType);
            cmd.Parameters.AddWithValue("$entityId", item.EntityId);
            cmd.Parameters.AddWithValue("$operation", item.Operation);
            cmd.Parameters.AddWithValue("$payloadJson", item.PayloadJson);
            cmd.Parameters.AddWithValue("$createdAt", item.CreatedAt.ToString("O"));
            cmd.Parameters.AddWithValue("$syncStatus", item.SyncStatus);
            cmd.Parameters.AddWithValue("$retryCount", item.RetryCount);
            cmd.Parameters.AddWithValue("$lastError", (object?)item.LastError ?? DBNull.Value);

            var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            item.LocalId = id;
            return id;
        }

        public async Task<List<SyncQueueItem>> GetSyncQueueAsync()
        {
            await EnsureInitializedAsync();
            var list = new List<SyncQueueItem>();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT LocalId, EntityType, EntityId, Operation, PayloadJson, CreatedAt, SyncStatus, RetryCount, LastError
                FROM SyncQueue
                ORDER BY CreatedAt DESC;
            ";

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(ReadSyncItem(reader));
            }

            return list;
        }

        public async Task<bool> HasPendingCheckInAsync(int konsultasiId)
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT COUNT(*) FROM SyncQueue
                WHERE EntityType = 'CheckIn'
                  AND EntityId = $id
                  AND SyncStatus IN ('Pending', 'Failed');
            ";
            cmd.Parameters.AddWithValue("$id", konsultasiId);
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            return count > 0;
        }

        public async Task<int> GetPendingSyncCountAsync()
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM SyncQueue WHERE SyncStatus IN ('Pending', 'Failed');";
            var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            return count;
        }

        public async Task UpdateSyncItemAsync(SyncQueueItem item)
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE SyncQueue
                SET SyncStatus = $status,
                    RetryCount = $retry,
                    LastError = $err
                WHERE LocalId = $id;
            ";
            cmd.Parameters.AddWithValue("$id", item.LocalId);
            cmd.Parameters.AddWithValue("$status", item.SyncStatus);
            cmd.Parameters.AddWithValue("$retry", item.RetryCount);
            cmd.Parameters.AddWithValue("$err", (object?)item.LastError ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteSyncItemAsync(int localId)
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM SyncQueue WHERE LocalId = $id;";
            cmd.Parameters.AddWithValue("$id", localId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task ClearSyncedItemsAsync()
        {
            await EnsureInitializedAsync();

            await using var conn = new SqliteConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM SyncQueue WHERE SyncStatus = 'Synced';";
            await cmd.ExecuteNonQueryAsync();
        }

        private static SyncQueueItem ReadSyncItem(SqliteDataReader reader)
        {
            return new SyncQueueItem
            {
                LocalId = reader.GetInt32(0),
                EntityType = reader.GetString(1),
                EntityId = reader.GetInt32(2),
                Operation = reader.GetString(3),
                PayloadJson = reader.GetString(4),
                CreatedAt = DateTime.TryParse(reader.GetString(5), out var dt) ? dt : DateTime.Now,
                SyncStatus = reader.GetString(6),
                RetryCount = reader.GetInt32(7),
                LastError = reader.IsDBNull(8) ? null : reader.GetString(8)
            };
        }
    }
}
