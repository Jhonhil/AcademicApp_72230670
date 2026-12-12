using System.Net.Http.Json;
using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class MahasiswaService
    {
        private readonly HttpClient _http;
        private readonly LocalDatabaseService _localDb;
        private readonly AppStateService _appState;
        private const string CacheKeyAll = "mahasiswas_all";

        public MahasiswaService(HttpClient http, LocalDatabaseService localDb, AppStateService appState)
        {
            _http = http;
            _localDb = localDb;
            _appState = appState;
        }

        public async Task<List<MahasiswaModel>> GetAllAsync()
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                var cached = await _localDb.GetCacheAsync<List<MahasiswaModel>>(CacheKeyAll);
                if (cached.Found && cached.Data != null) return cached.Data;
                throw new HttpRequestException("Perangkat sedang offline dan data cache mahasiswa belum tersedia.");
            }

            try
            {
                var list = await _http.GetFromJsonAsync<List<MahasiswaModel>>("api/mahasiswa") ?? new List<MahasiswaModel>();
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

        public async Task<DataLoadResult<List<MahasiswaModel>>> GetAllWithCacheAsync()
        {
            if (_appState.IsSimulatedOffline || !_appState.HasNetworkAccess)
            {
                var cached = await _localDb.GetCacheAsync<List<MahasiswaModel>>(CacheKeyAll);
                if (cached.Found && cached.Data != null)
                {
                    return new DataLoadResult<List<MahasiswaModel>>
                    {
                        Data = cached.Data,
                        IsSuccess = true,
                        FromCache = true,
                        HasCacheData = true,
                        CacheUpdatedAt = cached.UpdatedAt,
                        ErrorMessage = "Mode Offline: menampilkan daftar mahasiswa dari cache lokal."
                    };
                }

                return new DataLoadResult<List<MahasiswaModel>>
                {
                    Data = new(),
                    IsSuccess = false,
                    FromCache = true,
                    HasCacheData = false,
                    ErrorMessage = "Mode Offline dan cache mahasiswa belum tersedia."
                };
            }

            try
            {
                var list = await GetAllAsync();
                return new DataLoadResult<List<MahasiswaModel>>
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
                var cached = await _localDb.GetCacheAsync<List<MahasiswaModel>>(CacheKeyAll);
                if (cached.Found && cached.Data != null)
                {
                    return new DataLoadResult<List<MahasiswaModel>>
                    {
                        Data = cached.Data,
                        IsSuccess = true,
                        FromCache = true,
                        HasCacheData = true,
                        CacheUpdatedAt = cached.UpdatedAt,
                        ErrorMessage = "API tidak dapat dijangkau. Menampilkan daftar mahasiswa dari cache lokal."
                    };
                }

                return new DataLoadResult<List<MahasiswaModel>>
                {
                    Data = new(),
                    IsSuccess = false,
                    FromCache = true,
                    HasCacheData = false,
                    ErrorMessage = "API tidak dapat dijangkau dan cache mahasiswa belum tersedia."
                };
            }
        }

        public async Task<MahasiswaModel?> GetByIdAsync(int id)
        {
            return await _http.GetFromJsonAsync<MahasiswaModel>($"api/mahasiswa/{id}");
        }

        public async Task<(bool Success, string Message)> CreateAsync(MahasiswaModel m)
        {
            try
            {
                var response = await _http.PostAsJsonAsync("api/mahasiswa", m);
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode) return (true, "Berhasil menambahkan mahasiswa.");

                var msg = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menambahkan mahasiswa.");
                return (false, msg);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _appState.MarkApiUnreachable();
                return (false, "Tidak dapat terhubung ke server API.");
            }
        }

        public async Task<(bool Success, string Message)> UpdateAsync(int id, MahasiswaModel m)
        {
            try
            {
                var response = await _http.PutAsJsonAsync($"api/mahasiswa/{id}", m);
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode) return (true, "Berhasil mengubah data mahasiswa.");

                var msg = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal mengubah data mahasiswa.");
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
                var response = await _http.DeleteAsync($"api/mahasiswa/{id}");
                _appState.MarkApiReachable();
                if (response.IsSuccessStatusCode) return (true, "Berhasil menghapus mahasiswa.");

                var msg = await ApiErrorHelper.ReadErrorMessageAsync(response, "Gagal menghapus mahasiswa.");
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
