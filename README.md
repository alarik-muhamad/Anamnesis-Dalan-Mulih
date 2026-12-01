# Anamnesis: Dalan Mulih (WinForms + GDI+, tanpa engine)

Anamnesis: Dalan Mulih merupakan gim 2D platformer dengan elemen petualangan, combat, eksplorasi, dan pilihan moral yang memengaruhi ending. Gim dikembangkan menggunakan C# dengan Windows Forms dan GDI+ tanpa menggunakan game engine eksternal.

Pemain akan menjelajahi empat area, berinteraksi dengan NPC, mengumpulkan item, menghadapi berbagai musuh dan boss, serta menentukan akhir perjalanan melalui pilihan yang dibuat selama permainan.

## Kebutuhan Sistem

- Windows.
- Visual Studio 2022 (workload ".NET desktop development").
- .NET 8 SDK.
- NAudio untuk pemutaran background music dan sound effects.

Jalankan dengan membuka `AnamnesisDalanMulih.csproj` melalui Visual Studio, kemudian tekan F5.

Alternatif melalui terminal:

```bash
dotnet restore
dotnet build
dotnet run --project AnamnesisDalanMulih.csproj
```

## Kontrol

| Tombol | Fungsi |
|---|---|
| A/D atau panah kiri/kanan | Gerak |
| Space / W / Up | Lompat (tahan = lebih tinggi) |
| E | Bicara dengan NPC, berinteraksi, dan membuka pintu |
| 1 / 2 / 3 | Pakai item di slot (Ramuan = +1 HP) |
| Enter / E / Space | Lanjut dialog |
| W/S + Enter atau tombol angka | Memilih jawaban dalam dialog |
| F1 | Debug: tampilkan karma, flag, dan ending saat ini |
| Esc | Membuka Pause Menu saat gameplay |
| W/S | Navigasi pilihan menu |
| A/D | Menyesuaikan nilai pada Settings |

## Fitur Gim

### Main Menu, Pause Menu, dan Settings

- Main Menu untuk memulai permainan, membuka Settings, dan melihat Credits.
- Pause Menu untuk menjeda permainan dan mengakses pilihan menu.
- Pengaturan Music Volume dan SFX Volume secara terpisah.
- Pengaturan Screen Shake (ON/OFF).
- Background music dan sound effects terintegrasi selama permainan.

### Gameplay dan Visual Feedback

- HUD yang menampilkan informasi HP pemain dan inventory.
- Floating damage indicator ketika pemain atau musuh menerima damage.
- Healing indicator ketika pemain memulihkan HP.
- Combat particles dan hit impact effects.
- Enemy death effects ketika musuh dikalahkan.
- Screen shake sebagai feedback saat terjadi benturan atau damage.
- Fade in dan fade out pada perpindahan area.
- Area Information Banner saat memasuki area.
- Indikator interaksi dengan NPC dan pintu.
- Low HP Warning ketika HP pemain berada pada kondisi kritis.
- Notifikasi item, checkpoint, dan objective dengan penyesuaian tampilan serta pencegahan notifikasi duplikat.

## Karakter

Karakter menggunakan gaya visual sederhana berbasis bentuk geometris yang digambar melalui kode.

- Pemain: putih, satu mata.
- NPC: berwarna, dua mata. Terdiri dari Laras, Mbah Sarwo, Bu Lastri, Kang Darman, Pak Lurah, Raka, dan Penjaga Ingatan.
- Musuh: memiliki variasi warna, dua mata, alis marah, dan lifebar di atas kepala.
- Boss: memiliki HP lebih besar, pola serangan khusus, serta perubahan perilaku berdasarkan kondisi HP.

Musuh dilukai dengan MENGINJAK dari atas (1 injakan = 1 HP). Sentuhan dari samping atau terkena serangan musuh menyebabkan pemain kehilangan HP.

## Alur Cerita dan Area

### Area 1 — Hutan Lupa

- Mengambil Liontin Zamrud dan Ramuan.
- Membantu atau mengabaikan Laras.
- Menyerahkan liontin kepada Mbah Sarwo untuk mempelajari mekanisme menginjak musuh.
- Mengalahkan boneka latihan untuk membuka akses menuju area berikutnya.

### Area 2 — Desa Tanpa Suara

- Menyelesaikan interaksi terkait surat Bu Lastri.
- Menghadapi godaan Kang Darman dan berinteraksi dengan Pak Lurah.
- Mengalahkan mini boss Rasa Tidak Aman (5 HP).
- Mendapatkan Kunci Gerbang yang diperlukan untuk melanjutkan perjalanan.

### Area 3 — Lembah Ingatan

Area tambahan yang memperluas perjalanan pemain sebelum mencapai Gerbang Pulang.

