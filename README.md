# 🎓 Sistem Perwalian & Informasi Akademik Mobile
> **Project Akhir Semester (UAS) — Pemrograman Mobile (2026)**  
> Kelanjutan dari Project Pengganti UTS *Sistem Informasi Akademik Sederhana*.  
> Implementasi Aplikasi Client-Server Berbasis **.NET MAUI Blazor Hybrid**, **ASP.NET Core Web API**, **Entity Framework Core**, **Geolocation**, dan **Offline Storage (SQLite Lokal + Preferences)**.

---

## 👤 Identitas Mahasiswa & Repositori

* **Nama Mahasiswa:** Yohanes Hilapok
* **NIM:** 72230670
* **Program Studi:** Sistem Informasi
* **Mata Kuliah:** Pemrograman Mobile
* **Tautan Repositori Git:** [https://github.com/Jhonhil/AcademicApp_72230670](https://github.com/Jhonhil/AcademicApp_72230670)

---

## 🏛️ Gambaran Umum & Arsitektur Aplikasi

Project Akhir Semester ini merupakan pengembangan langsung pada solution `AcademicApp` dari milestone UTS dengan tetap mempertahankan seluruh fitur CRUD **Dosen** dan **Mahasiswa** (`T01–T09`). Modul lanjutan yang ditambahkan meliputi:
1. **Mode Demo / Pilih Pengguna** (`Petugas Akademik`, `Mahasiswa`, dan `Dosen Wali`) tersimpan permanen melalui `Preferences.Default`.
2. **Modul Jadwal Konsultasi** bagi Dosen Wali (buat, ubah, hapus, dan slot tersedia).
3. **Modul Konsultasi Perwalian** bagi Mahasiswa dan Dosen (pengajuan, persetujuan, penolakan dengan alasan, pembatalan, serta pencatatan hasil konsultasi).
4. **Geolocation Check-in** menggunakan `.NET MAUI Essentials` (`Geolocation.Default.GetLocationAsync` & `Permissions.LocationWhenInUse`) untuk sesi tatap muka yang disetujui.
5. **Offline Storage & Sinkronisasi (Bonus):** SQLite lokal (`academic_local.db`) untuk cache jadwal/konsultasi, draft pengajuan offline, dan antrean sinkronisasi (`SyncQueue`) untuk pending check-in & draft.

Aplikasi **Blazor Hybrid tidak mengakses database server secara langsung**; seluruh pertukaran data utama tetap melalui REST API.

```text
+-----------------------------------------------------------------------+
|              Blazor Hybrid (.NET MAUI) - Aplikasi Mobile              |
|  - Mode Demo: Petugas Akademik | Mahasiswa | Dosen Wali               |
|  - UI Razor Components (Dashboard, Jadwal, Konsultasi, Check-in)      |
|  - MAUI Essentials: Geolocation, Permissions, Connectivity, Prefs     |
|  - SQLite Lokal (academic_local.db): Cache, Draft, & SyncQueue        |
+-----------------------------------------------------------------------+
                                  │
                        HTTP/JSON │ (REST API)
                                  ▼
+-----------------------------------------------------------------------+
|              ASP.NET Core Web API - Backend (Port 5057)               |
|  - DosenController & MahasiswaController (UTS)                        |
|  - JadwalKonsultasiController & KonsultasiController (UAS)            |
|  - Validasi Bisnis, Aturan Dosen Wali, Status Transition, Check-in    |
|  - DTOs & LINQ Projection (Mencegah Circular Reference JSON)          |
+-----------------------------------------------------------------------+
                                  │
                          EF Core │ (Code-First Migrations)
                                  ▼
+-----------------------------------------------------------------------+
|                SQLite Database Server (academic.db)                   |
|  - Dosens, Mahasiswas, JadwalKonsultasis, Konsultasis                 |
+-----------------------------------------------------------------------+
```

---

## 📁 Struktur Solusi Proyek

```text
AcademicApp/
├── AcademicApi/                                  # Backend ASP.NET Core Web API (.NET 10)
│   ├── Controllers/
│   │   ├── DosenController.cs                    # CRUD Dosen & Proteksi Hapus Wali/Jadwal
│   │   ├── MahasiswaController.cs                # CRUD Mahasiswa & Join Dosen Wali
│   │   ├── JadwalKonsultasiController.cs         # Endpoint Jadwal Konsultasi (6.1)
│   │   └── KonsultasiController.cs               # Endpoint Konsultasi & Check-in (6.2)
│   ├── Data/
│   │   └── AcademicDbContext.cs                  # DbContext, FK Restrict, Unique Constraints, Seed
│   ├── DTOs/
│   │   ├── DosenDtos.cs
│   │   ├── MahasiswaDtos.cs
│   │   ├── JadwalKonsultasiDtos.cs
│   │   └── KonsultasiDtos.cs
│   ├── Migrations/
│   │   ├── 20261017053453_InitialCreate.cs       # Migration UTS (dipertahankan)
│   │   └── 20261212173343_AddPerwalianKonsultasi.cs # Migration UAS (Jadwal & Konsultasi)
│   ├── Model/
│   │   ├── Dosen.cs
│   │   ├── Mahasiswa.cs
│   │   ├── JadwalKonsultasi.cs
│   │   └── Konsultasi.cs
│   ├── academic.db                               # Database SQLite Server
│   └── Program.cs                                # DI, CORS, Auto-Migrate, Seed Jadwal, Swagger
│
├── AcademicApi.Tests/                            # Unit Testing xUnit + EF InMemory (22 Tests)
│   ├── DosenControllerTests.cs                   # Regression Tests UTS (Dosen)
│   ├── MahasiswaControllerTests.cs               # Regression Tests UTS (Mahasiswa)
│   ├── JadwalKonsultasiControllerTests.cs        # Tests T10, T11, T12, Past Date, Delete Conflict
│   └── KonsultasiControllerTests.cs              # Tests T13–T17, T20, Aturan Wali, Validasi Lokasi
│
├── AcademicHybridApp/                            # Frontend .NET MAUI Blazor Hybrid
│   ├── Components/
│   │   ├── Layout/
│   │   │   ├── MainLayout.razor                  # Indikator Online/Offline, Sync Time, Peran Aktif
│   │   │   └── NavMenu.razor                     # Navigasi Dinamis (Admin / Mahasiswa / Dosen)
│   │   └── Pages/
│   │       ├── Home.razor                        # Beranda & Statistik Dashboard
│   │       ├── PilihPengguna.razor               # Mode Demo (Petugas / Mahasiswa / Dosen)
│   │       ├── Dosen/                            # CRUD Dosen (UTS)
│   │       ├── Mahasiswa/                        # CRUD Mahasiswa (UTS)
│   │       └── Perwalian/
│   │           ├── DashboardMahasiswa.razor      # Dashboard Mahasiswa (9.1)
│   │           ├── PilihJadwal.razor             # Jadwal Tersedia Dosen Wali (9.1)
│   │           ├── AjukanKonsultasi.razor        # Form Pengajuan + Simpan Draft Offline (9.1)
│   │           ├── KonsultasiSaya.razor          # Riwayat & Filter Status Konsultasi (9.1)
│   │           ├── DetailKonsultasi.razor        # Detail, Edit Topik, Alasan, Catatan (9.1)
│   │           ├── CheckInKonsultasi.razor       # Geolocation Check-in + Queue Offline (9.1)
│   │           ├── DraftOffline.razor            # Kelola Draft SQLite Lokal (9.1)
│   │           ├── Sinkronisasi.razor            # Antrean Pending Sync & Mode Offline (9.1)
│   │           ├── DashboardDosen.razor          # Dashboard Dosen Wali (9.2)
│   │           ├── JadwalSaya.razor              # Daftar & Hapus Jadwal Dosen (9.2)
│   │           ├── JadwalForm.razor              # Tambah & Edit Jadwal Dosen (9.2)
│   │           ├── PermohonanKonsultasi.razor    # Daftar Permohonan Mahasiswa (9.2)
│   │           ├── DetailPermohonan.razor        # Setujui / Tolak dengan Alasan (9.2)
│   │           └── HasilKonsultasi.razor         # Catatan Dosen & Selesaikan Sesi (9.2)
│   ├── Model/
│   │   ├── DosenModel.cs
│   │   ├── MahasiswaModel.cs
│   │   ├── JadwalKonsultasiModel.cs
│   │   ├── KonsultasiModel.cs
│   │   └── OfflineModels.cs
│   ├── Services/
│   │   ├── ApiErrorHelper.cs                     # Parser Pesan Error Validasi API Ramah
│   │   ├── AppStateService.cs                    # Session Preferences & Status Konektivitas
│   │   ├── LocalDatabaseService.cs               # SQLite Lokal (Cache, Draft, SyncQueue)
│   │   ├── GeolocationService.cs                 # MAUI Permissions & Geolocation.Default
│   │   ├── DosenService.cs
│   │   ├── MahasiswaService.cs
│   │   ├── JadwalKonsultasiService.cs
│   │   ├── KonsultasiService.cs
│   │   ├── SyncService.cs                        # Sinkronisasi Pending Check-in & Draft
│   │   └── UiHelper.cs                           # Helper Badge Status
│   ├── Platforms/
│   │   ├── Android/AndroidManifest.xml           # Permission Lokasi & Cleartext Traffic
│   │   ├── Windows/Package.appxmanifest          # DeviceCapability location
│   │   └── iOS/Info.plist                        # NSLocationWhenInUseUsageDescription
│   └── MauiProgram.cs                            # Registrasi HttpClient & Services
│
└── AcademicApp.slnx
```

---

## 🗄️ Relasi Data & Aturan Bisnis

```text
Dosen (1) ---------------- (N) JadwalKonsultasi
Dosen (1) ---------------- (N) Mahasiswa
JadwalKonsultasi (1) ----- (0..1) Konsultasi aktif (unique index: MahasiswaId + JadwalKonsultasiId)
Mahasiswa (1) ------------ (N) Konsultasi
```

### Aturan Bisnis Utama
1. **Jadwal Konsultasi:**
   * Tanggal tidak boleh di masa lampau; jam selesai harus lebih besar dari jam mulai (`400 Bad Request`).
   * Metode harus `TatapMuka` atau `Online`.
   * Status jadwal: `Tersedia`, `Dipesan`, `Dibatalkan`.
   * Jadwal yang sudah dipilih mahasiswa tidak dapat diubah/dihapus (`409 Conflict`).
2. **Konsultasi Perwalian:**
   * Mahasiswa **hanya** boleh memilih jadwal milik **dosen walinya sendiri** (`400 Bad Request`).
   * Satu slot jadwal hanya dapat digunakan oleh satu mahasiswa; pengajuan kedua pada jadwal yang sama ditolak `409 Conflict`.
   * Kombinasi `(MahasiswaId, JadwalKonsultasiId)` dilindungi *unique index* pada database.
   * **Perpindahan Status yang Diperbolehkan:**
     * `Diajukan` &rarr; `Disetujui`
     * `Diajukan` &rarr; `Ditolak` *(wajib mengisi `AlasanPenolakan`)*
     * `Diajukan` &rarr; `Dibatalkan`
     * `Disetujui` &rarr; `Selesai` *(wajib mengisi `CatatanDosen`)*
     * `Disetujui` &rarr; `Dibatalkan`
     * Status `Selesai`, `Ditolak`, dan `Dibatalkan` bersifat **final**.
3. **Geolocation Check-in:**
   * Hanya muncul dan diizinkan untuk konsultasi berstatus `Disetujui`, metode `TatapMuka`, dan belum check-in.
   * Validasi backend: Latitude `[-90, 90]`, Longitude `[-180, 180]`, Akurasi `> 0`, check-in maksimal **1 kali** (`409 Conflict` jika duplikat), hanya pada **hari konsultasi**, dan dalam rentang **30 menit sebelum hingga 60 menit sesudah jam mulai**.

---

## 📡 Spesifikasi REST API Endpoint

### 1. Endpoint UTS (Dipertahankan)
* `GET/POST /api/dosen`, `GET/PUT/DELETE /api/dosen/{id}`
* `GET/POST /api/mahasiswa`, `GET/PUT/DELETE /api/mahasiswa/{id}`

### 2. Endpoint Jadwal Konsultasi (Bagian 6.1)
| Metode | Endpoint | Fungsi |
| :--- | :--- | :--- |
| **GET** | `/api/jadwal-konsultasi` | Mengambil seluruh jadwal |
| **GET** | `/api/jadwal-konsultasi/{id}` | Mengambil detail jadwal |
| **GET** | `/api/dosen/{dosenId}/jadwal-konsultasi` | Mengambil jadwal milik dosen |
| **GET** | `/api/dosen/{dosenId}/jadwal-konsultasi/tersedia` | Mengambil jadwal tersedia untuk dipilih mahasiswa |
| **POST** | `/api/jadwal-konsultasi` | Membuat jadwal baru |
| **PUT** | `/api/jadwal-konsultasi/{id}` | Memperbarui jadwal yang belum dipesan |
| **DELETE** | `/api/jadwal-konsultasi/{id}` | Menghapus jadwal yang belum memiliki konsultasi |

### 3. Endpoint Konsultasi & Check-in (Bagian 6.2)
| Metode | Endpoint | Fungsi |
| :--- | :--- | :--- |
| **GET** | `/api/konsultasi/{id}` | Mengambil detail konsultasi |
| **GET** | `/api/mahasiswa/{mahasiswaId}/konsultasi` | Mengambil riwayat konsultasi mahasiswa |
| **GET** | `/api/dosen/{dosenId}/konsultasi` | Mengambil permohonan mahasiswa bimbingan dosen |
| **POST** | `/api/konsultasi` | Mengajukan konsultasi baru |
| **PUT** | `/api/konsultasi/{id}` | Mengubah topik & deskripsi sebelum disetujui |
| **PUT** | `/api/konsultasi/{id}/setujui` | Menyetujui konsultasi (`Diajukan` &rarr; `Disetujui`) |
| **PUT** | `/api/konsultasi/{id}/tolak` | Menolak konsultasi disertai `alasanPenolakan` |
| **PUT** | `/api/konsultasi/{id}/selesaikan` | Menyimpan `catatanDosen` & menyelesaikan sesi |
| **PUT** | `/api/konsultasi/{id}/batalkan` | Membatalkan konsultasi yang belum final |
| **POST** | `/api/konsultasi/{id}/check-in` | Mengirim waktu dan koordinat GPS check-in |

#### Contoh Payload `POST /api/konsultasi`
```json
{
  "jadwalKonsultasiId": 1,
  "mahasiswaId": 1,
  "topik": "Rencana pengambilan mata kuliah semester depan",
  "deskripsi": "Diskusi mata kuliah pilihan dan jumlah SKS."
}
```

#### Contoh Payload `POST /api/konsultasi/{id}/check-in`
```json
{
  "waktuCheckIn": "2026-12-13T09:55:00+07:00",
  "latitude": -7.7829,
  "longitude": 110.3671,
  "akurasiLokasi": 18.5
}
```

---

## 💾 Fitur Offline Storage & Sinkronisasi (Bonus)

1. **`Preferences.Default`:** Menyimpan identitas pengguna aktif (`ActiveUserType`, `ActiveDosenId`, `ActiveMahasiswaId`), waktu sinkronisasi terakhir (`LastSyncTime`), dan status simulasi offline.
2. **SQLite Lokal (`academic_local.db`):**
   * `CacheStore`: Menyimpan cache daftar dosen, mahasiswa, jadwal dosen wali, serta riwayat & detail konsultasi.
   * `DraftKonsultasis`: Menyimpan draft pengajuan konsultasi secara persisten (tetap ada setelah aplikasi ditutup).
   * `SyncQueue`: Menyimpan antrean pengiriman tertunda (`LocalId`, `EntityType`, `EntityId`, `Operation`, `PayloadJson`, `CreatedAt`, `SyncStatus`, `RetryCount`, `LastError`).
3. **Alur Sinkronisasi:** Saat offline, pengguna tetap bisa melihat cache terakhir dengan banner peringatan, menulis/mengedit draft, serta menyimpan hasil GPS check-in sebagai `Pending`. Saat online kembali, pengguna dapat menekan **Sinkronkan Sekarang** di halaman `/sinkronisasi` untuk mengirim pending item (`Pending` &rarr; `Synced` atau `Failed` dengan tombol *Coba Lagi*).

---

## 💻 Langkah Menjalankan & Menguji Proyek

### 1. Prasyarat
* `.NET 10.0 SDK` dengan workload `.NET MAUI` dan `ASP.NET Core`.
* Visual Studio 2022/2026 atau CLI (`dotnet`).
* Android Emulator (untuk pengujian Android, Base URL otomatis `http://10.0.2.2:5057/`) atau Windows Desktop (`http://localhost:5057/`).

### 2. Migrasi Database (EF Core)
```powershell
dotnet ef database update --project AcademicApi
```
*(Saat backend pertama kali berjalan, `db.Database.Migrate()` di `Program.cs` otomatis menerapkan migrasi dan mengisi 3 Dosen, 5 Mahasiswa, serta 4 contoh Jadwal Konsultasi mendatang).*

### 3. Menjalankan Backend & Frontend
* **Terminal 1 (Backend Web API):**
  ```powershell
  dotnet run --project AcademicApi
  ```
  *Swagger UI:* `http://localhost:5057/swagger`
* **Terminal 2 (Frontend Blazor Hybrid Windows):**
  ```powershell
  dotnet run --project AcademicHybridApp -f net10.0-windows10.0.19041.0
  ```
* **Atau di Visual Studio:** Buka `AcademicApp.slnx`, atur **Multiple Startup Projects** untuk `AcademicApi` dan `AcademicHybridApp`, lalu tekan **F5** (pilih target Windows Machine atau Android Emulator).

### 4. Menjalankan Unit Test Otomatis
```powershell
dotnet test AcademicApi.Tests/AcademicApi.Tests.csproj
```
*Hasil yang diharapkan: 22 dari 22 test case lulus (`Passed: 22, Failed: 0`), mencakup regression UTS dan seluruh aturan bisnis UAS.*

---

## 📋 Ringkasan Skenario Pengujian (T01–T26)

| ID | Skenario | Hasil yang Diharapkan | Status |
| :---: | :--- | :--- | :---: |
| **T01–T09** | Regression testing CRUD Dosen & Mahasiswa (UTS) | Seluruh operasi CRUD, validasi, FK wali, & 409/404 berjalan normal | ✅ PASS |
| **T10** | Dosen membuat jadwal valid | Jadwal tersimpan & tampil sebagai `Tersedia` | ✅ PASS |
| **T11** | Jam selesai sebelum jam mulai | Penyimpanan ditolak (`400 Bad Request`) | ✅ PASS |
| **T12** | Mahasiswa melihat jadwal dosen wali | Hanya jadwal tersedia milik dosen wali yang tampil | ✅ PASS |
| **T13** | Mahasiswa memilih jadwal tersedia | Konsultasi dibuat dengan status `Diajukan` | ✅ PASS |
| **T14** | Dua mahasiswa memilih jadwal sama | Permintaan kedua ditolak `409 Conflict` | ✅ PASS |
| **T15** | Dosen menyetujui konsultasi | Status berubah menjadi `Disetujui` | ✅ PASS |
| **T16** | Dosen menolak tanpa alasan | Request ditolak validasi (`400 Bad Request`) | ✅ PASS |
| **T17** | Dosen menyelesaikan konsultasi | Catatan dosen tersimpan & status `Selesai` | ✅ PASS |
| **T18** | Permission lokasi diberikan | Koordinat GPS (lat, lon, akurasi) diperoleh via MAUI Geolocation | ✅ SIAP UJI PERANGKAT |
| **T19** | Permission lokasi ditolak | Pesan informatif tampil; aplikasi tetap berjalan | ✅ SIAP UJI PERANGKAT |
| **T20** | Check-in dilakukan dua kali | Check-in kedua ditolak (`409 Conflict`) | ✅ PASS |
| **T21** | Aplikasi dibuka tanpa koneksi | Cache lokal tampil dengan indikator Mode Offline | ✅ IMPLEMENTED |
| **T22** | Membuat draft saat offline | Draft tersimpan di SQLite lokal & tetap ada setelah restart | ✅ IMPLEMENTED |
| **T23** | Check-in gagal dikirim karena offline | Data check-in otomatis masuk `SyncQueue` berstatus `Pending` | ✅ IMPLEMENTED |
| **T24** | Koneksi kembali dan sinkronisasi | Item pending dikirim ke API; status berubah menjadi `Synced` | ✅ IMPLEMENTED |
| **T25** | Cache belum pernah dibuat | Pesan informatif bahwa data offline belum tersedia + tombol Coba Lagi | ✅ IMPLEMENTED |
| **T26** | API mengembalikan validasi gagal | Pesan error API ditampilkan ramah melalui `ApiErrorHelper` | ✅ IMPLEMENTED |

---

## 🤖 Sumber & Alat Bantu Utama

1. **Dokumentasi Resmi Microsoft Learn:**
   * [ASP.NET Core Web API & Swagger](https://learn.microsoft.com/en-us/aspnet/core/web-api/)
   * [.NET MAUI Blazor Hybrid & MAUI Essentials (Geolocation, Permissions, Connectivity, Preferences)](https://learn.microsoft.com/en-us/dotnet/maui/)
   * [Entity Framework Core SQLite & Microsoft.Data.Sqlite](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/)
2. **AI Tooling (Antigravity / Gemini AI):** Digunakan sebagai alat bantu pengembangan modul lanjutan perwalian, validasi bisnis, integrasi Geolocation & SQLite offline storage, pengujian unit, serta pembaruan dokumentasi `README.md`.
