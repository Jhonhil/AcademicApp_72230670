using AcademicHybridApp.Services;
using Microsoft.Extensions.Logging;

namespace AcademicHybridApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            // Port disesuaikan dengan port aktif API (5057)
            string apiBaseUrl = "http://localhost:5057/";
            if (DeviceInfo.Platform == DevicePlatform.Android)
            {
                apiBaseUrl = "http://10.0.2.2:5057/"; // IP localhost khusus emulator Android
            }

            builder.Services.AddScoped(sp =>
            {
#if ANDROID && DEBUG
                var handler = new SocketsHttpHandler();
                return new HttpClient(handler)
                {
                    BaseAddress = new Uri(apiBaseUrl),
                    Timeout = TimeSpan.FromSeconds(10)
                };
#else
                return new HttpClient
                {
                    BaseAddress = new Uri(apiBaseUrl),
                    Timeout = TimeSpan.FromSeconds(10)
                };
#endif
            });

            // State, Local SQLite, Geolocation
            builder.Services.AddSingleton<AppStateService>();
            builder.Services.AddSingleton<LocalDatabaseService>();
            builder.Services.AddSingleton<GeolocationService>();

            // API & Sync Services
            builder.Services.AddScoped<DosenService>();
            builder.Services.AddScoped<MahasiswaService>();
            builder.Services.AddScoped<JadwalKonsultasiService>();
            builder.Services.AddScoped<KonsultasiService>();
            builder.Services.AddScoped<SyncService>();

            return builder.Build();
        }
    }
}
