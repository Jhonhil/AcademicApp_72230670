using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class GeolocationService
    {
        public async Task<GeolocationResult> GetCurrentLocationAsync()
        {
            try
            {
                // Meminta izin lokasi pada Main Thread sesuai ketentuan .NET MAUI Essentials
                var status = await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    var currentStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                    if (currentStatus != PermissionStatus.Granted)
                    {
                        currentStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                    }
                    return currentStatus;
                });

                if (status != PermissionStatus.Granted)
                {
                    return new GeolocationResult
                    {
                        Success = false,
                        Message = "Izin lokasi ditolak. Mohon berikan izin akses lokasi pada pengaturan perangkat agar Anda dapat melakukan check-in tatap muka."
                    };
                }

                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(15));
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(18));

                var location = await MainThread.InvokeOnMainThreadAsync(async () =>
                    await Geolocation.Default.GetLocationAsync(request, cts.Token));

                if (location == null)
                {
                    return new GeolocationResult
                    {
                        Success = false,
                        Message = "Lokasi perangkat gagal diperoleh. Pastikan sinyal GPS aktif lalu coba lagi."
                    };
                }

                if (location.Latitude < -90 || location.Latitude > 90 ||
                    location.Longitude < -180 || location.Longitude > 180)
                {
                    return new GeolocationResult
                    {
                        Success = false,
                        Message = "Koordinat lokasi yang diperoleh tidak valid."
                    };
                }

                double? accuracy = location.Accuracy.HasValue && location.Accuracy.Value > 0
                    ? Math.Round(location.Accuracy.Value, 2)
                    : null;

                return new GeolocationResult
                {
                    Success = true,
                    Latitude = Math.Round(location.Latitude, 6),
                    Longitude = Math.Round(location.Longitude, 6),
                    Accuracy = accuracy,
                    Timestamp = DateTimeOffset.Now,
                    Message = "Koordinat lokasi berhasil diperoleh."
                };
            }
            catch (FeatureNotSupportedException)
            {
                return new GeolocationResult
                {
                    Success = false,
                    Message = "Fitur Geolocation tidak didukung pada perangkat ini."
                };
            }
            catch (FeatureNotEnabledException)
            {
                return new GeolocationResult
                {
                    Success = false,
                    Message = "Layanan lokasi (GPS) pada perangkat belum aktif. Silakan aktifkan lokasi terlebih dahulu lalu coba lagi."
                };
            }
            catch (PermissionException)
            {
                return new GeolocationResult
                {
                    Success = false,
                    Message = "Akses lokasi ditolak oleh sistem. Aktifkan izin lokasi di pengaturan aplikasi untuk melanjutkan check-in."
                };
            }
            catch (TaskCanceledException)
            {
                return new GeolocationResult
                {
                    Success = false,
                    Message = "Pengambilan lokasi melebihi batas waktu (timeout). Silakan coba lagi di area dengan sinyal GPS lebih baik."
                };
            }
            catch (Exception ex)
            {
                return new GeolocationResult
                {
                    Success = false,
                    Message = $"Gagal mengambil lokasi perangkat: {ex.Message}"
                };
            }
        }
    }
}
