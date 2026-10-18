# 🎓 Sistem Informasi Akademik Sederhana
> **Tugas Pengganti UTS — Pemrograman Mobile (2026)**  
> Implementasi Aplikasi Client-Server Berbasis Blazor Hybrid (.NET MAUI) dan ASP.NET Core Web API dengan Entity Framework Core & SQLite.

---

## 👤 Identitas Mahasiswa & Repositori

* **Nama Mahasiswa:** Yohanes Hilapok
* **NIM:** 72230670
* **Mata Kuliah:** Pemrograman Mobile
* **Tautan Repositori Git:** [https://github.com/Jhonhil/AcademicApp_72230670](https://github.com/Jhonhil/AcademicApp_72230670)

---

## 🏛️ Arsitektur Aplikasi & Gambaran Umum

Aplikasi ini dibangun menggunakan arsitektur **Client-Server** terpisah. Aplikasi Klien ( Blazor Hybrid / .NET MAUI) **tidak mengakses database secara langsung**, melainkan mengonsumsi layanan **ASP.NET Core Web API** melalui protokol **HTTP JSON**. Backend bertanggung jawab atas validasi, operasi CRUD, serta interaksi dengan SQLite menggunakan Entity Framework Core.

```text
+-------------------------------------------------------------+
|         Blazor Hybrid (.NET MAUI) - Klien                   |
|  - UI / Razor Components                                    |
|  - Navigasi & Form Validasi                                 |
|  - DosenService & MahasiswaService (HttpClient)             |
+-------------------------------------------------------------+
                              │
                    HTTP/JSON │ (REST API)
                              ▼
+-------------------------------------------------------------+
|         ASP.NET Core Web API - Backend                      |
|  - DosenController & MahasiswaController                    |
|  - Validasi Bisnis, Aturan Penghapusan, Status HTTP         |
|  - DTOs / LINQ Projection (Pencegahan Circular Reference)   |
+-------------------------------------------------------------+
                              │
                      EF Core │ (ORM / LINQ)
                              ▼
+-------------------------------------------------------------+
|         SQLite Database (academic.db)                       |
|  - Tabel Dosen & Tabel Mahasiswa                            |
+-------------------------------------------------------------+
```

---

## 📁 Struktur Solusi Proyek

```text
AcademicApp/
├── AcademicApi/                         # Proyek Backend ASP.NET Core Web API
│   ├── Controllers/
│   │   ├── DosenController.cs           # Endpoint CRUD Dosen & Proteksi Dosen Wali
│   │   └── MahasiswaController.cs       # Endpoint CRUD Mahasiswa & Join Dosen Wali
│   ├── Data/
│   │   ├── AcademicDbContext.cs        # EF Core DbContext, Index Unik, & Seed Data
│   │   ├── academic.db                  # Database File SQLite
│   │   ├── academic.db-shm
│   │   └── academic.db-wal
│   ├── DTOs/
│   │   ├── DosenDtos.cs                 # DosenReadDto, DosenCreateUpdateDto
│   │   └── MahasiswaDtos.cs             # MahasiswaReadDto, MahasiswaCreateUpdateDto
│   ├── Migrations/                      # EF Core Code-First Migrations
│   ├── Model/
│   │   ├── Dosen.cs                     # Entitas Dosen
│   │   └── Mahasiswa.cs                 # Entitas Mahasiswa
│   ├── Properties/
│   │   └── launchSettings.json          # Konfigurasi Port HTTP (5057)
│   ├── appsettings.json                 # Connection String SQLite
│   └── Program.cs                       # Registrasi Service, CORS, EF Core, & Swagger
│
├── AcademicApi.Tests/                   # Proyek Unit Testing (xUnit)
│   ├── DosenControllerTests.cs          # Test CRUD Dosen, Unique NIDN, & Conflict Wali
│   └── MahasiswaControllerTests.cs      # Test CRUD Mahasiswa, Unique NIM, FK Dosen Wali
│
├── AcademicHybridApp/                   # Proyek Frontend .NET MAUI Blazor Hybrid
│   ├── Components/
│   │   ├── Layout/
│   │   │   ├── MainLayout.razor         # Layout Utama & Container Body
│   │   │   └── NavMenu.razor            # Menu Navigasi Beranda, Dosen, Mahasiswa
│   │   ├── Pages/
│   │   │   ├── Home.razor               # Dashboard / Halaman Utama
│   │   │   ├── Dosen/
│   │   │   │   ├── DosenList.razor      # Tabel Daftar Dosen & Aksi Hapus/Edit
│   │   │   │   └── DosenForm.razor      # Form Tambah/Edit Dosen + Validasi
│   │   │   └── Mahasiswa/
│   │   │       ├── MahasiswaList.razor  # Tabel Daftar Mahasiswa + Nama Dosen Wali
│   │   │       └── MahasiswaForm.razor  # Form Tambah/Edit + Dropdown Dosen API
│   │   └── _Imports.razor               # Global Using Directives (Models & Services)
│   ├── Model/
│   │   ├── DosenModel.cs                # Model Form & Validation Dosen
│   │   └── MahasiswaModel.cs            # Model Form & Validation Mahasiswa
│   ├── Services/
│   │   ├── DosenService.cs              # HttpClient Handler Modul Dosen
│   │   └── MahasiswaService.cs          # HttpClient Handler Modul Mahasiswa
│   └── MauiProgram.cs                   # Registrasi HttpClient BaseAddress (Port 5057)
│
└── AcademicApp.slnx                     # Solution File
```

---

## 🗄️ Model Data, Relasi & Aturan Bisnis

### 1. Entitas Dosen (`1`)
| Atribut | Tipe Data | Ketentuan & Validasi |
| :--- | :---: | :--- |
| `DosenId` | `int` | Primary Key, Identity/Auto Increment. |
| `Nidn` | `string` | Wajib diisi, Unik, Maksimal 20 karakter. |
| `NamaDosen` | `string` | Wajib diisi, Maksimal 100 karakter. |
| `Email` | `string` | Wajib diisi, Format email valid, Maksimal 100 karakter. |
| `Prodi` | `string` | Wajib diisi, Maksimal 100 karakter. |

### 2. Entitas Mahasiswa (`N`)
| Atribut | Tipe Data | Ketentuan & Validasi |
| :--- | :---: | :--- |
| `MahasiswaId` | `int` | Primary Key, Identity/Auto Increment. |
| `Nim` | `string` | Wajib diisi, Unik, Maksimal 20 karakter. |
| `NamaMahasiswa` | `string` | Wajib diisi, Maksimal 100 karakter. |
| `Email` | `string` | Wajib diisi, Format email valid, Maksimal 100 karakter. |
| `Angkatan` | `int` | Wajib diisi, Berada pada rentang tahun `2020` – `2026`. |
| `DosenId` | `int` | Foreign Key, Wajib merujuk ke Dosen yang tersedia. |

### 3. Relasi & Aturan Bisnis (Business Rules)
* **Relasi One-to-Many:** Satu Dosen dapat membimbing banyak Mahasiswa, sedangkan setiap Mahasiswa hanya memiliki tepat satu Dosen Wali.
* **Pencegahan Penghapusan Dosen Wali:** Data dosen yang masih tercatat sebagai Dosen Wali oleh minimal satu mahasiswa **tidak boleh dihapus**. Backend Web API akan mengembalikan status `409 Conflict` disertai pesan penolakan yang jelas.
* **Penanganan Circular Reference:** Endpoint GET Mahasiswa memanfaatkan `MahasiswaReadDto` untuk memuat string `NamaDosenWali` tanpa menimbulkan perulangan objek JSON melingkar (*no infinite loop*).

---

## 🧪 Data Uji Bawaan (Seed Data)

Aplikasi secara otomatis melakukan *seeding* data awal pada basis data SQLite saat Backend API dijalankan pertama kali:

### 1. Data Dosen (3 Data Awal)
| No | Dosen ID | NIDN | Nama Dosen | Email | Program Studi |
| :-: | :-: | :---: | :--- | :--- | :--- |
| 1 | `1` | `0512345678` | Dr. Anita Wijaya | `anita@kampus.ac.id` | Sistem Informasi |
| 2 | `2` | `0587654321` | Budi Raharja, M.Kom. | `budi.r@kampus.ac.id` | Informatika |
| 3 | `3` | `0511223344` | Cintya Dewi, Ph.D. | `cintya@kampus.ac.id` | Sistem Informasi |

### 2. Data Mahasiswa (5 Data Awal)
| No | Mahasiswa ID | NIM | Nama Mahasiswa | Email | Angkatan | Dosen Wali (FK) |
| :-: | :-: | :---: | :--- | :--- | :-: | :--- |
| 1 | `1` | `72230001` | Budi Santoso | `budi@student.kampus.ac.id` | 2023 | Dr. Anita Wijaya (ID: 1) |
| 2 | `2` | `72230002` | Siti Aminah | `siti@student.kampus.ac.id` | 2023 | Dr. Anita Wijaya (ID: 1) |
| 3 | `3` | `72220001` | Andi Wijaya | `andi@student.kampus.ac.id` | 2022 | Budi Raharja, M.Kom. (ID: 2) |
| 4 | `4` | `72240001` | Dewi Lestari | `dewi@student.kampus.ac.id` | 2024 | Budi Raharja, M.Kom. (ID: 2) |
| 5 | `5` | `72230003` | Eko Prasetyo | `eko@student.kampus.ac.id` | 2023 | Cintya Dewi, Ph.D. (ID: 3) |

---

## 📡 Dokumentasi Spesifikasi REST API Endpoint

### 1. Endpoint Dosen (`/api/dosen`)
| Metode | Endpoint | Fungsi | Status Sukses | Respons Error |
| :--- | :--- | :--- | :--- | :--- |
| **GET** | `/api/dosen` | Mengambil seluruh data dosen | `200 OK` | - |
| **GET** | `/api/dosen/{id}` | Mengambil detail dosen berdasarkan ID | `200 OK` | `404 Not Found` |
| **POST** | `/api/dosen` | Menambahkan dosen baru | `201 Created` | `400 Bad Request` / `409 Conflict` (NIDN Duplikat) |
| **PUT** | `/api/dosen/{id}` | Memperbarui data dosen | `200 OK` | `400 Bad Request` / `404 Not Found` / `409 Conflict` |
| **DELETE** | `/api/dosen/{id}` | Menghapus dosen jika tidak punya mahasiswa | `204 No Content` | `404 Not Found` / `409 Conflict` (Masih Jadi Wali) |

### 2. Endpoint Mahasiswa (`/api/mahasiswa`)
| Metode | Endpoint | Fungsi | Status Sukses | Respons Error |
| :--- | :--- | :--- | :--- | :--- |
| **GET** | `/api/mahasiswa` | Mengambil seluruh mahasiswa + Dosen Wali | `200 OK` | - |
| **GET** | `/api/mahasiswa/{id}` | Mengambil detail mahasiswa | `200 OK` | `404 Not Found` |
| **POST** | `/api/mahasiswa` | Menambahkan mahasiswa baru | `201 Created` | `400 Bad Request` / `409 Conflict` (NIM Duplikat) |
| **PUT** | `/api/mahasiswa/{id}` | Memperbarui mahasiswa & Dosen Wali | `204 No Content` | `400 Bad Request` / `404 Not Found` / `409 Conflict` |
| **DELETE** | `/api/mahasiswa/{id}` | Menghapus mahasiswa | `204 No Content` | `404 Not Found` |

### 3. Contoh Request dan Response JSON (Sesuai Spesifikasi UTS)

#### a. POST `/api/dosen` (Tambah Dosen)
* **Request Header:** `Content-Type: application/json`
```json
{
  "nidn": "0512345678",
  "namaDosen": "Dr. Anita Wijaya",
  "email": "anita@kampus.ac.id",
  "prodi": "Sistem Informasi"
}
```

#### b. POST `/api/mahasiswa` (Tambah Mahasiswa)
* **Request Header:** `Content-Type: application/json`
```json
{
  "nim": "72230001",
  "namaMahasiswa": "Budi Santoso",
  "email": "budi@student.kampus.ac.id",
  "angkatan": 2023,
  "dosenId": 1
}
```

#### c. GET `/api/mahasiswa` (Response Daftar Mahasiswa)
* **Status:** `200 OK`
```json
[
  {
    "mahasiswaId": 1,
    "nim": "72230001",
    "namaMahasiswa": "Budi Santoso",
    "email": "budi@student.kampus.ac.id",
    "angkatan": 2023,
    "dosenId": 1,
    "namaDosenWali": "Dr. Anita Wijaya"
  }
]
```

---

## 🛠️ Prasyarat Sistem & Dependensi

* **IDE:** Visual Studio 2022 (v17.12+) / Visual Studio 2026 dengan Workload:
  * `.NET MAUI Development` (Multi-platform App UI)
  * `ASP.NET and web development`
* **SDK:** `.NET 10.0 SDK` (Target Runtime Solution).
* **Package NuGet Backend (`AcademicApi`):**
  * `Microsoft.EntityFrameworkCore.Sqlite` (v10.0.12)
  * `Microsoft.EntityFrameworkCore.Tools` (v10.0.12)
  * `Swashbuckle.AspNetCore` (v10.3.0 - Swagger OpenAPI)
* **Package NuGet Unit Testing (`AcademicApi.Tests`):**
  * `xunit` (v2.9.3)
  * `Microsoft.EntityFrameworkCore.InMemory` (v10.0.12)

---

## ⚙️ Konfigurasi Connection String & Base Address

### 1. Backend (`AcademicApi/appsettings.json`)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=academic.db"
  }
}
```

### 2. Frontend (`AcademicHybridApp/MauiProgram.cs`)
```csharp
// Base URL dikonfigurasi ke Port 5057
string apiBaseUrl = "http://localhost:5057/";

