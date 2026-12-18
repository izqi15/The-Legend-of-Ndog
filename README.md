# The Legend of Ndog — Chapter 1

Versi ini dikembangkan dari [master 102cd2d](https://github.com/izqi15/The-Legend-of-Ndog/commit/102cd2dc649334dd47f903dc51d7c6d27baaba78) dengan acuan Game Desain Document tanggal 30 Oktober 2026. Chapter 1 bernama The Awakening of Fire.

## Menjalankan proyek

1. Ekstrak ZIP ke folder baru. Hindari menimpa folder kerja lama.
2. Di Unity Hub, pilih **Add → Add project from disk** dan buka folder **Ndog** yang berisi Assets, Packages, dan ProjectSettings.
3. Gunakan Unity **6000.7.0f1** sesuai ProjectVersion.txt. Saat dibuka pertama kali, tunggu Unity mengunduh paket dari manifest dan membangun ulang Library.
4. Buka **Assets/Prototype.unity** lalu klik **Play**. Pilih tampilan Game 16:9 atau lanskap. Peta, karakter, dan UI dibuat saat Play sehingga tampilan Scene saat belum dimainkan akan terlihat kosong.
5. Untuk memeriksa salah satu level, hentikan Play lalu pilih **Tools → The Legend of Ndog → Preview**. Pilih level 1–5 atau Ember Camp. Preview menggunakan profil sementara dengan statistik contoh. Hentikan Play untuk kembali ke profil normal.
6. Di **File → Build Profiles**, gunakan daftar scene global. Bila profil lokal mengaktifkan override, matikan override atau jadikan Assets/Prototype.unity scene pertama. Jika membangun untuk Android, pasang Android Build Support beserta SDK, NDK dan OpenJDK yang sesuai melalui Unity Hub.

Satu scene dimuat ulang saat berganti level. Setiap level memiliki peta, daftar musuh, target, dan syarat keluar sendiri. Tidak perlu membuat atau menambahkan scene Level 1–5 secara manual.

## Panduan bermain

| Level | Isi | Syarat selesai |
| --- | --- | --- |
| 1 · Telur di Antara Bara | 3 Goblin di ruang pertama | Ikuti tutorial penetasan Ignis, kalahkan ketiga Goblin, seberangi jembatan, nyalakan 1 obor, lalu lewati gerbang utara. |
| 2 · Lorong Basalt | 5 musuh (3 Goblin dan 2 Cave Bat), dibagi 2 + 3 | Bersihkan kedua ruangan lalu masuk gerbang timur. Tidak ada obor. |
| 3 · Dua Obor | 8 musuh (6 Goblin dan 2 Orc), dibagi 4 + 4 | Bersihkan kedua ruangan, nyalakan kedua obor di barat dan masuki gerbang. |
| 4 · Ambang Kawah | 12 musuh (4 Goblin, 4 Cave Bat dan 4 Orc), dibagi 6 + 6 | Bersihkan kedua ruangan, nyalakan 3 obor lalu masuki gerbang utara. |
| 5 · Ignaroth | Arena boss, serangan fisik dan erupsi lava | Kalahkan Ignaroth. Ambil loot untuk kembali ke Camp atau tinggalkan loot lewat gerbang utara. |

Di Level 1, ketiga Goblin mulai di luar jangkauan deteksi agar pemain sempat mempelajari kontrol. Level 2 memperkenalkan serangan menukik Cave Bat. Level 3 menempatkan satu Orc di setiap ruangan. Di Level 4, tiap ruangan berisi dua musuh dari tiap jenis. Statistik dan hadiah per monster tetap sama sehingga total EXP yang tersedia meningkat. Ignaroth tetap memiliki 500 HP.

Segel jembatan hilang setelah penjaga ruang pertama kalah. Obor berupa altar dengan kristal melayang. Berdiri dalam jarak 5 meter, arahkan karakter ke kristal dan gunakan Ignis setelah semua musuh di level itu kalah. Minimap menandai pemain dengan biru, musuh dengan merah, obor yang padam dengan kuning, dan gerbang dengan putih atau hijau.

| Aksi | PC | Layar sentuh |
| --- | --- | --- |
| Bergerak, berlari | WASD atau panah, tahan Shift | Joystick dan RUN |
| Menyerang | J atau klik kiri | ATTACK |
| Menghindar, melompat | Q, Spasi | DODGE, JUMP |
| Fire Breath | E | IGNIS |
| Mengambil item | F | Pick up |
| Inventaris, minum potion | I, H | Inventory, Potion |
| Lewati intro | Spasi atau klik | Ketuk layar |
| Ulang setelah kalah | R atau tunggu 4 detik | Ketuk layar |
| Pilih level di Travel Gate | G lalu F | Pilih level berikutnya lalu Mainkan |
| Keluar dari replay | C | Return to Camp |

## Save, kematian, dan replay

- Save memakai dua berkas lokal bergantian di Application.persistentDataPath bernama ndog-chapter1-0.json dan ndog-chapter1-1.json. Data lama ndog-fire-0.json dan ndog-fire-1.json tetap utuh. Progres dungeon lama tidak dikonversi. Permainan normal pertama dimulai di Level 1.
- Gerbang Level 1–4 menyimpan level selesai, EXP, level Keeper dan Ignis, Gold, material, potion, serta perlengkapan. Bila kalah, percobaan diulang dari awal level yang sama dengan data terakhir yang tersimpan. HP diisi ulang saat memuat level.
- Kemenangan atas Ignaroth menyimpan status tamat dan EXP. Loot boss baru masuk inventaris setelah diambil. Jika aplikasi ditutup sebelum item diambil, item di lantai akan hilang.
- Di Ember Camp tersedia Forge, informasi Ignis, toko potion, dan Travel Gate di utara. Setelah Chapter 1 selesai, Travel Gate dapat mengulang salah satu dari kelima level. Replay tidak memberikan EXP atau loot dan tidak menyimpan konsumsi potion. Saat kembali, progres Camp dipulihkan.
- Jumlah musuh dan obor, tata ruang, nama level, serta durasi adegan adalah keputusan implementasi. Chapter 2 dan sistem pergantian naga belum disertakan.

## Pengujian

**Tools → The Legend of Ndog → Test Chapter 1** menjalankan validasi startup scene, syarat gerbang, rute normal dan replay, jumlah, jenis dan jarak antarmonster, titik spawn, penyimpanan dan pemulihan data di folder uji terpisah. Peringatan tentang berkas yang sengaja dirusak selama pengujian pemulihan dapat muncul. Periksa pesan akhir di Console.

Pada saat paket disiapkan, aturan C# dan penyimpanan diuji di luar Unity memakai serializer .NET pengganti JsonUtility. Pemeriksaan mencakup file JSON, metadata, mesh lantai, titik jalur, tekstur inventaris, dan dekompresi aset Camp. Kompilasi penuh di Unity, pergerakan fisika, ukuran UI pada perangkat, Play Mode dan build Android masih memerlukan pengujian di Unity.

### Pengecekan Play Mode

- [ ] Jalankan setiap Preview. Pastikan karakter berdiri di lantai, HUD muncul, minimap sesuai ruangan dan tidak ada error di Console.
- [ ] Pastikan gerbang terkunci selama masih ada musuh atau obor yang belum aktif. Coba sentuh gerbang setelah terbuka.
- [ ] Kalah di Level 2 setelah mengambil loot. Pastikan Level 2 dimulai lagi tanpa loot dari percobaan yang gagal.
- [ ] Uji serangan menukik Cave Bat, serangan berat Orc dan fase kedua Ignaroth ketika HP tinggal setengah.
- [ ] Masuk Camp, beli potion, tingkatkan perlengkapan, lalu uji replay tanpa hadiah. Keluar dan masuk kembali untuk memeriksa save.
- [ ] Cek joystick dan seluruh tombol sentuh pada perangkat target.

## Integrasi ke repo lama

Paket ini dapat dibuka sendiri. Paket tidak memuat riwayat Git, cache Unity, SampleScene, atau tutorial template. Untuk mengintegrasikan perubahan, tutup Unity lalu gunakan branch terpisah dari revisi dasar. Pertahankan folder .git milik repo lama. Bandingkan perubahan lokal sebelum menyalin Assets, Packages, ProjectSettings, README.md, dan .gitignore ke root repo.

Berkas cache yang sudah dilacak Git tetap terlacak meskipun ada .gitignore. Perintah berikut melepaskan cache dari indeks di branch kerja sambil mempertahankan file di disk. Jalankan dari root repo lama jika akan menerapkan pembersihan tersebut. Periksa hasil sebelum commit.

```bash
git rm -r --cached --ignore-unmatch -- Library Temp Logs UserSettings Obj .vscode
git rm --cached --ignore-unmatch -- '*.csproj' '*.slnx' '*.sln' '.DS_Store' 'Assets/.DS_Store' 'Assets/_Game/.DS_Store'
git status --short
```

File konfigurasi inti berada di Assets/_Game/Scripts/ChapterOne.cs. CampJourney.cs menangani rute dan penyimpanan, FireDungeonGenerator.cs membangun ruangan, DungeonPuzzleSystem.cs mengatur syarat keluar, dan CombatSystem.cs menangani musuh dan hadiah.
