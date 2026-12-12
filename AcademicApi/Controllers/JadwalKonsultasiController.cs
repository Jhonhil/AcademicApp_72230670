using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Controllers
{
    [ApiController]
    public class JadwalKonsultasiController : ControllerBase
    {
        private readonly AcademicDbContext _context;

        private static readonly HashSet<string> ValidMetode = new(StringComparer.Ordinal)
        {
            MetodeKonsultasiConstants.TatapMuka,
            MetodeKonsultasiConstants.Online
        };

        private static readonly HashSet<string> ValidStatus = new(StringComparer.Ordinal)
        {
            StatusJadwalConstants.Tersedia,
            StatusJadwalConstants.Dipesan,
            StatusJadwalConstants.Dibatalkan
        };

        public JadwalKonsultasiController(AcademicDbContext context)
        {
            _context = context;
        }

        [HttpGet("api/jadwal-konsultasi")]
        [ProducesResponseType(typeof(IEnumerable<JadwalKonsultasiReadDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<JadwalKonsultasiReadDto>>> GetAll()
        {
            var list = await ProjectJadwal(_context.JadwalKonsultasis)
                .OrderBy(j => j.Tanggal)
                .ThenBy(j => j.JamMulai)
                .ToListAsync();

            return Ok(list);
        }

        [HttpGet("api/jadwal-konsultasi/{id:int}")]
        [ProducesResponseType(typeof(JadwalKonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<JadwalKonsultasiReadDto>> GetById(int id)
        {
            var item = await ProjectJadwal(_context.JadwalKonsultasis.Where(j => j.JadwalKonsultasiId == id))
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound(new { message = $"Jadwal konsultasi dengan ID {id} tidak ditemukan." });

            return Ok(item);
        }

        [HttpGet("api/dosen/{dosenId:int}/jadwal-konsultasi")]
        [ProducesResponseType(typeof(IEnumerable<JadwalKonsultasiReadDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<JadwalKonsultasiReadDto>>> GetByDosen(int dosenId)
        {
            var dosenExists = await _context.Dosens.AnyAsync(d => d.DosenId == dosenId);
            if (!dosenExists)
                return NotFound(new { message = $"Dosen dengan ID {dosenId} tidak ditemukan." });

            var list = await ProjectJadwal(_context.JadwalKonsultasis.Where(j => j.DosenId == dosenId))
                .OrderBy(j => j.Tanggal)
                .ThenBy(j => j.JamMulai)
                .ToListAsync();

            return Ok(list);
        }

        [HttpGet("api/dosen/{dosenId:int}/jadwal-konsultasi/tersedia")]
        [ProducesResponseType(typeof(IEnumerable<JadwalKonsultasiReadDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IEnumerable<JadwalKonsultasiReadDto>>> GetTersediaByDosen(int dosenId)
        {
            var dosenExists = await _context.Dosens.AnyAsync(d => d.DosenId == dosenId);
            if (!dosenExists)
                return NotFound(new { message = $"Dosen dengan ID {dosenId} tidak ditemukan." });

            var today = DateOnly.FromDateTime(DateTime.Today);
            var nowTime = TimeOnly.FromDateTime(DateTime.Now);

            var candidates = await _context.JadwalKonsultasis
                .Include(j => j.Dosen)
                .Include(j => j.DaftarKonsultasi)
                .Where(j => j.DosenId == dosenId && j.StatusJadwal == StatusJadwalConstants.Tersedia)
                .ToListAsync();

            var list = candidates
                .Where(j =>
                    (j.Tanggal > today || (j.Tanggal == today && j.JamSelesai > nowTime)) &&
                    !j.DaftarKonsultasi.Any(k =>
                        k.StatusKonsultasi == StatusKonsultasiConstants.Diajukan ||
                        k.StatusKonsultasi == StatusKonsultasiConstants.Disetujui ||
                        k.StatusKonsultasi == StatusKonsultasiConstants.Selesai))
                .OrderBy(j => j.Tanggal)
                .ThenBy(j => j.JamMulai)
                .Select(MapToReadDto)
                .ToList();

            return Ok(list);
        }

        [HttpPost("api/jadwal-konsultasi")]
        [ProducesResponseType(typeof(JadwalKonsultasiReadDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<JadwalKonsultasiReadDto>> Create([FromBody] JadwalKonsultasiCreateUpdateDto dto)
        {
            var validationError = await ValidateJadwalAsync(dto, existingId: null);
            if (validationError != null)
                return validationError;

            var jadwal = new JadwalKonsultasi
            {
                DosenId = dto.DosenId,
                Tanggal = dto.Tanggal,
                JamMulai = dto.JamMulai,
                JamSelesai = dto.JamSelesai,
                Metode = dto.Metode.Trim(),
                Lokasi = dto.Lokasi.Trim(),
                Keterangan = string.IsNullOrWhiteSpace(dto.Keterangan) ? null : dto.Keterangan.Trim(),
                StatusJadwal = StatusJadwalConstants.Tersedia
            };

            _context.JadwalKonsultasis.Add(jadwal);
            await _context.SaveChangesAsync();

            var created = await ProjectJadwal(_context.JadwalKonsultasis.Where(j => j.JadwalKonsultasiId == jadwal.JadwalKonsultasiId))
                .FirstAsync();

            return CreatedAtAction(nameof(GetById), new { id = jadwal.JadwalKonsultasiId }, created);
        }

        [HttpPut("api/jadwal-konsultasi/{id:int}")]
        [ProducesResponseType(typeof(JadwalKonsultasiReadDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<JadwalKonsultasiReadDto>> Update(int id, [FromBody] JadwalKonsultasiCreateUpdateDto dto)
        {
            var jadwal = await _context.JadwalKonsultasis
                .Include(j => j.DaftarKonsultasi)
                .FirstOrDefaultAsync(j => j.JadwalKonsultasiId == id);

            if (jadwal == null)
                return NotFound(new { message = $"Jadwal konsultasi dengan ID {id} tidak ditemukan." });

            bool hasActiveKonsultasi = jadwal.DaftarKonsultasi.Any(k =>
                k.StatusKonsultasi == StatusKonsultasiConstants.Diajukan ||
                k.StatusKonsultasi == StatusKonsultasiConstants.Disetujui ||
                k.StatusKonsultasi == StatusKonsultasiConstants.Selesai);

            if (jadwal.StatusJadwal == StatusJadwalConstants.Dipesan || hasActiveKonsultasi)
                return Conflict(new { message = "Jadwal yang sudah dipilih mahasiswa tidak dapat diubah." });

            var validationError = await ValidateJadwalAsync(dto, existingId: id);
            if (validationError != null)
                return validationError;

            if (!string.IsNullOrWhiteSpace(dto.StatusJadwal))
            {
                var requestedStatus = dto.StatusJadwal.Trim();
                if (!ValidStatus.Contains(requestedStatus) || requestedStatus == StatusJadwalConstants.Dipesan)
                    return BadRequest(new { message = "Status jadwal hanya boleh diubah ke 'Tersedia' atau 'Dibatalkan'." });

                jadwal.StatusJadwal = requestedStatus;
            }

            jadwal.DosenId = dto.DosenId;
            jadwal.Tanggal = dto.Tanggal;
            jadwal.JamMulai = dto.JamMulai;
            jadwal.JamSelesai = dto.JamSelesai;
            jadwal.Metode = dto.Metode.Trim();
            jadwal.Lokasi = dto.Lokasi.Trim();
            jadwal.Keterangan = string.IsNullOrWhiteSpace(dto.Keterangan) ? null : dto.Keterangan.Trim();

            await _context.SaveChangesAsync();

            var updated = await ProjectJadwal(_context.JadwalKonsultasis.Where(j => j.JadwalKonsultasiId == id))
                .FirstAsync();

            return Ok(updated);
        }

        [HttpDelete("api/jadwal-konsultasi/{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id)
        {
            var jadwal = await _context.JadwalKonsultasis.FindAsync(id);
            if (jadwal == null)
                return NotFound(new { message = $"Jadwal konsultasi dengan ID {id} tidak ditemukan." });

            bool sudahDigunakan = await _context.Konsultasis.AnyAsync(k => k.JadwalKonsultasiId == id);
            if (sudahDigunakan || jadwal.StatusJadwal == StatusJadwalConstants.Dipesan)
                return Conflict(new { message = "Jadwal yang sudah memiliki konsultasi tidak boleh dihapus." });

            _context.JadwalKonsultasis.Remove(jadwal);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private async Task<ActionResult?> ValidateJadwalAsync(JadwalKonsultasiCreateUpdateDto dto, int? existingId)
        {
            var dosenExists = await _context.Dosens.AnyAsync(d => d.DosenId == dto.DosenId);
            if (!dosenExists)
                return BadRequest(new { message = "Dosen yang dipilih tidak ditemukan." });

            if (dto.JamSelesai <= dto.JamMulai)
                return BadRequest(new { message = "Jam selesai harus lebih besar dari jam mulai." });

            var today = DateOnly.FromDateTime(DateTime.Today);
            if (dto.Tanggal < today)
                return BadRequest(new { message = "Tanggal jadwal tidak boleh berada di masa lampau." });

            var nowTime = TimeOnly.FromDateTime(DateTime.Now);
            if (dto.Tanggal == today && dto.JamMulai < nowTime)
                return BadRequest(new { message = "Waktu mulai jadwal sudah terlewat. Silakan pilih waktu mendatang." });

            var metode = dto.Metode?.Trim() ?? string.Empty;
            if (!ValidMetode.Contains(metode))
                return BadRequest(new { message = "Metode konsultasi harus 'TatapMuka' atau 'Online'." });

            if (string.IsNullOrWhiteSpace(dto.Lokasi))
                return BadRequest(new { message = "Lokasi ruangan atau tautan wajib diisi." });

            bool duplicateSlot = await _context.JadwalKonsultasis.AnyAsync(j =>
                j.DosenId == dto.DosenId &&
                j.Tanggal == dto.Tanggal &&
                j.JamMulai == dto.JamMulai &&
                j.JamSelesai == dto.JamSelesai &&
                j.StatusJadwal != StatusJadwalConstants.Dibatalkan &&
                (!existingId.HasValue || j.JadwalKonsultasiId != existingId.Value));

            if (duplicateSlot)
                return Conflict(new { message = "Jadwal pada tanggal dan jam yang sama sudah ada untuk dosen ini." });

            return null;
        }

        private static IQueryable<JadwalKonsultasiReadDto> ProjectJadwal(IQueryable<JadwalKonsultasi> query)
        {
            return query.Select(j => new JadwalKonsultasiReadDto
            {
                JadwalKonsultasiId = j.JadwalKonsultasiId,
                DosenId = j.DosenId,
                NamaDosen = j.Dosen != null ? j.Dosen.NamaDosen : "-",
                ProdiDosen = j.Dosen != null ? j.Dosen.Prodi : "-",
                Tanggal = j.Tanggal,
                JamMulai = j.JamMulai,
                JamSelesai = j.JamSelesai,
                Metode = j.Metode,
                Lokasi = j.Lokasi,
                Keterangan = j.Keterangan,
                StatusJadwal = j.StatusJadwal,
                SudahMemilikiKonsultasi = j.DaftarKonsultasi.Any()
            });
        }

        private static JadwalKonsultasiReadDto MapToReadDto(JadwalKonsultasi j)
        {
            return new JadwalKonsultasiReadDto
            {
                JadwalKonsultasiId = j.JadwalKonsultasiId,
                DosenId = j.DosenId,
                NamaDosen = j.Dosen != null ? j.Dosen.NamaDosen : "-",
                ProdiDosen = j.Dosen != null ? j.Dosen.Prodi : "-",
                Tanggal = j.Tanggal,
                JamMulai = j.JamMulai,
                JamSelesai = j.JamSelesai,
                Metode = j.Metode,
                Lokasi = j.Lokasi,
                Keterangan = j.Keterangan,
                StatusJadwal = j.StatusJadwal,
                SudahMemilikiKonsultasi = j.DaftarKonsultasi.Any()
            };
        }
    }
}
