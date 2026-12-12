using System.Net.Http.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class DosenService
    {
        private readonly HttpClient _http;
        private readonly LocalDatabaseService _localDb;
        private readonly AppStateService _appState;
        private const string CacheKeyAll = "dosens_all";

        public DosenService(HttpClient http, LocalDatabaseService localDb, AppStateService appState)
        {
            _http = http;
            _localDb = localDb;
            _appState = appState;
        }

        public async Task<List<DosenModel>> GetAllAsync()
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                var cached = await _localDb.GetCacheAsync<List<DosenModel>>(CacheKeyAll);
                if (cached.Found && cached.Data != null) return cached.Data;
                throw new HttpRequestException("Perangkat sedang offline dan data cache dosen belum tersedia.");
            }

            try
            {
                var list = await _http.GetFromJsonAsync<List<DosenModel>>("api/dosen") ?? new List<DosenModel>();
                _appState.MarkApiReachable();
                await _localDb.SaveCacheAsync(CacheKeyAll, list);
                return list;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                throw;
            }
        }

        public async Task<DataLoadResult<List<DosenModel>>> GetAllWithCacheAsync()
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                var cached = await _localDb.GetCacheAsync<List<DosenModel>>(CacheKeyAll);
                if (cached.Found && cached.Data != null)
                {
                    return new DataLoadResult<List<DosenModel>>
                    {
                        Data = cached.Data,
                        IsSuccess = true,
                        FromCache = true,
                        HasCacheData = true,
                        CacheUpdatedAt = cached.UpdatedAt,
                        ErrorMessage = "Mode Offline: menampilkan daftar dosen dari cache lokal."
                    };
                }

                return new DataLoadResult<List<DosenModel>>
                {
                    Data = new(),
                    IsSuccess = false,
                    FromCache = true,
                    HasCacheData = false,
                    ErrorMessage = "Mode Offline dan cache dosen belum tersedia."
                };
            }

            try
            {
                var list = await GetAllAsync();
                return new DataLoadResult<List<DosenModel>>
                {
                    Data = list,
                    IsSuccess = true,
                    FromCache = false,
                    HasCacheData = true,
                    CacheUpdatedAt = DateTime.Now
                };
            }
            catch
            {
                var cached = await _localDb.GetCacheAsync<List<DosenModel>>(CacheKeyAll);
                if (cached.Found && cached.Data != null)
                {
                    return new DataLoadResult<List<DosenModel>>
                    {
                        Data = cached.Data,
                        IsSuccess = true,
                        FromCache = true,
                        HasCacheData = true,
                        CacheUpdatedAt = cached.UpdatedAt,
                        ErrorMessage = "API tidak dapat dijangkau. Menampilkan daftar dosen dari cache lokal."
                    };
                }

                return new DataLoadResult<List<DosenModel>>
                {
                    Data = new(),
                    IsSuccess = false,
                    FromCache = true,
                    HasCacheData = false,
                    ErrorMessage = "API tidak dapat dijangkau dan cache dosen belum tersedia."
                };
            }
        }

        public async Task<DosenModel?> GetByIdAsync(int id)
        {
            return await _http.GetFromJsonAsync<DosenModel>($"api/dosen/{id}");
        }

        public async Task<(bool Success, string Message)> CreateAsync(DosenModel dosen)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("api/dosen", dosen);
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode) return (true, "Berhasil menambahkan data dosen.");

                var msg = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menyimpan data dosen.");
                return (false, msg);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> UpdateAsync(int id, DosenModel dosen)
        {
            try
            {
                var response = await _http.PutAsJsonAsync($"api/dosen/{id}", dosen);
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode) return (true, "Berhasil memperbarui data dosen.");

                var msg = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal mengubah data dosen.");
                return (false, msg);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var response = await _http.DeleteAsync($"api/dosen/{id}");
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode) return (true, "Berhasil menghapus dosen.");

                var msg = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menghapus dosen.");
                return (false, msg);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }
    }
}
