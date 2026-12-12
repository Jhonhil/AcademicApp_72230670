using System.Net.Http.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class JadwalKonsultasiService
    {
        private readonly HttpClient _http;
        private readonly LocalDatabaseService _localDb;
        private readonly AppStateService _appState;

        public JadwalKonsultasiService(HttpClient http, LocalDatabaseService localDb, AppStateService appState)
        {
            _http = http;
            _localDb = localDb;
            _appState = appState;
        }

        public async Task<DataLoadResult<List<JadwalKonsultasiModel>>> GetByDosenAsync(int dosenId)
        {
            var cacheKey = $"jadwal_dosen_{dosenId}";
            return await FetchWithCacheAsync($"api/dosen/{dosenId}/jadwal-konsultasi", cacheKey);
        }

        public async Task<DataLoadResult<List<JadwalKonsultasiModel>>> GetTersediaByDosenAsync(int dosenId)
        {
            var cacheKey = $"jadwal_tersedia_dosen_{dosenId}";
            return await FetchWithCacheAsync($"api/dosen/{dosenId}/jadwal-konsultasi/tersedia", cacheKey);
        }

        public async Task<JadwalKonsultasiModel?> GetByIdAsync(int id)
        {
            if (!_appState.IsOnline)
            {
                var cached = await _localDb.GetCacheAsync<JadwalKonsultasiModel>($"jadwal_detail_{id}");
                return cached.Found ? cached.Data : null;
            }

            try
            {
                var data = await _http.GetFromJsonAsync<JadwalKonsultasiModel>($"api/jadwal-konsultasi/{id}");
                _appState.MarkApiReachable();
                if (data != null)
                {
                    await _localDb.SaveCacheAsync($"jadwal_detail_{id}", data);
                }
                return data;
            }
            catch
            {
                _appState.MarkApiUnreachable();
                var cached = await _localDb.GetCacheAsync<JadwalKonsultasiModel>($"jadwal_detail_{id}");
                return cached.Found ? cached.Data : null;
            }
        }

        public async Task<(bool Success, string Message)> CreateAsync(JadwalKonsultasiFormModel model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Fitur pembuatan jadwal memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PostAsJsonAsync("api/jadwal-konsultasi", model);
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode)
                    return (true, "Jadwal konsultasi berhasil ditambahkan.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menambahkan jadwal konsultasi.");
                return (false, err);
            }
            catch (HttpRequestException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API. Periksa koneksi atau status server.");
            }
            catch (TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Permintaan ke server timeout. Silakan coba lagi.");
            }
        }

        public async Task<(bool Success, string Message)> UpdateAsync(int id, JadwalKonsultasiFormModel model)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Fitur ubah jadwal memerlukan koneksi ke server.");

            try
            {
                var response = await _http.PutAsJsonAsync($"api/jadwal-konsultasi/{id}", model);
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode)
                    return (true, "Jadwal konsultasi berhasil diperbarui.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal memperbarui jadwal konsultasi.");
                return (false, err);
            }
            catch (HttpRequestException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
            catch (TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Permintaan ke server timeout.");
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
                return (false, "Perangkat sedang offline. Fitur hapus jadwal memerlukan koneksi ke server.");

            try
            {
                var response = await _http.DeleteAsync($"api/jadwal-konsultasi/{id}");
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode)
                    return (true, "Jadwal konsultasi berhasil dihapus.");

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menghapus jadwal konsultasi.");
                return (false, err);
            }
            catch (HttpRequestException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
            catch (TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Permintaan ke server timeout.");
            }
        }

        private async Task<DataLoadResult<List<JadwalKonsultasiModel>>> FetchWithCacheAsync(string endpoint, string cacheKey)
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                return await LoadFromCacheResultAsync(cacheKey, "Perangkat sedang dalam Mode Offline.");
            }

            try
            {
                var response = await _http.GetAsync(endpoint);
                _appState.MarkApiReachable();

                if (response.IsSuccessStatusCode)
                {
                    var data = await response.Content.ReadFromJsonAsync<List<JadwalKonsultasiModel>>() ?? new();
                    await _localDb.SaveCacheAsync(cacheKey, data);
                    _appState.SetLastSyncTime(DateTime.Now);

                    return new DataLoadResult<List<JadwalKonsultasiModel>>
                    {
                        Data = data,
                        IsSuccess = true,
                        FromCache = false,
                        HasCacheData = true,
                        CacheUpdatedAt = DateTime.Now
                    };
                }

                var err = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal memuat daftar jadwal konsultasi.");
                return new DataLoadResult<List<JadwalKonsultasiModel>>
                {
                    Data = new(),
                    IsSuccess = false,
                    ErrorMessage = err
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return await LoadFromCacheResultAsync(cacheKey, "Server API tidak dapat dijangkau.");
            }
        }

        private async Task<DataLoadResult<List<JadwalKonsultasiModel>>> LoadFromCacheResultAsync(string cacheKey, string reason)
        {
            var cached = await _localDb.GetCacheAsync<List<JadwalKonsultasiModel>>(cacheKey);
            if (cached.Found && cached.Data != null)
            {
                return new DataLoadResult<List<JadwalKonsultasiModel>>
                {
                    Data = cached.Data,
                    IsSuccess = true,
                    FromCache = true,
                    HasCacheData = true,
                    CacheUpdatedAt = cached.UpdatedAt,
                    ErrorMessage = $"{reason} Menampilkan data tersimpan (cache) yang mungkin bukan data terbaru."
                };
            }

            return new DataLoadResult<List<JadwalKonsultasiModel>>
            {
                Data = new(),
                IsSuccess = false,
                FromCache = true,
                HasCacheData = false,
                ErrorMessage = $"{reason} Data offline belum tersedia untuk halaman ini. Hubungkan ke internet lalu tekan Coba Lagi."
            };
        }
    }
}