if (DeviceInfo.Platform == DevicePlatform.Android)
{
    apiBaseUrl = "http://10.0.2.2:5057/"; // IP localhost emulator Android
}

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });
```

---

## 💻 Langkah-Langkah Menjalankan Proyek

### 1. Kloning Repositori Git
Buka terminal atau Git Bash pada komputer Anda dan lakukan kloning repositori:
```bash
git clone https://github.com/Jhonhil/AcademicApp_72230670.git
cd AcademicApp_72230670/AcademicApp
```

---

### 2. Mempersiapkan Database & Migrasi (EF Core)
Aplikasi telah menyertakan berkas basis data SQLite bawaan (`academic.db`). Namun, apabila Anda ingin me-reset database atau menerapkan migrasi pada database kosong:
```powershell
# 1. Pastikan dotnet-ef tools terinstal (opsional jika belum pernah diinstal)
dotnet tool install --global dotnet-ef

# 2. Terapkan migrasi ke SQLite
dotnet ef database update --project AcademicApi
```
> **Catatan:** Saat backend API dijalankan pertama kali, kode `db.Database.Migrate()` pada `Program.cs` juga secara otomatis akan memvalidasi skema tabel dan mengisi data awal (*seed data*: 3 dosen & 5 mahasiswa).

---

### 3. Menjalankan Aplikasi

#### 🔹 Cara 1: Menggunakan Visual Studio 2022 / 2026 (Direkomendasikan)
1. Buka berkas solusi `AcademicApp.slnx` di Visual Studio.
2. Di panel **Solution Explorer**, klik kanan pada nama Solution **AcademicApp** &rarr; pilih **Configure Startup Projects...**
3. Pilih opsi **Multiple startup projects**:
   * Set **AcademicApi** ke aksi **Start**
   * Set **AcademicHybridApp** ke aksi **Start**
4. Klik **Apply** lalu **OK**.
5. Tekan tombol **F5** (atau klik tombol **Start**).
6. Browser Swagger UI (`http://localhost:5057/swagger`) dan Aplikasi Desktop Blazor Hybrid (.NET MAUI Windows) akan terbuka serta terhubung secara otomatis.

