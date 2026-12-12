namespace AcademicHybridApp.Services
{
    public static class UiHelper
    {
        public static string GetStatusKonsultasiBadge(string? status) => status switch
        {
            "Diajukan" => "bg-warning text-dark",
            "Disetujui" => "bg-primary",
            "Selesai" => "bg-success",
            "Ditolak" => "bg-danger",
            "Dibatalkan" => "bg-secondary",
            _ => "bg-light text-dark border"
        };

        public static string GetStatusJadwalBadge(string? status) => status switch
        {
            "Tersedia" => "bg-success",
            "Dipesan" => "bg-primary",
            "Dibatalkan" => "bg-secondary",
            _ => "bg-light text-dark border"
        };

        public static string GetMetodeBadge(string? metode) => metode switch
        {
            "TatapMuka" => "bg-info text-dark",
            "Online" => "bg-dark",
            _ => "bg-secondary"
        };

        public static string FormatMetode(string? metode) => metode switch
        {
            "TatapMuka" => "Tatap Muka",
            "Online" => "Online",
            _ => metode ?? "-"
        };

        public static string GetSyncStatusBadge(string? status) => status switch
        {
            "Pending" => "bg-warning text-dark",
            "Synced" => "bg-success",
            "Failed" => "bg-danger",
            _ => "bg-secondary"
        };
    }
}