- Menjelajahi area dengan platform, duri, jurang, dan checkpoint.
- Berinteraksi dengan NPC Penjaga Ingatan.
- Menghadapi Bayang Ingatan dan Bisikan Palsu.
- Mengumpulkan tiga Fragmen Ingatan yang tersebar di sepanjang area.
- Mengalahkan mini boss Penyesalan (6 HP).
- Memenuhi objective untuk membuka akses menuju Gerbang Pulang.

Fragmen Ingatan menggunakan penghitung tersendiri sehingga tidak mengisi slot inventory utama.

### Area 4 — Gerbang Pulang

- Berinteraksi dengan Raka yang terluka.
- Menghadapi final boss Depresi (8 HP).
- Membuka pintu terakhir menuju ending berdasarkan perjalanan dan pilihan moral pemain.

Perpindahan area bersifat permanen (tidak bisa kembali ke area sebelumnya). HP pemain dapat dipulihkan melalui checkpoint, ramuan, dan saat memasuki area baru.

## Enemy dan Boss

Gim memiliki beberapa variasi perilaku musuh, seperti patroli, charge attack, ranged attack, dan slam attack.

| Enemy / Boss | Area | HP | Karakteristik |
|---|---|---:|---|
| Rasa Tidak Aman | Area 2 | 5 | Mini boss original |
| Bayang Ingatan | Area 3 | 2 | Charger dengan serangan terjangan |
| Bisikan Palsu | Area 3 | 2 | Shooter dengan serangan proyektil |
| Penyesalan | Area 3 | 6 | Dash Attack dan Projectile Attack |
| Depresi | Area 4 | 8 | Jump Slam dan Shockwave |

### Mini Boss Penyesalan

Penyesalan memiliki behavior khusus (`Regret`) yang membedakannya dari final boss Depresi.

- Fase 1 (4–6 HP): menggunakan Dash Attack dan serangan proyektil secara bergantian.
- Fase 2 (1–3 HP): meningkatkan kecepatan serangan dan menembakkan beberapa proyektil secara berturut-turut.
- Telegraph: memberikan tanda sebelum melakukan serangan.
- Recovery: memberikan kesempatan kepada pemain untuk menyerang setelah boss menyelesaikan serangannya.
- Boss Health Bar: menampilkan informasi HP boss selama pertarungan.

### Final Boss Depresi

Depresi mempertahankan behavior `Slammer` original dengan serangan Jump Slam dan Shockwave. Pemain perlu menghindari serangan dan mencari kesempatan untuk menginjak boss hingga seluruh HP habis.

## Karma dan Ending

Terdapat tujuh titik pilihan moral original (Laras, Lastri, Darman, Lurah, Rasa Tidak Aman, Raka, dan Depresi), masing-masing memberikan nilai +1 / -1 / 0.

| Kondisi | Ending |
|---|---|
| Karma >= 2 | Good Samaritan |
| Karma <= -2 | Criminal |
| Karma di antara -1 dan 1 | Indecisive |
| Menyerah setelah Game Over | Terlupakan (Bad Ending) |

Jika HP habis, pemain memasuki Game Over dengan pilihan "Coba lagi" untuk mengulang area atau "Menyerah" untuk menuju Bad Ending.

Penambahan Lembah Ingatan tidak mengubah sistem karma dan kondisi ending original.

Setelah ending, layar Credits tampil secara otomatis. Credits juga dapat diakses melalui Main Menu.

## Inventori dan Item

Inventory memiliki tiga slot. Jika inventory penuh, pemain dapat memilih item yang akan dibuang.

Item hadiah NPC mengharuskan pemain menyediakan slot, sedangkan item di lantai dapat ditinggalkan.

Liontin Zamrud dan Kunci Gerbang tidak dapat dibuang untuk mencegah permainan mengalami kondisi buntu.

| Item | Fungsi |
|---|---|
| Liontin Zamrud | Item penting dalam alur cerita Area 1 |
| Ramuan | Memulihkan 1 HP pemain |
| Surat Bu Lastri | Item yang berkaitan dengan interaksi dan pilihan moral |
| Kunci Gerbang | Membuka akses gerbang untuk melanjutkan perjalanan |
| Fragmen Ingatan | Objective tambahan di Area 3 dengan penghitung terpisah dari inventory |

## Audio

Sistem audio menggunakan NAudio untuk memutar background music dan sound effects.

Music Volume dan SFX Volume dapat diatur secara terpisah melalui Settings.

### Audio Original

| File | Fungsi |
|---|---|
| `music.mp3` | Background music |
| `deal-damage.mp3` | Pemain memberikan damage kepada musuh |
| `hit.mp3` | Pemain menerima damage |
| `death.mp3` | Pemain kehabisan HP |
| `stage-clear.mp3` | Menyelesaikan dan berpindah area |

### Audio Tambahan

