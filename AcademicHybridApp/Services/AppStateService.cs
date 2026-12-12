using AcademicHybridApp.Models;

namespace AcademicHybridApp.Services
{
    public class AppStateService
    {
        private const string KeyUserType = "ActiveUserType";
        private const string KeyDosenId = "ActiveDosenId";
        private const string KeyMahasiswaId = "ActiveMahasiswaId";
        private const string KeyDisplayName = "ActiveUserDisplayName";
        private const string KeySubtitle = "ActiveUserSubtitle";
        private const string KeyMahasiswaDosenWaliId = "ActiveMahasiswaDosenWaliId";
        private const string KeyMahasiswaDosenWaliNama = "ActiveMahasiswaDosenWaliNama";
        private const string KeyLastSync = "LastSyncTime";
        private const string KeySimulateOffline = "SimulateOfflineMode";

        public event Action? OnStateChanged;

        public ActiveUserSession Session { get; private set; }
        public bool IsSimulatedOffline { get; private set; }
        public bool IsApiUnreachable { get; private set; }
        public DateTime? LastSyncTime { get; private set; }

        public bool HasNetworkAccess =>
            Connectivity.Current.NetworkAccess == NetworkAccess.Internet ||
            Connectivity.Current.NetworkAccess == NetworkAccess.ConstrainedInternet;

        public bool IsOnline => !IsSimulatedOffline && HasNetworkAccess && !IsApiUnreachable;

        public AppStateService()
        {
            Session = LoadSessionFromPreferences();
            IsSimulatedOffline = Preferences.Default.Get(KeySimulateOffline, false);
            var lastSyncStr = Preferences.Default.Get(KeyLastSync, string.Empty);
            if (DateTime.TryParse(lastSyncStr, out var parsed))
            {
                LastSyncTime = parsed;
            }

            try
            {
                Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
            }
            catch
            {
                // Abaikan jika platform test tidak mendukung event connectivity
            }
        }

        private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
        {
            if (e.NetworkAccess == NetworkAccess.Internet)
            {
                IsApiUnreachable = false;
            }
            NotifyStateChanged();
        }

        private static ActiveUserSession LoadSessionFromPreferences()
        {
            return new ActiveUserSession
            {
                UserType = Preferences.Default.Get(KeyUserType, "Admin"),
                ActiveDosenId = Preferences.Default.Get(KeyDosenId, 0),
                ActiveMahasiswaId = Preferences.Default.Get(KeyMahasiswaId, 0),
                DisplayName = Preferences.Default.Get(KeyDisplayName, "Petugas Akademik"),
                Subtitle = Preferences.Default.Get(KeySubtitle, "Mode CRUD Dosen & Mahasiswa"),
                MahasiswaDosenWaliId = Preferences.Default.Get(KeyMahasiswaDosenWaliId, 0),
                MahasiswaDosenWaliNama = Preferences.Default.Get(KeyMahasiswaDosenWaliNama, "-")
            };
        }

        public void SetAdminMode()
        {
            Session = new ActiveUserSession
            {
                UserType = "Admin",
                ActiveDosenId = 0,
                ActiveMahasiswaId = 0,
                DisplayName = "Petugas Akademik",
                Subtitle = "Mode CRUD Dosen & Mahasiswa",
                MahasiswaDosenWaliId = 0,
                MahasiswaDosenWaliNama = "-"
            };
            SaveSession();
            NotifyStateChanged();
        }

        public void SetDosenMode(DosenModel dosen)
        {
            Session = new ActiveUserSession
            {
                UserType = "Dosen",
                ActiveDosenId = dosen.DosenId,
                ActiveMahasiswaId = 0,
                DisplayName = dosen.NamaDosen,
                Subtitle = $"NIDN: {dosen.Nidn} • {dosen.Prodi}",
                MahasiswaDosenWaliId = 0,
                MahasiswaDosenWaliNama = "-"
            };
            SaveSession();
            NotifyStateChanged();
        }

        public void SetMahasiswaMode(MahasiswaModel mhs)
        {
            Session = new ActiveUserSession
            {
                UserType = "Mahasiswa",
                ActiveDosenId = 0,
                ActiveMahasiswaId = mhs.MahasiswaId,
                DisplayName = mhs.NamaMahasiswa,
                Subtitle = $"NIM: {mhs.Nim} • Angkatan {mhs.Angkatan}",
                MahasiswaDosenWaliId = mhs.DosenId,
                MahasiswaDosenWaliNama = mhs.NamaDosenWali
            };
            SaveSession();
            NotifyStateChanged();
        }

        public void SetSimulatedOffline(bool offline)
        {
            IsSimulatedOffline = offline;
            Preferences.Default.Set(KeySimulateOffline, offline);
            if (!offline)
            {
                IsApiUnreachable = false;
            }
            NotifyStateChanged();
        }

        public void MarkApiReachable()
        {
            if (IsApiUnreachable)
            {
                IsApiUnreachable = false;
                NotifyStateChanged();
            }
        }

        public void MarkApiUnreachable()
        {
            if (!IsApiUnreachable)
            {
                IsApiUnreachable = true;
                NotifyStateChanged();
            }
        }

        public void SetLastSyncTime(DateTime time)
        {
            LastSyncTime = time;
            Preferences.Default.Set(KeyLastSync, time.ToString("O"));
            NotifyStateChanged();
        }

        private void SaveSession()
        {
            Preferences.Default.Set(KeyUserType, Session.UserType);
            Preferences.Default.Set(KeyDosenId, Session.ActiveDosenId);
            Preferences.Default.Set(KeyMahasiswaId, Session.ActiveMahasiswaId);
            Preferences.Default.Set(KeyDisplayName, Session.DisplayName);
            Preferences.Default.Set(KeySubtitle, Session.Subtitle);
            Preferences.Default.Set(KeyMahasiswaDosenWaliId, Session.MahasiswaDosenWaliId);
            Preferences.Default.Set(KeyMahasiswaDosenWaliNama, Session.MahasiswaDosenWaliNama);
        }

        public void NotifyStateChanged()
        {
            OnStateChanged?.Invoke();
        }
    }
}
