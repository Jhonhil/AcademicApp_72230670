using System.Text.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class SyncService
    {
        private readonly LocalDatabaseService _localDb;
        private readonly AppStateService _appState;
        private readonly KonsultasiService _konsultasiService;
        private readonly JadwalKonsultasiService _jadwalService;
        private readonly DosenService _dosenService;
        private readonly MahasiswaService _mahasiswaService;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public SyncService(
            LocalDatabaseService localDb,
            AppStateService appState,
            KonsultasiService konsultasiService,
            JadwalKonsultasiService jadwalService,
            DosenService dosenService,
            MahasiswaService mahasiswaService)
        {
            _localDb = localDb;
            _appState = appState;
            _konsultasiService = konsultasiService;
            _jadwalService = jadwalService;
            _dosenService = dosenService;
            _mahasiswaService = mahasiswaService;
        }

        public async Task<(bool Enqueued, string Message)> QueueCheckInAsync(int konsultasiId, KonsultasiCheckInRequest request)
        {
            if (await _localDb.HasPendingCheckInAsync(konsultasiId))
            {
                return (false, "Check-in untuk konsultasi ini sudah berada di antrean sinkronisasi lokal.");
            }

            var item = new SyncQueueItem
            {
                EntityType = "CheckIn",
                EntityId = konsultasiId,
                Operation = "POST",
                PayloadJson = JsonSerializer.Serialize(request, JsonOptions),
                SyncStatus = "Pending",
                RetryCount = 0
            };

            await _localDb.EnqueueSyncAsync(item);
            _appState.NotifyStateChanged();
            return (true, "Koordinat check-in berhasil disimpan ke antrean sinkronisasi offline.");
        }

        public async Task<(bool Enqueued, string Message)> QueueDraftPengajuanAsync(DraftKonsultasiModel draft)
        {
            if (!draft.JadwalKonsultasiId.HasValue || draft.JadwalKonsultasiId.Value <= 0)
            {
                return (false, "Pilih jadwal terlebih dahulu pada draft sebelum memasukkannya ke antrean sinkronisasi.");
            }

            var payload = new KonsultasiFormModel
            {
                JadwalKonsultasiId = draft.JadwalKonsultasiId.Value,
                MahasiswaId = draft.MahasiswaId,
                Topik = draft.Topik,
                Deskripsi = draft.Deskripsi
            };

            var item = new SyncQueueItem
            {
                EntityType = "Konsultasi",
                EntityId = draft.LocalId,
                Operation = "POST",
                PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
                SyncStatus = "Pending",
                RetryCount = 0
            };

            await _localDb.EnqueueSyncAsync(item);
            _appState.NotifyStateChanged();
            return (true, "Draft pengajuan konsultasi dimasukkan ke antrean sinkronisasi offline.");
        }

        public async Task<SyncSummaryResult> SyncAllAsync()
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                return new SyncSummaryResult
                {
                    Message = "Perangkat masih dalam Mode Offline. Aktifkan koneksi internet (atau matikan simulasi offline) sebelum melakukan sinkronisasi."
                };
            }

            var queue = await _localDb.GetSyncQueueAsync();
            var toProcess = queue.Where(x => x.SyncStatus is "Pending" or "Failed").OrderBy(x => x.CreatedAt).ToList();

            int succeeded = 0;
            int failed = 0;

            foreach (var item in toProcess)
            {
                var ok = await ProcessSingleItemAsync(item);
                if (ok) succeeded++;
                else failed++;
            }

            bool cacheRefreshed = await RefreshCachesForActiveUserAsync();

            if (cacheRefreshed || succeeded > 0)
            {
                _appState.SetLastSyncTime(DateTime.Now);
            }

            string summaryMsg = toProcess.Count == 0
                ? (cacheRefreshed
                    ? "Tidak ada antrean tertunda. Cache lokal berhasil diperbarui dari server."
                    : "Tidak ada antrean tertunda, namun gagal memperbarui cache dari server.")
                : $"Sinkronisasi selesai: {succeeded} berhasil, {failed} gagal.";

            return new SyncSummaryResult
            {
                TotalProcessed = toProcess.Count,
                Succeeded = succeeded,
                Failed = failed,
                CacheRefreshed = cacheRefreshed,
                Message = summaryMsg
            };
        }

        public async Task<(bool Success, string Message)> RetrySingleItemAsync(int localId)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Tidak dapat mengirim ulang item.");

            var queue = await _localDb.GetSyncQueueAsync();
            var item = queue.FirstOrDefault(x => x.LocalId == localId);
            if (item == null)
                return (false, "Item antrean tidak ditemukan.");

            var ok = await ProcessSingleItemAsync(item);
            if (ok)
            {
                await RefreshCachesForActiveUserAsync();
                _appState.SetLastSyncTime(DateTime.Now);
                return (true, $"Item #{localId} ({item.EntityType}) berhasil disinkronkan.");
            }

            return (false, $"Gagal menyinkronkan item #{localId}: {item.LastError}");
        }

        private async Task<bool> ProcessSingleItemAsync(SyncQueueItem item)
        {
            item.RetryCount++;

            try
            {
                if (item.EntityType == "CheckIn")
                {
                    var req = JsonSerializer.Deserialize<KonsultasiCheckInRequest>(item.PayloadJson, JsonOptions);
                    if (req == null)
                    {
                        item.SyncStatus = "Failed";
                        item.LastError = "Payload check-in tidak valid.";
                        await _localDb.UpdateSyncItemAsync(item);
                        return false;
                    }

                    var res = await _konsultasiService.CheckInAsync(item.EntityId, req);
                    if (res.Success)
                    {
                        item.SyncStatus = "Synced";
                        item.LastError = null;
                        await _localDb.UpdateSyncItemAsync(item);
                        return true;
                    }

                    item.SyncStatus = "Failed";
                    item.LastError = res.Message;
                    await _localDb.UpdateSyncItemAsync(item);
                    return false;
                }
                else if (item.EntityType == "Konsultasi")
                {
                    var req = JsonSerializer.Deserialize<KonsultasiFormModel>(item.PayloadJson, JsonOptions);
                    if (req == null)
                    {
                        item.SyncStatus = "Failed";
                        item.LastError = "Payload pengajuan konsultasi tidak valid.";
                        await _localDb.UpdateSyncItemAsync(item);
                        return false;
                    }

                    var res = await _konsultasiService.CreateAsync(req);
                    if (res.Success)
                    {
                        item.SyncStatus = "Synced";
                        item.LastError = null;
                        await _localDb.UpdateSyncItemAsync(item);
                        if (item.EntityId > 0)
                        {
                            await _localDb.DeleteDraftAsync(item.EntityId);
                        }
                        return true;
                    }

                    item.SyncStatus = "Failed";
                    item.LastError = res.Message;
                    await _localDb.UpdateSyncItemAsync(item);
                    return false;
                }

                item.SyncStatus = "Failed";
                item.LastError = $"Tipe entitas tidak dikenali: {item.EntityType}";
                await _localDb.UpdateSyncItemAsync(item);
                return false;
            }
            catch (Exception ex)
            {
                item.SyncStatus = "Failed";
                item.LastError = ex.Message;
                await _localDb.UpdateSyncItemAsync(item);
                return false;
            }
        }

        public async Task<bool> RefreshCachesForActiveUserAsync()
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return false;

            bool anyOk = false;
            try
            {
                await _dosenService.GetAllAsync();
                await _mahasiswaService.GetAllAsync();
                anyOk = true;
            }
            catch
            {
                // Lanjut cek endpoint lain jika perlu
            }

            var session = _appState.Session;
            if (session.UserType == "Mahasiswa" && session.ActiveMahasiswaId > 0)
            {
                if (session.MahasiswaDosenWaliId > 0)
                {
                    var jRes = await _jadwalService.GetTersediaByDosenAsync(session.MahasiswaDosenWaliId);
                    if (jRes.IsSuccess && !jRes.FromCache) anyOk = true;
                }
                var kRes = await _konsultasiService.GetByMahasiswaAsync(session.ActiveMahasiswaId);
                if (kRes.IsSuccess && !kRes.FromCache) anyOk = true;
            }
            else if (session.UserType == "Dosen" && session.ActiveDosenId > 0)
            {
                var jRes = await _jadwalService.GetByDosenAsync(session.ActiveDosenId);
                if (jRes.IsSuccess && !jRes.FromCache) anyOk = true;

                var kRes = await _konsultasiService.GetByDosenAsync(session.ActiveDosenId);
                if (kRes.IsSuccess && !kRes.FromCache) anyOk = true;
            }

            return anyOk;
        }
    }
}
