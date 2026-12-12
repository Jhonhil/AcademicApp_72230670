using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Controllers
{
    [ApiController]
    public class KonsultasiController : ControllerBase
    {
        private readonly AcademicDbContext _context;

        public KonsultasiController(AcademicDbContext context)
        {
            _context = context;
        }

        [HttpGet("api/konsultasi/{id:int}")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KonsultasiReadDto>> GetById(int id)
        {
            var item = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id))
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            return Ok(item);
        }

        [HttpGet("api/mahasiswa/{mahasiswaId:int}/konsultasi")]
        [ProducesResponseType(typeof(IEnumerable<KonsultasiReadDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<KonsultasiReadDto>>> GetByMahasiswa(int mahasiswaId)
        {
            var mhsExists = await _context.Mahasiswas.AnyAsync(m => m.MahasiswaId == mahasiswaId);
            if (!mhsExists)
                return NotFound(new { message = $"Mahasiswa dengan ID {mahasiswaId} tidak ditemukan." });

            var list = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.MahasiswaId == mahasiswaId))
                .OrderByDescending(k => k.TanggalPengajuan)
                .ToListAsync();

            return Ok(list);
        }

        [HttpGet("api/dosen/{dosenId:int}/konsultasi")]
        [ProducesResponseType(typeof(IEnumerable<KonsultasiReadDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<KonsultasiReadDto>>> GetByDosen(int dosenId)
        {
            var dosenExists = await _context.Dosens.AnyAsync(d => d.DosenId == dosenId);
            if (!dosenExists)
                return NotFound(new { message = $"Dosen dengan ID {dosenId} tidak ditemukan." });

            var list = await ProjectKonsultasi(_context.Konsultasis
                    .Where(k => k.JadwalKonsultasi != null && k.JadwalKonsultasi.DosenId == dosenId))
                .OrderByDescending(k => k.TanggalPengajuan)
                .ToListAsync();

            return Ok(list);
        }

        [HttpPost("api/konsultasi")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<KonsultasiReadDto>> Create([FromBody] KonsultasiCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Topik))
                return BadRequest(new { message = "Topik konsultasi wajib diisi." });

            if (string.IsNullOrWhiteSpace(dto.Deskripsi))
                return BadRequest(new { message = "Deskripsi permasalahan wajib diisi." });

            var mahasiswa = await _context.Mahasiswas.FindAsync(dto.MahasiswaId);
            if (mahasiswa == null)
                return NotFound(new { message = $"Mahasiswa dengan ID {dto.MahasiswaId} tidak ditemukan." });

            var jadwal = await _context.JadwalKonsultasis
                .Include(j => j.DaftarKonsultasi)
                .FirstOrDefaultAsync(j => j.JadwalKonsultasiId == dto.JadwalKonsultasiId);

            if (jadwal == null)
                return NotFound(new { message = $"Jadwal konsultasi dengan ID {dto.JadwalKonsultasiId} tidak ditemukan." });

            // Aturan bisnis: Mahasiswa hanya boleh memilih jadwal milik dosen walinya
            if (jadwal.DosenId != mahasiswa.DosenId)
                return BadRequest(new { message = "Mahasiswa hanya boleh memilih jadwal milik dosen walinya sendiri." });

            // Aturan bisnis: Jadwal sudah lewat tidak dapat dipilih
            var today = DateOnly.FromDateTime(DateTime.Today);
            var nowTime = TimeOnly.FromDateTime(DateTime.Now);
            if (jadwal.Tanggal < today || (jadwal.Tanggal == today && jadwal.JamSelesai <= nowTime))
                return BadRequest(new { message = "Jadwal konsultasi yang dipilih sudah terlewat." });

            // Aturan bisnis: Satu jadwal hanya boleh dipilih oleh satu mahasiswa
            bool jadwalSedangDipakai = jadwal.StatusJadwal != StatusJadwalConstants.Tersedia ||
                jadwal.DaftarKonsultasi.Any(k =>
                    k.StatusKonsultasi == StatusKonsultasiConstants.Diajukan ||
                    k.StatusKonsultasi == StatusKonsultasiConstants.Disetujui ||
                    k.StatusKonsultasi == StatusKonsultasiConstants.Selesai);

            if (jadwalSedangDipakai)
                return Conflict(new { message = "Jadwal konsultasi ini sudah dipesan oleh mahasiswa lain atau tidak lagi tersedia." });

            // Unique constraint (MahasiswaId, JadwalKonsultasiId)
            bool sudahPernahMengajukan = await _context.Konsultasis.AnyAsync(k =>
                k.MahasiswaId == dto.MahasiswaId && k.JadwalKonsultasiId == dto.JadwalKonsultasiId);

            if (sudahPernahMengajukan)
                return Conflict(new { message = "Anda sudah pernah mengajukan konsultasi untuk jadwal ini." });

            var konsultasi = new Konsultasi
            {
                JadwalKonsultasiId = dto.JadwalKonsultasiId,
                MahasiswaId = dto.MahasiswaId,
                Topik = dto.Topik.Trim(),
                Deskripsi = dto.Deskripsi.Trim(),
                TanggalPengajuan = DateTime.Now,
                StatusKonsultasi = StatusKonsultasiConstants.Diajukan
            };

            jadwal.StatusJadwal = StatusJadwalConstants.Dipesan;
            _context.Konsultasis.Add(konsultasi);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict(new { message = "Gagal mengajukan konsultasi karena jadwal telah diambil secara bersamaan." });
            }

            var created = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == konsultasi.KonsultasiId))
                .FirstAsync();

            return CreatedAtAction(nameof(GetById), new { id = konsultasi.KonsultasiId }, created);
        }

        [HttpPut("api/konsultasi/{id:int}")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KonsultasiReadDto>> Update(int id, [FromBody] KonsultasiUpdateDto dto)
        {
            var konsultasi = await _context.Konsultasis.FindAsync(id);
            if (konsultasi == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            if (konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Diajukan)
                return BadRequest(new { message = "Topik dan deskripsi hanya dapat diubah ketika status masih 'Diajukan'." });

            if (string.IsNullOrWhiteSpace(dto.Topik) || string.IsNullOrWhiteSpace(dto.Deskripsi))
                return BadRequest(new { message = "Topik dan deskripsi wajib diisi." });

            konsultasi.Topik = dto.Topik.Trim();
            konsultasi.Deskripsi = dto.Deskripsi.Trim();

            await _context.SaveChangesAsync();

            var updated = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id)).FirstAsync();
            return Ok(updated);
        }

        [HttpPut("api/konsultasi/{id:int}/setujui")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KonsultasiReadDto>> Setujui(
            int id,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] KonsultasiSetujuiDto? dto = null)
        {
            var konsultasi = await _context.Konsultasis
                .Include(k => k.JadwalKonsultasi)
                .Include(k => k.Mahasiswa)
                .FirstOrDefaultAsync(k => k.KonsultasiId == id);

            if (konsultasi == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            var ownershipError = ValidateDosenOwnership(konsultasi, dto?.DosenId);
            if (ownershipError != null) return ownershipError;

            if (konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Diajukan)
                return BadRequest(new { message = $"Konsultasi berstatus '{konsultasi.StatusKonsultasi}' tidak dapat disetujui. Hanya status 'Diajukan' yang dapat disetujui." });

            konsultasi.StatusKonsultasi = StatusKonsultasiConstants.Disetujui;
            konsultasi.AlasanPenolakan = null;
            await _context.SaveChangesAsync();

            var updated = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id)).FirstAsync();
            return Ok(updated);
        }

        [HttpPut("api/konsultasi/{id:int}/tolak")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KonsultasiReadDto>> Tolak(int id, [FromBody] KonsultasiTolakDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.AlasanPenolakan))
                return BadRequest(new { message = "Alasan penolakan wajib diisi ketika menolak konsultasi." });

            var konsultasi = await _context.Konsultasis
                .Include(k => k.JadwalKonsultasi)
                .Include(k => k.Mahasiswa)
                .FirstOrDefaultAsync(k => k.KonsultasiId == id);

            if (konsultasi == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            var ownershipError = ValidateDosenOwnership(konsultasi, dto.DosenId);
            if (ownershipError != null) return ownershipError;

            if (konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Diajukan)
                return BadRequest(new { message = $"Konsultasi berstatus '{konsultasi.StatusKonsultasi}' tidak dapat ditolak. Hanya status 'Diajukan' yang dapat ditolak." });

            konsultasi.StatusKonsultasi = StatusKonsultasiConstants.Ditolak;
            konsultasi.AlasanPenolakan = dto.AlasanPenolakan.Trim();

            // Lepaskan kembali slot jadwal agar dapat dipilih mahasiswa lain jika jadwal belum dibatalkan
            if (konsultasi.JadwalKonsultasi != null && konsultasi.JadwalKonsultasi.StatusJadwal == StatusJadwalConstants.Dipesan)
            {
                konsultasi.JadwalKonsultasi.StatusJadwal = StatusJadwalConstants.Tersedia;
            }

            await _context.SaveChangesAsync();

            var updated = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id)).FirstAsync();
            return Ok(updated);
        }

        [HttpPut("api/konsultasi/{id:int}/selesaikan")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KonsultasiReadDto>> Selesaikan(int id, [FromBody] KonsultasiSelesaikanDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.CatatanDosen))
                return BadRequest(new { message = "Catatan hasil konsultasi wajib diisi." });

            var konsultasi = await _context.Konsultasis
                .Include(k => k.JadwalKonsultasi)
                .Include(k => k.Mahasiswa)
                .FirstOrDefaultAsync(k => k.KonsultasiId == id);

            if (konsultasi == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            var ownershipError = ValidateDosenOwnership(konsultasi, dto.DosenId);
            if (ownershipError != null) return ownershipError;

            if (konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Disetujui)
                return BadRequest(new { message = $"Konsultasi berstatus '{konsultasi.StatusKonsultasi}' tidak dapat diselesaikan. Hanya konsultasi berstatus 'Disetujui' yang dapat diselesaikan." });

            konsultasi.StatusKonsultasi = StatusKonsultasiConstants.Selesai;
            konsultasi.CatatanDosen = dto.CatatanDosen.Trim();
            await _context.SaveChangesAsync();

            var updated = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id)).FirstAsync();
            return Ok(updated);
        }

        [HttpPut("api/konsultasi/{id:int}/batalkan")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KonsultasiReadDto>> Batalkan(
            int id,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] KonsultasiBatalkanDto? dto = null)
        {
            var konsultasi = await _context.Konsultasis
                .Include(k => k.JadwalKonsultasi)
                .Include(k => k.Mahasiswa)
                .FirstOrDefaultAsync(k => k.KonsultasiId == id);

            if (konsultasi == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            if (dto?.MahasiswaId.HasValue == true && konsultasi.MahasiswaId != dto.MahasiswaId.Value)
                return StatusCode(StatusCodes.Status403Forbidden, new { message = "Mahasiswa hanya dapat membatalkan konsultasi miliknya sendiri." });

            var ownershipError = ValidateDosenOwnership(konsultasi, dto?.DosenId);
            if (ownershipError != null) return ownershipError;

            if (konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Diajukan &&
                konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Disetujui)
            {
                return BadRequest(new { message = $"Konsultasi berstatus '{konsultasi.StatusKonsultasi}' bersifat final dan tidak dapat dibatalkan." });
            }

            konsultasi.StatusKonsultasi = StatusKonsultasiConstants.Dibatalkan;

            if (konsultasi.JadwalKonsultasi != null && konsultasi.JadwalKonsultasi.StatusJadwal == StatusJadwalConstants.Dipesan)
            {
                konsultasi.JadwalKonsultasi.StatusJadwal = StatusJadwalConstants.Tersedia;
            }

            await _context.SaveChangesAsync();

            var updated = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id)).FirstAsync();
            return Ok(updated);
        }

        [HttpPost("api/konsultasi/{id:int}/check-in")]
        [ProducesResponseType(typeof(KonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<KonsultasiReadDto>> CheckIn(int id, [FromBody] KonsultasiCheckInDto dto)
        {
            var konsultasi = await _context.Konsultasis
                .Include(k => k.JadwalKonsultasi)
                .FirstOrDefaultAsync(k => k.KonsultasiId == id);

            if (konsultasi == null)
                return NotFound(new { message = $"Konsultasi dengan ID {id} tidak ditemukan." });

            if (konsultasi.StatusKonsultasi != StatusKonsultasiConstants.Disetujui)
                return BadRequest(new { message = "Check-in hanya dapat dilakukan untuk konsultasi berstatus 'Disetujui'." });

            if (konsultasi.JadwalKonsultasi == null)
                return BadRequest(new { message = "Data jadwal konsultasi tidak ditemukan." });

            if (!string.Equals(konsultasi.JadwalKonsultasi.Metode, MetodeKonsultasiConstants.TatapMuka, StringComparison.Ordinal))
                return BadRequest(new { message = "Check-in lokasi hanya berlaku untuk konsultasi metode 'TatapMuka'." });

            // Validasi: Check-in hanya satu kali (T20)
            if (konsultasi.WaktuCheckIn.HasValue)
                return Conflict(new { message = "Check-in sudah pernah dilakukan untuk konsultasi ini." });

            // Validasi koordinat dan akurasi (Bagian 7.3)
            if (double.IsNaN(dto.Latitude) || dto.Latitude < -90 || dto.Latitude > 90)
                return BadRequest(new { message = "Latitude tidak valid. Nilai harus berada antara -90 dan 90." });

            if (double.IsNaN(dto.Longitude) || dto.Longitude < -180 || dto.Longitude > 180)
                return BadRequest(new { message = "Longitude tidak valid. Nilai harus berada antara -180 dan 180." });

            if (dto.AkurasiLokasi.HasValue && (double.IsNaN(dto.AkurasiLokasi.Value) || dto.AkurasiLokasi.Value <= 0))
                return BadRequest(new { message = "Akurasi lokasi harus lebih besar dari 0 meter." });

            // Validasi waktu check-in di backend (Bagian 7.3)
            var checkInTime = dto.WaktuCheckIn?.LocalDateTime ?? DateTime.Now;
            var now = DateTime.Now;

            if (checkInTime > now.AddMinutes(5))
                return BadRequest(new { message = "Waktu check-in tidak valid karena melampaui waktu server saat ini." });

            var jadwalTanggal = konsultasi.JadwalKonsultasi.Tanggal;
            if (DateOnly.FromDateTime(checkInTime) != jadwalTanggal)
                return BadRequest(new { message = $"Check-in hanya diperbolehkan pada hari konsultasi ({jadwalTanggal:dd MMM yyyy})." });

            var jadwalMulai = jadwalTanggal.ToDateTime(konsultasi.JadwalKonsultasi.JamMulai);
            var earliestCheckIn = jadwalMulai.AddMinutes(-30);
            var latestCheckIn = jadwalMulai.AddMinutes(60);

            if (checkInTime < earliestCheckIn || checkInTime > latestCheckIn)
            {
                return BadRequest(new
                {
                    message = $"Check-in hanya diperbolehkan antara 30 menit sebelum ({earliestCheckIn:HH:mm}) hingga 60 menit sesudah jam mulai ({latestCheckIn:HH:mm})."
                });
            }

            konsultasi.WaktuCheckIn = checkInTime;
            konsultasi.LatitudeCheckIn = dto.Latitude;
            konsultasi.LongitudeCheckIn = dto.Longitude;
            konsultasi.AkurasiLokasi = dto.AkurasiLokasi;

            await _context.SaveChangesAsync();

            var updated = await ProjectKonsultasi(_context.Konsultasis.Where(k => k.KonsultasiId == id)).FirstAsync();
            return Ok(updated);
        }

        private ActionResult? ValidateDosenOwnership(Konsultasi konsultasi, int? dosenId)
        {
            if (dosenId.HasValue)
            {
                var jadwalDosenId = konsultasi.JadwalKonsultasi?.DosenId;
                var waliDosenId = konsultasi.Mahasiswa?.DosenId;
                if (jadwalDosenId != dosenId.Value || waliDosenId != dosenId.Value)
                {
                    return StatusCode(StatusCodes.Status403Forbidden,
                        new { message = "Dosen hanya dapat memproses konsultasi mahasiswa bimbingannya sendiri." });
                }
            }
            return null;
        }

        private static IQueryable<KonsultasiReadDto> ProjectKonsultasi(IQueryable<Konsultasi> query)
        {
            return query.Select(k => new KonsultasiReadDto
            {
                KonsultasiId = k.KonsultasiId,
                JadwalKonsultasiId = k.JadwalKonsultasiId,
                MahasiswaId = k.MahasiswaId,
                NimMahasiswa = k.Mahasiswa != null ? k.Mahasiswa.Nim : "-",
                NamaMahasiswa = k.Mahasiswa != null ? k.Mahasiswa.NamaMahasiswa : "-",
                EmailMahasiswa = k.Mahasiswa != null ? k.Mahasiswa.Email : "-",
                AngkatanMahasiswa = k.Mahasiswa != null ? k.Mahasiswa.Angkatan : 0,
                DosenId = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.DosenId : 0,
                NamaDosen = k.JadwalKonsultasi != null && k.JadwalKonsultasi.Dosen != null
                    ? k.JadwalKonsultasi.Dosen.NamaDosen
                    : "-",
                Tanggal = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.Tanggal : default,
                JamMulai = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.JamMulai : default,
                JamSelesai = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.JamSelesai : default,
                Metode = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.Metode : "-",
                Lokasi = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.Lokasi : "-",
                KeteranganJadwal = k.JadwalKonsultasi != null ? k.JadwalKonsultasi.Keterangan : null,
                Topik = k.Topik,
                Deskripsi = k.Deskripsi,
                TanggalPengajuan = k.TanggalPengajuan,
                StatusKonsultasi = k.StatusKonsultasi,
                AlasanPenolakan = k.AlasanPenolakan,
                CatatanDosen = k.CatatanDosen,
                WaktuCheckIn = k.WaktuCheckIn,
                LatitudeCheckIn = k.LatitudeCheckIn,
                LongitudeCheckIn = k.LongitudeCheckIn,
                AkurasiLokasi = k.AkurasiLokasi
            });
        }
    }
}
