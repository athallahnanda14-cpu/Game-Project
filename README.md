# Lumenfall

Game open world action RPG bergaya anime, dibuat dengan Unity 6.3 LTS dan C#. Dunia Aurelis bisa dijelajahi bebas, ceritanya terdiri dari tujuh misi, pertarungannya bertumpu pada combo dan parry, dan karakter baru didapat lewat gacha memakai mata uang di dalam game (tidak ada transaksi uang sungguhan).

## Cara main

Tidak perlu memasang Unity.

1. Buka halaman [Releases](https://github.com/athallahnanda14-cpu/Game-Project/releases/latest), lalu unduh **`Lumenfall.zip`** di bagian **Assets**. Jangan ambil **Source code**, karena isinya hanya proyek Unity tanpa game yang siap dijalankan.
2. Klik kanan `Lumenfall.zip`, lalu pilih **Extract All**. Jangan menjalankan game langsung dari dalam zip.
3. Buka folder `Lumenfall` hasil ekstrak, lalu klik dua kali `Lumenfall.exe`. Biarkan semua berkas lain tetap di folder yang sama karena game membutuhkannya.
4. Pilih **Mulai Petualangan**. Daftar tombolnya ada di bagian [Kendali](#kendali).

Kalau muncul jendela biru **Windows protected your PC**, klik **More info > Run anyway**. Peringatan itu muncul karena `Lumenfall.exe` tidak bertanda tangan digital. Kalau Smart App Control sedang aktif, Windows bisa memblokir game tanpa menyediakan tombol untuk melanjutkan.

Untuk memperbarui game, unduh versi terbaru dan ganti folder lamanya. Kemajuan tersimpan di tempat terpisah, jadi tidak ikut terhapus.

## Kebutuhan

| | Minimum | Disarankan |
|---|---|---|
| Sistem | Windows 10 atau 11, 64-bit | Windows 11 |
| GPU | Mendukung DirectX 12, VRAM 6 GB | NVIDIA RTX seri 40, VRAM 8 GB ke atas |
| RAM | 16 GB | 32 GB |
| Ruang kosong | 1 GB | 1 GB |

Angka minimum adalah perkiraan. Game baru diuji di satu laptop dengan RTX 5070.

DLSS dan ray tracing hanya aktif pada kartu RTX. Di kartu lain game memilih preset yang lebih ringan secara otomatis.

Hasil pengukuran versi `.exe` di laptop dengan RTX 5070 (VRAM 8 GB) dan semua ray tracing bawaan menyala:

| Layar | Mode DLSS | Menjelajah | Bertarung |
|---|---|---|---|
| 1920 x 1080 | Kualitas | 66 sampai 95 FPS | 66 FPS |
| 2560 x 1600 | Performa | 55 sampai 78 FPS | 57 FPS |

## Membuka proyek di Unity

Bagian ini hanya untuk yang ingin mengubah game. Siapkan Unity 6000.3.31f1 (Unity 6.3 LTS) dengan modul Windows Build Support dan ruang kosong minimal 15 GB untuk folder `Library`.

Tetaplah memakai Unity 6000.3. Proyek ini dibangun di atas HDRP, dan Unity Hub memberi peringatan bahwa HDRP tidak lagi dilanjutkan di versi Unity yang lebih baru.

1. Buka Unity Hub, pilih **Add > Add project from disk**, lalu pilih folder repository ini.
2. Buka proyeknya dengan Unity 6000.3.31f1. Impor pertama memakan waktu cukup lama karena Unity mengolah model, tekstur, dan shader HDRP.
3. Setelah impor selesai, penyiapan Lumenfall berjalan sendiri. Prosesnya membuat material, prefab, daratan, dan scene `Assets/_Lumenfall/Scenes/Aurelis.unity`.
4. Saat muncul pesan **Lumenfall siap dimainkan**, tekan tombol **Play**.

Unity akan membuat berkas `.meta` dan folder `Generated`, `Scenes`, serta `Resources`. Semuanya ikut di-commit. Folder `Library`, `Temp`, `Logs`, dan `Builds` sudah diabaikan lewat `.gitignore`.

Menu **Tools > Lumenfall**:

| Menu | Fungsi |
|---|---|
| Bangun Ulang Semua | Mengulang penyiapan dari berkas sumber |
| Buka Scene Permainan | Membuka scene Aurelis |
| Buat Versi Windows (.exe) | Menghasilkan `Builds/Lumenfall/Lumenfall.exe` |
| Uji Otomatis | Menjalankan game sendiri, lalu menyimpan tangkapan layar dan daftar kesalahan di `Logs/Lumenfall/Uji` |
| Uji Cerita | Memainkan seluruh cerita dari awal sampai tamat dengan gamepad virtual, sekitar sepuluh menit |
| Uji Kelancaran | Berlari melintasi dunia sambil mengukur FPS dan mencatat penyebab frame yang tersendat |

Kalau ada langkah penyiapan yang gagal, rinciannya ada di Console dan `Logs/Lumenfall/setup.log`.

Kalau Smart App Control memblokir berkas buatan Unity (Burst), game tetap berjalan di Editor, hanya sedikit lebih lambat.

### Merilis versi baru

1. Jalankan **Tools > Lumenfall > Buat Versi Windows (.exe)**, lalu coba hasilnya di `Builds/Lumenfall`.
2. Hapus folder `Lumenfall_BurstDebugInformation_DoNotShip` di dalamnya, lalu jadikan folder `Lumenfall` satu berkas bernama `Lumenfall.zip`.
3. Buat rilis dengan tag baru di halaman Releases dan lampirkan `Lumenfall.zip`.

Jangan memasukkan `.exe` atau zip-nya ke commit. Beberapa berkas build melebihi batas 100 MB per berkas di GitHub, dan setiap versi lama akan terus memperbesar repository.

Tutup Unity Editor sebelum menjalankan versi `.exe`. Game memakai sekitar 4 GB memori GPU dan Editor bisa memakai hampir sebanyak itu juga. Di kartu 8 GB keduanya berebut, lalu FPS turun menjadi 11 sampai 24.

## Kendali

| Aksi | Keyboard dan mouse | Gamepad |
|---|---|---|
| Bergerak | WASD | Stik kiri |
| Kamera | Mouse | Stik kanan |
| Serangan beruntun | Klik kiri | X / Kotak |
| Serangan kuat | Tahan klik kiri | Tahan X / Kotak |
| Melontarkan musuh (di udara: menghunjam) | R | Y / Segitiga |
| Parry, tahan untuk bertahan | Klik kanan | LB / L1 |
| Mengelak, tahan untuk berlari | Shift | B / Lingkaran |
| Lompat, tahan di udara untuk melayang | Spasi | A / Silang |
| Skill | E | RB / R1 |
| Ultimate | Q | RT / R2 |
| Kunci target | Tab atau klik tengah | R3 |
| Interaksi dan eksekusi | F | LT / L2 |
| Ganti karakter | 1 sampai 4 | D-pad |
| Menu, peta, panggilan, karakter, tas, misi | Esc, M, V, C, B, J | Start, Select |
| Memilih dan kembali di menu | Klik, Esc | D-pad dengan A / Silang, B / Lingkaran |
| Menampilkan kursor | Tahan Alt | |

Parry dan elakan sempurna dilakukan tepat sebelum serangan musuh mengenai. Lingkaran atau jalur merah di tanah berarti serangan itu tidak bisa ditangkis, jadi harus dihindari. Saat meter hancur musuh penuh, dekati lalu tekan F untuk eksekusi.

## Isi permainan

- Enam karakter dengan empat jenis senjata, skill, ultimate, pasif, dan enam konstelasi: Lyra (Lux), Kaelis (Ignis), Seraphine (Umbra), Mirelle (Aqua), Sylvie (Ventus), Freya (Glacies).
- Dua belas senjata yang bisa dinaikkan level dan ditempa.
- Empat banner. Peluang bintang 5 di banner karakter 0,6%, mulai naik di panggilan ke-74, dan pasti didapat di panggilan ke-90. Kalau yang keluar bukan karakter unggulan, bintang 5 berikutnya dijamin unggulan. Riwayat dan peluang bisa dilihat di layar Panggilan.
- Delapan wilayah, delapan titik teleportasi, sembilan perkemahan musuh, 42 peti di alam bebas, dan Serpihan Cahaya yang tersebar.
- Siklus siang dan malam, awan volumetrik, laut dan danau, serta vegetasi yang bergerak mengikuti angin.

Simpanan ada di `%USERPROFILE%\AppData\LocalLow\Lumenfall\Lumenfall\lumenfall_save.json`.

## DLSS dan ray tracing

Atur di **Pengaturan** dalam game. DLSS punya mode Kualitas, Seimbang, Performa, Ultra Performa, dan DLAA. Pilihan awalnya mengikuti resolusi layar: Kualitas di 1080p, Seimbang di 1440p, dan Performa di atasnya. Ray tracing bisa dinyalakan terpisah untuk pantulan, cahaya global, ambient occlusion, dan bayangan matahari. Bayangan ray tracing paling berat, jadi bawaannya mati.

## Struktur folder

```
Assets/_Lumenfall/
  Art/         model FBX, animasi, tekstur, dan gambar antarmuka
  Audio/       musik dan efek suara
  Data/        karakter, senjata, musuh, banner, cerita, dan isi dunia dalam JSON
  Fonts/       huruf antarmuka beserta lisensinya
  Scripts/
    Runtime/   kode permainan, dipisah per sistem
    Editor/    aturan impor, penyiapan proyek, build, dan uji otomatis
  Settings/    aset HDRP
  Shaders/     shader karakter, garis tepi, vegetasi, dan efek
  UI/          gaya antarmuka (USS)
  World/       peta tinggi, lapisan tanah, sebaran tanaman, dan letak bangunan
ArtSource/     berkas .blend serta skrip Python pembuat model, animasi, dunia, dan suara
```

Cerita bisa diperpanjang lewat `Data/story.json`, dan angka keseimbangan ada di `Data/characters.json`, `weapons.json`, `enemies.json`, serta `banners.json`. Tidak perlu mengubah kode untuk keduanya.

## Asal aset

Semua karakter, senjata, musuh, animasi, bangunan, tanaman, tekstur, efek suara, dan musik dibuat khusus untuk proyek ini dengan Blender dan Python. Pengecualiannya:

- Huruf Nunito dan Marcellus, lisensi SIL Open Font License (salinannya di `Assets/_Lumenfall/Fonts`).
- Musik dirender memakai soundfont FluidR3 GM, lisensi MIT.
- Isi `Assets/_Lumenfall/Settings` dan `ProjectSettings` berasal dari templat HDRP bawaan Unity, lisensi Unity Companion License.