#### 🔹 Cara 2: Menggunakan Terminal / PowerShell (CLI)
Buka 2 jendela terminal / PowerShell terpisah di dalam direktori `AcademicApp`:

* **Terminal 1 — Menjalankan Backend Web API:**
  ```powershell
  dotnet run --project AcademicApi
  ```
  *API akan aktif mendengarkan request di `http://localhost:5057`.*  
  *Dokumentasi Swagger UI interaktif dapat diakses melalui browser di: `http://localhost:5057/swagger`.*

* **Terminal 2 — Menjalankan Frontend Blazor Hybrid:**
  ```powershell
  dotnet run --project AcademicHybridApp -f net10.0-windows10.0.19041.0
  ```
  *(Parameter `-f net10.0-windows10.0.19041.0` secara eksplisit memilih target platform Windows desktop).*

---

### 4. Menjalankan Pengujian Unit Otomatis (Unit Testing)
Untuk memverifikasi fungsionalitas logika bisnis backend, aturan proteksi dosen wali, pencegahan NIDN/NIM duplikat, dan validasi data secara otomatis:
```powershell
dotnet test
```
*Hasil pengujian yang diharapkan: Seluruh 8 test case lulus 100% (`Passed: 8, Failed: 0`).*

---

## 📋 Hasil Skenario Pengujian Minimum (Test Cases)