| File | Fungsi |
|---|---|
| `checkpoint.mp3` | Aktivasi checkpoint |
| `heal.mp3` | Menggunakan ramuan |
| `pickup-herb.mp3` | Mengambil ramuan |
| `pickup-key.mp3` | Mengambil kunci |
| `pickup-letter.mp3` | Mengambil surat |
| `pickup-memory.mp3` | Mengambil Fragmen Ingatan |
| `pickup-pendant.mp3` | Mengambil Liontin Zamrud |
| `pickup-item.mp3` | Mengambil item lainnya |

Sound effect item diputar berdasarkan jenis item yang berhasil diperoleh pemain. Sound effect checkpoint tidak diputar berulang kali ketika pemain tetap berada pada checkpoint yang sudah aktif.

Seluruh file audio berada pada direktori `Assets/Audio/`.

Musik dan SFX original karya Alarik Muhamad Nakharry tetap dipertahankan. SFX tambahan merupakan audio sintetis untuk melengkapi feedback interaksi pemain.

## Aset PNG (Opsional)

Tanpa aset PNG, karakter dan lingkungan tetap dapat digambar melalui kode menggunakan bentuk outline.

Aset yang saat ini mendukung PNG adalah pemain dan tile.

| File | Isi |
|---|---|
| `Assets/Sprites/player_idle.png` | Strip horizontal animasi idle, frame 16x16 |
| `Assets/Sprites/player_run.png` | Strip horizontal animasi run, frame 16x16 |
| `Assets/Sprites/player_jump.png` | Strip horizontal animasi jump, frame 16x16 |
| `Assets/Tiles/tileset.png` | Strip horizontal tile 16x16: tile 1 = tanah, tile 2 = duri |

NPC dan musuh masih menggunakan bentuk outline yang digambar melalui kode.

## Mengedit Cerita dan Level

- Dialog, posisi NPC, musuh, item, dan pintu original: `Game/Areas.cs`.
- Konfigurasi area Lembah Ingatan: `Game/MemoryValley.cs`.
- Behavior dan pola serangan musuh: `Game/Enemy.cs`.
- Inventory, item, dan game state: `Game/Items.cs`.
- Gameplay, interaksi, HUD, visual feedback, dan audio trigger: `Scenes/PlayScene.cs`.
- Pengaturan audio: `Engine/AudioManager.cs`.
- Pengaturan permainan: `Engine/GameSettings.cs`.

### Tilemap

| File | Area |
|---|---|
| `Assets/Levels/area1.csv` | Hutan Lupa |
| `Assets/Levels/area2.csv` | Desa Tanpa Suara |
| `Assets/Levels/memory_valley.csv` | Lembah Ingatan |
| `Assets/Levels/area3.csv` | Gerbang Pulang |

Kode tile:

- 0 = kosong.
- 1 = padat.
- 2 = duri.

Ukuran tile adalah 16x16 piksel. Tinggi lompatan maksimal sekitar 47 piksel, sehingga rintangan vertikal disarankan maksimal dua tile.

Batas aman teks adalah sekitar 150 huruf per kotak dialog dan 28 huruf per pilihan.

## Struktur Project

```text
Anamnesis-Dalan-Mulih/
├── Assets/
│   ├── Audio/
│   ├── Levels/
│   │   ├── area1.csv
│   │   ├── area2.csv
│   │   ├── area3.csv
│   │   └── memory_valley.csv
│   ├── Sprites/
│   └── Tiles/
├── Engine/
│   ├── Animation.cs
│   ├── AssetManager.cs
│   ├── AudioManager.cs
│   ├── Camera.cs
│   ├── GameSettings.cs
│   ├── GameWindow.cs
│   ├── InputState.cs
│   ├── Tilemap.cs
│   └── Ui.cs
├── Game/
│   ├── Areas.cs
│   ├── Body.cs
│   ├── BoxSprite.cs
│   ├── Dialog.cs
│   ├── Enemy.cs
│   ├── Entities.cs
│   ├── Items.cs
│   ├── MemoryValley.cs
│   └── Player.cs
├── Scenes/
│   ├── CreditsScene.cs
│   ├── EndingScene.cs
│   ├── GameOverScene.cs
│   ├── IntroScene.cs
│   ├── MenuScene.cs
│   ├── PauseScene.cs
│   ├── PlayScene.cs
│   └── SettingsScene.cs
├── AnamnesisDalanMulih.csproj
└── README.md
```

## Teknologi

| Teknologi | Penggunaan |
|---|---|
| C# | Bahasa pemrograman utama |
| .NET 8 | Framework aplikasi |
| Windows Forms | Game window dan input |
| GDI+ | Rendering karakter, lingkungan, UI, dan visual effects |
| NAudio | Background music dan sound effects |
| CSV | Penyimpanan data tilemap |
| Git & GitHub | Version control dan kolaborasi pengembangan |
