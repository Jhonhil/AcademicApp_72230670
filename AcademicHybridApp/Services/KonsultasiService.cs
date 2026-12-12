using System.Net.Http.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class KonsultasiService
    {
        private readonly HttpClient _http;
        private readonly LocalDatabaseService _localDb;
        private readonly AppStateService _appState;

        public KonsultasiService(HttpClient http, LocalDatabaseService localDb, AppStateService appState)
        {
            _http = http;
            _localDb = localDb;
            _appState = appState;
        }

        public async Task<DataLoadResult<List<KonsultasiModel>>> GetByMahasiswaAsync(int mahasiswaId)
        {
            var cacheKey = $"konsultasi_mhs_{mahasiswaId}";
            return await FetchListWithCacheAsync($"api/mahasiswa/{mahasiswaId}/konsultasi", cacheKey);
        }

        public async Task<DataLoadResult<List<KonsultasiModel>>> GetByDosenAsync(int dosenId)
        {
            var cacheKey = $"konsultasi_dosen_{dosenId}";
            return await FetchListWithCacheAsync($"api/dosen/{dosenId}/konsultasi", cacheKey);
        }

        public async Task<DataLoadResult<KonsultasiModel?>> GetByIdAsync(int id)
        {
            var cacheKey = $"konsultasi_detail_{id}";

            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                return await LoadDetailFromCacheAsync(id, cacheKey, "Perangkat sedang dalam Mode Offline.");
            }

            try
            {
                var response = await _http.GetAsync($"api/konsultasi/{id}");
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                {
                    var item = await response.Content.ReadFromJsonAsync<KonsultasiModel>();
                    if (item != null)
                    {
                        await _localDb.SaveCacheAsync(cacheKey, item);
                    }
                    return new DataLoadResult<KonsultasiModel?>
                    {
                        Data = item,
                        IsSuccess = true,
                        FromCache = false,
                        HasCacheData = item != null,
                        CacheUpdatedAt = DateTime.Now
                    };
                }

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Data konsultasi tidak ditemukan.");
                return new DataLoadResult<KonsultasiModel?>
                {
                    Data = null,
                    IsSuccess = false,
                    ErrorMessage = err
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return await LoadDetailFromCacheAsync(id, cacheKey, "Server API tidak dapat dijangkau.");
            }
        }

        public async Task<(bool Success, bool IsNetworkFailure, string Message, KonsultasiModel? Created)> CreateAsync(KonsultasiFormModel model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, true, "Perangkat sedang offline. Anda dapat menyimpan sebagai Draft Offline terlebih dahulu.", null);

            try
            {
                var response = await _http.PostAsJsonAsync("api/konsultasi", model);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                {
                    var created = await response.Content.ReadFromJsonAsync<KonsultasiModel>();
                    return (true, false, "Permohonan konsultasi berhasil diajukan dengan status 'Diajukan'.", created);
                }

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal mengajukan permohonan konsultasi.");
                return (false, false, err, null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, true, "Tidak dapat terhubung ke server API. Simpan sebagai Draft Offline atau antrean sinkronisasi.", null);
            }
        }

        public async Task<(bool Success, string Message)> UpdateAsync(int id, KonsultasiUpdateRequest model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Ubah topik memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PutAsJsonAsync($"api/konsultasi/{id}", model);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                    return (true, "Topik dan deskripsi konsultasi berhasil diperbarui.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal memperbarui konsultasi.");
                return (false, err);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> SetujuiAsync(int id, int? dosenId)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Aksi persetujuan memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PutAsJsonAsync($"api/konsultasi/{id}/setujui", new { DosenId = dosenId });
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                    return (true, "Permohonan konsultasi berhasil disetujui.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menyetujui konsultasi.");
                return (false, err);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> TolakAsync(int id, KonsultasiTolakRequest model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Aksi penolakan memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PutAsJsonAsync($"api/konsultasi/{id}/tolak", model);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                    return (true, "Permohonan konsultasi telah ditolak.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menolak konsultasi.");
                return (false, err);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> SelesaikanAsync(int id, KonsultasiSelesaikanRequest model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Penyimpanan hasil konsultasi memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PutAsJsonAsync($"api/konsultasi/{id}/selesaikan", model);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                    return (true, "Catatan dosen tersimpan dan konsultasi telah selesai.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menyelesaikan konsultasi.");
                return (false, err);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> BatalkanAsync(int id, int? mahasiswaId = null, int? dosenId = null)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Pembatalan memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PutAsJsonAsync($"api/konsultasi/{id}/batalkan", new { MahasiswaId = mahasiswaId, DosenId = dosenId });
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                    return (true, "Konsultasi berhasil dibatalkan.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal membatalkan konsultasi.");
                return (false, err);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, bool IsNetworkFailure, string Message, KonsultasiModel? Updated)> CheckInAsync(int id, KonsultasiCheckInRequest model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, true, "Perangkat sedang offline.", null);

            try
            {
                var response = await _http.PostAsJsonAsync($"api/konsultasi/{id}/check-in", model);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                {
                    var updated = await response.Content.ReadFromJsonAsync<KonsultasiModel>();
                    if (updated != null)
                    {
                        await _localDb.SaveCacheAsync($"konsultasi_detail_{id}", updated);
                    }
                    return (true, false, "Check-in konsultasi berhasil dicatat di server.", updated);
                }

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal mengirim check-in.");
                return (false, false, err, null);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, true, "Tidak dapat terhubung ke server API.", null);
            }
        }

        private async Task<DataLoadResult<List<KonsultasiModel>>> FetchListWithCacheAsync(string endpoint, string cacheKey)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                return await LoadListFromCacheAsync(cacheKey, "Perangkat sedang dalam Mode Offline.");
            }

            try
            {
                var response = await _http.GetAsync(endpoint);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content.ReadFromJsonAsync<List<KonsultasiModel>>() ?? new();
                    await _localDb.SaveCacheAsync(cacheKey, data);
                    foreach (var item in data)
                    {
                        await _localDb.SaveCacheAsync($"konsultasi_detail_{item.KonsultasiId}", item);
                    }
                    _appState.SetLastSyncTime(DateTime.Now);

                    return new DataLoadResult<List<KonsultasiModel>>
                    {
                        Data = data,
                        IsSuccess = true,
                        FromCache = false,
                        HasCacheData = true,
                        CacheUpdatedAt = DateTime.Now
                    };
                }

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal memuat data konsultasi.");
                return new DataLoadResult<List<KonsultasiModel>>
                {
                    Data = new(),
                    IsSuccess = false,
                    ErrorMessage = err
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return await LoadListFromCacheAsync(cacheKey, "Server API tidak dapat dijangkau.");
            }
        }

        private async Task<DataLoadResult<List<KonsultasiModel>>> LoadListFromCacheAsync(string cacheKey, string reason)
        {
            var cached = await _localDb.GetCacheAsync<List<KonsultasiModel>>(cacheKey);
            if (cached.Found && cached.Data != null)
            {
                return new DataLoadResult<List<KonsultasiModel>>
                {
                    Data = cached.Data,
                    IsSuccess = true,
                    FromCache = true,
                    HasCacheData = true,
                    CacheUpdatedAt = cached.UpdatedAt,
                    ErrorMessage = $"{reason} Menampilkan data tersimpan (cache) yang mungkin bukan data terbaru."
                };
            }

            return new DataLoadResult<List<KonsultasiModel>>
            {
                Data = new(),
                IsSuccess = false,
                FromCache = true,
                HasCacheData = false,
                ErrorMessage = $"{reason} Data offline belum tersedia. Hubungkan ke internet lalu tekan Coba Lagi."
            };
        }

        private async Task<DataLoadResult<KonsultasiModel?>> LoadDetailFromCacheAsync(int id, string cacheKey, string reason)
        {
            var cached = await _localDb.GetCacheAsync<KonsultasiModel>(cacheKey);
            if (cached.Found && cached.Data != null)
            {
                return new DataLoadResult<KonsultasiModel?>
                {
                    Data = cached.Data,
                    IsSuccess = true,
                    FromCache = true,
                    HasCacheData = true,
                    CacheUpdatedAt = cached.UpdatedAt,
                    ErrorMessage = $"{reason} Menampilkan detail konsultasi dari cache lokal."
                };
            }

            return new DataLoadResult<KonsultasiModel?>
            {
                Data = null,
                IsSuccess = false,
                FromCache = true,
                HasCacheData = false,
                ErrorMessage = $"{reason} Data offline untuk konsultasi #{id} belum tersedia."
            };
        }
    }
}