| ID | Skenario Pengujian | Hasil Yang Diharapkan | Status |
| :---: | :--- | :--- | :---: |
| **T01** | Menambah dosen dengan seluruh data valid. | Data tersimpan di SQLite dan muncul pada tabel daftar dosen. | ✅ PASS |
| **T02** | Menambah dosen dengan email tidak valid. | Form menolak submit dan pesan error validasi tampil di bawah field. | ✅ PASS |
| **T03** | Menambah dosen dengan NIDN yang sama. | API merespons `409 Conflict` dan pesan peringatan duplikasi tampil. | ✅ PASS |
| **T04** | Menambah mahasiswa dan memilih dosen wali. | Data tersimpan dengan relasi FK `DosenId` yang sesuai. | ✅ PASS |
| **T05** | Mengubah dosen wali mahasiswa. | Dropdown diperbarui, daftar mahasiswa menampilkan nama dosen wali baru. | ✅ PASS |
| **T06** | Menghapus mahasiswa. | Data terhapus dari daftar UI dan tabel SQLite. | ✅ PASS |
| **T07** | Menghapus dosen yang masih menjadi wali. | API menolak delete (`409 Conflict`) & pesan peringatan muncul di Blazor. | ✅ PASS |
| **T08** | Mengakses ID yang tidak tersedia. | API mengembalikan status `404 Not Found`. | ✅ PASS |
| **T09** | API tidak aktif saat frontend dibuka. | UI menampilkan alert kegagalan koneksi tanpa crash/berhenti tidak terkontrol. | ✅ PASS |

