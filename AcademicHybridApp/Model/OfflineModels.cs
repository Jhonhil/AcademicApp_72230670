using System.ComponentModel.DataAnnotations;

namespace AcademicHybridApp.Models
{
    public class DraftKonsultasiModel
    {
        public int LocalId { get; set; }
        public int MahasiswaId { get; set; }
        public int? JadwalKonsultasiId { get; set; }
        public string? JadwalLabel { get; set; }

        [Required(ErrorMessage = "Topik draft wajib diisi.")]
        [StringLength(150, ErrorMessage = "Topik maksimal 150 karakter.")]
        public string Topik { get; set; } = string.Empty;

        [Required(ErrorMessage = "Deskripsi draft wajib diisi.")]
        [StringLength(1000, ErrorMessage = "Deskripsi maksimal 1.000 karakter.")]
        public string Deskripsi { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }

    public class SyncQueueItem
    {
        public int LocalId { get; set; }
        public string EntityType { get; set; } = string.Empty; // "CheckIn" atau "Konsultasi"
        public int EntityId { get; set; }                      // KonsultasiId atau LocalDraftId
        public string Operation { get; set; } = "POST";
        public string PayloadJson { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string SyncStatus { get; set; } = "Pending";    // "Pending", "Synced", "Failed"
        public int RetryCount { get; set; }
        public string? LastError { get; set; }
    }

    public class ActiveUserSession
    {
        public string UserType { get; set; } = "Admin"; // "Admin", "Mahasiswa", "Dosen"
        public int ActiveDosenId { get; set; }
        public int ActiveMahasiswaId { get; set; }
        public string DisplayName { get; set; } = "Petugas Akademik";
        public string Subtitle { get; set; } = "Mode CRUD Dosen & Mahasiswa";
        public int MahasiswaDosenWaliId { get; set; }
        public string MahasiswaDosenWaliNama { get; set; } = "-";
    }

    public class DataLoadResult<T>
    {
        public T Data { get; set; } = default!;
        public bool IsSuccess { get; set; }
        public bool FromCache { get; set; }
        public bool HasCacheData { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime? CacheUpdatedAt { get; set; }
    }

    public class GeolocationResult
    {
        public bool Success { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double? Accuracy { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class SyncSummaryResult
    {
        public int TotalProcessed { get; set; }
        public int Succeeded { get; set; }
        public int Failed { get; set; }
        public bool CacheRefreshed { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