---

## 🤖 Sumber & Alat Bantu Utama

1. **Dokumentasi Microsoft Learn:**
   * [ASP.NET Core Web API Endpoints & Swagger](https://learn.microsoft.com/en-us/aspnet/core/web-api/)
   * [.NET MAUI Blazor Hybrid App Development](https://learn.microsoft.com/en-us/dotnet/maui/blazor/)
   * [Entity Framework Core SQLite Provider](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/)
2. **AI Tooling (Gemini AI):** Digunakan sebagai alat bantu konsultasi arsitektur DTO, pembuatan template validasi DataAnnotations, serta penyusunan struktur dokumentasi `README.md`.

---

### 🌟 Fitur Bonus yang Diterapkan (+10 Poin)
1. **Dashboard Ringkas (+2 Poin):** Menampilkan statistik total Dosen & Mahasiswa secara *real-time* di halaman utama `Home.razor`.
2. **Pencarian Mahasiswa (+3 Poin):** Fitur *Search Bar* instan berdasarkan NIM atau Nama Mahasiswa pada `MahasiswaList.razor`.
3. **Sorting / Pengurutan (+2 Poin):** Klik kolom tabel untuk mengurutkan data (*Ascending/Descending*) secara interaktif.
4. **Unit Test Backend (+3 Poin):** Menggunakan `xUnit` & `EF Core In-Memory` pada proyek `AcademicApi.Tests` (8 skenario pengujian komprehensif untuk `DosenController` dan `MahasiswaController`, 100% lulus).

---

## 📦 Berkas yang Dikumpulkan (Deliverables)

Berdasarkan ketentuan resmi pada lembar tugas UTS (Halaman 7):

| No | Deliverable | Isi Minimum | Status & Keterangan |
| :-: | :--- | :--- | :--- |
| **1** | **Source Code** | Solution backend dan frontend, tanpa folder `bin` dan `obj`. | ✅ Lengkap di repositori (`.gitignore` aktif mengecualikan bin/obj). |
| **2** | **Database** | EF Core migration dan basis data SQLite. | ✅ Folder `AcademicApi/Migrations/` & berkas `academic.db`. |
| **3** | **README.md** | Prasyarat, connection string, panduan menjalankan, dan data uji. | ✅ Lengkap terdokumentasi pada berkas ini. |
| **4** | **Dokumentasi PDF/DOCX** | Deskripsi aplikasi, arsitektur, model data, endpoint, screenshot Swagger & screenshot aplikasi. | 📄 Disusun sebagai laporan dokumen pengumpulan tugas. |
| **5** | **Video Demo** | Durasi 3–5 menit memperlihatkan CRUD dosen, mahasiswa, validasi, & relasi wali. | 🎥 Disiapkan untuk demonstrasi pengujian. |
| **6** | **Tautan Repositori** | Repositori Git dengan commit yang menunjukkan progres pengerjaan. | ✅ [AcademicApp_72230670 (GitHub)](https://github.com/Jhonhil/AcademicApp_72230670) |

---

## ✅ Checklist Sebelum Pengumpulan

- [x] Backend dapat build dan berjalan tanpa error.
- [x] Swagger UI menampilkan seluruh endpoint CRUD Dosen dan Mahasiswa.
- [x] EF Core Code-First Migration (`Migrations/`) dan Database SQLite (`academic.db`) terintegrasi lengkap dengan seed data awal.
- [x] Frontend terhubung ke Base URL API yang tepat (`http://localhost:5057/` / `http://10.0.2.2:5057/`).
- [x] CRUD Dosen dan Mahasiswa telah diuji dan berfungsi.
- [x] Dropdown pilihan Dosen Wali pada form mahasiswa diperoleh dinamis dari API Dosen.
- [x] Proteksi hapus dosen yang masih bertugas sebagai Dosen Wali berfungsi (`409 Conflict`).
- [x] Dialog konfirmasi sebelum operasi hapus data telah diterapkan pada Dosen dan Mahasiswa.
- [x] Validasi input (client-side & server-side) serta notifikasi/alert status berhasil & gagal telah diterapkan.
- [x] Unit tests xUnit otomatis lulus 100% (8 test cases).
- [x] Folder `bin` dan `obj` tidak ikut terunggah ke repositori Git (`.gitignore` aktif).
- [x] Dokumen `README.md` dan tautan repositori sudah lengkap.
