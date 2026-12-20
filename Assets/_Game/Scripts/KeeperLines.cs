// Dialogue text and story selection. None of these conversations grants an item.
public enum Voice { Keeper, Arven, Elara }

public sealed class KeeperLines
{
    public readonly string Id;
    public readonly Voice[] Speakers;
    public readonly string[] Words;
    KeeperLines(string id,Voice first,string question,string reply,string advice)
    {
        Id=id;
        Speakers=new[]{first,Voice.Keeper,first};
        Words=new[]{question,reply,advice};
    }
    static KeeperLines A(int n,string a,string k,string end) =>
        new KeeperLines("arven."+n,Voice.Arven,a,k,end);
    static KeeperLines E(int n,string e,string k,string end) =>
        new KeeperLines("elara."+n,Voice.Elara,e,k,end);

    public static KeeperLines Camp(bool elara,int completed,IgnisCare.Phase phase)
    {
        int n=completed==0 ? (int)phase-4 : completed;
        if(elara) return Elements(n);
        switch(n)
        {
            case -4:return A(n,"Masih mencari besi sisa pertempuran? Aku baru pulang dari lorong utara.",
                "Satu bilah yang masih bagus saja sudah cukup. Ada apa di sana?",
                "Obor di dindingnya padam semua. Bawa obormu sendiri. Kalau dengar bunyi ketukan kecil, berhenti dan dengarkan.");
            case -3:return A(n,"Tadi kau bilang mau membawa pulang besi. Sejak kapan besi punya sayap?",
                "Dia menetas di tanganku. Sekarang dia tak mau lepas.",
                "Bawa dia ke Elara di timur. Biar aku yang menjaga gerbang malam ini.");
            case -2:return A(n,"Setiap kali kau menoleh ke inkubator, aku ikut menoleh.",
                "Aku cuma ingin memastikan dia masih bernapas.",
                "Lihat cahaya biru itu. Selama masih berdenyut, biarkan si kecil tidur.");
            case -1:return A(n,"Lihat siapa yang mengikuti langkahmu. Sepertinya kau punya rekan baru.",
                "Ignis sudah siap. Bagaimana cara keluar dari ruang pertama?",
                "Habisi penjaga jembatan. Di seberang ada obor batu yang tak bisa dinyalakan dengan api biasa.");
            case 1:return A(n,"Kau melihat bayangan di langit-langit lorong?","Kukira itu jelaga.","Itu kelelawar. Begitu mereka menukik, mengelaklah ke samping.");
            case 2:return A(n,"Di ujung jembatan barat ada dua obor.","Kenapa keduanya padam?","Para penjaga memadamkannya. Habisi mereka sebelum mendekati obor.");
            case 3:return A(n,"Kawah itu punya tiga penanda.","Tiga obor lagi?","Benar. Jangan lewatkan dua yang di sisi ruangan.");
            case 4:return A(n,"Lantai arena Ignaroth bergetar sebelum lava menyembur.","Bagaimana kalau dia mendekat?","Perhatikan lengannya. Menjauhlah sebelum tinjunya menghantam tanah.");
            case 5:return A(n,"Sejak Ignaroth tumbang, es mulai tumbuh di sisi utara gerbang.",
                "Jejak kecil itu menuju ke dalam es. Kau melihatnya juga?",
                "Ya. Kalau masih ada rampasan Ignaroth, ambil dulu di api unggun. Lalu cari sumber jejak itu.");
            case 6:return A(n,"Aku pernah kehilangan ransel di jembatan timur. Kelelawarnya suka menyambar dari atas.",
                "Bisa kutebak ke mana mereka akan menukik?",
                "Saat sayapnya terangkat, segera geser ke samping. Di seberang, sisakan ruang untuk menghindari Orc.");
            case 7:return A(n,"Di ruang berikutnya ada dua bekas ukiran. Mangkuk di depan, ombak di belakang.",
                "Berarti aku harus menyalakan sesuatu dulu?",
                "Benar. Cari obor setelah pertempuran. Jangan buru-buru ke air.");
            case 8:return A(n,"Urutan di depan takhta es terbalik. Dulu aku nyaris tercebur di sana.",
                "Genangannya dulu, baru obor?",
                "Tepat. Tunggu sampai permukaannya benar-benar membeku sebelum melangkah.");
            case 9:return A(n,"Aku bisa mendengar langkah Cryomor dari sini.",
                "Kalau dia menghantam tanah, aku harus mundur sejauh apa?",
                "Lihat retakan biru di bawah kakimu. Keluar dari batasnya, lalu balas setelah pukulannya selesai.");
            case 10:return A(n,"Di balik takhta Cryomor ada tangga menuju reruntuhan. Anak tangganya bergetar tiap kali langit menyala.",
                "Suara ketukan itu muncul lagi, seperti saat kutemukan Ignis.",
                "Kalau begitu, telusuri ruang pertama sebelum menyeberang. Cari cahaya emas.");
            case 11:return A(n,"Galeri Guntur berbelok ke barat. Suara di sana suka memantul.",
                "Jadi kalau kudengar satu Orc…",
                "Bisa saja ada dua. Bersihkan kedua ruangan. Tak ada segel yang perlu kau buka kali ini.");
            case 12:return A(n,"Di menara timur, tiga penjaga pernah membawa tiga kunci berbeda.",
                "Aku punya tiga naga. Itu cukup?",
                "Cukup. Setelah melewati air, belok ke timur. Inti terakhir ada di seberang jembatan.");
            case 13:return A(n,"Benteng berikutnya seperti bayangan menara yang baru kau lewati.",
                "Kalau kemarin ke timur, sekarang ke barat?",
                "Benar. Jembatannya sempit. Selesaikan pertarungan sebelum mendekati bibir jurang.");
            case 14:return A(n,"Kau pernah melihat kilat merayap di tanah? Itu tanda Voltazar bersiap menerjang.",
                "Aku bisa mendahuluinya kalau berlari?",
                "Lebih aman menghindar ke samping. Setelah dia lewat, baru dekati punggungnya.");
            case 15:return A(n,"Badai sudah reda. Sekarang aku bisa melihat gerbang terakhir dari menara.",
                "Apa yang menunggu di seberang?",
                "Dua ruang penuh penjaga. Jalannya ke timur. Periksa zirahmu di tempat tempa sebelum berangkat.");
            case 16:return A(n,"Lorong Tanpa Fajar memanjang ke utara. Ada barisan kedua setelah jembatan.",
                "Masih ada waktu untuk mengambil barang yang jatuh?",
                "Ada. Periksa lantai sebelum keluar. Jangan tinggalkan persediaan yang akan kau perlukan nanti.");
            case 17:return A(n,"Ada tiga segel lagi. Aku menandai jalan ke menara barat.",
                "Ada yang menunggu di ruang pertama?",
                "Orc dan kelelawar. Tunggu mereka selesai menyerang sebelum mendekat.");
            case 18:return A(n,"Ini benteng terakhir sebelum Malgrath. Aku menghitung sepuluh penjaga.",
                "Kalau semua maju bersamaan, jalanku tertutup.",
                "Pancing yang terdekat. Setelah segelnya terbuka, ambil jalur timur.");
            case 19:return A(n,"Aku sudah memeriksa palu Malgrath dari jauh. Gagangnya lebih panjang daripada tinggiku.",
                "Akan kuingat itu setiap kali dia mengangkat tangan.",
                "Kalau tanah membentuk tanda silang, bergeraklah serong. Pulanglah bersama ketiga nagamu.");
            case 20:return A(n,"Untuk pertama kalinya, aku menutup gerbang karena hari sudah malam.",
                "Besok kita ke mana?",
                "Besok kita sarapan dulu. Setelah itu, pilih saja jalur latihanmu. Aku akan menunggu di sini.");
            default:return A(n,"Api unggun masih menyala.","Masih ada jalan yang harus kutempuh.","Aku akan menjaga Camp sampai kau pulang.");
        }
    }
    static KeeperLines Elements(int n)
    {
        switch(n)
        {
            case -4:return E(n,"Boleh kupinjam kantong kainmu sebentar? Aku ingin melapisinya dengan wol.",
                "Untuk membawa pecahan besi?",
                "Untuk berjaga-jaga. Kalau kau menemukan telur yang hangat, jangan sampai cangkangnya membentur logam.");
            case -3:return E(n,"Pelankan langkahmu. Dia sedang mendengarkan detak jantungmu.",
                "Namanya Ignis. Lihat, dia gemetar lagi.",
                "Dekati alas biru di sebelahku. Ketuk Letakkan Ignis atau tekan F di sana. Aku akan menjaga suhunya.");
            case -2:return E(n,"Lihat ujung ekornya. Setiap tarikan napas membuat apinya sedikit lebih terang.",
                "Berapa lama sampai aku bisa membawanya pergi?",
                "Sekitar satu menit sejak kau meletakkannya. Tunggu sampai hitung mundur selesai.");
            case -1:return E(n,"Ignis sudah bangun. Tadi dia mencoba memanggang ujung selendangku.",
                "Maaf! Bagaimana caranya mengarahkan api itu?",
                "Hadap ke obor, lalu tekan E atau ketuk IGNIS. Beri dia waktu untuk menarik napas sebelum mencoba lagi.");
            case 1:return E(n,"Ignis sudah mengenali langkahmu.","Dia terus menoleh ke belakang.","Dia sedang mengawasimu. Jaga juga kesehatannya.");
            case 2:return E(n,"Coba berdiri dekat obor saat memanggil Ignis.","Haruskah aku menghadap ke apinya?","Ya. Arahkan napas apinya ke mangkuk batu.");
            case 3:return E(n,"Ada tiga obor di kawah itu.","Bagaimana kalau api Ignis belum siap?","Lihat indikatornya. Tunggu hingga menyala lagi.");
            case 4:return E(n,"Sayap Ignis gemetar sejak tadi.","Apa dia takut pada Ignaroth?","Mungkin. Bawa Potion untuk memulihkan kalian berdua.");
            case 5:return E(n,"Dari mana kau mendapatkan serpihan biru ini? Bagian dalamnya masih dingin.",
                "Aku menemukannya di balik gerbang Ignaroth.",
                "Itu serpihan cangkang. Cari telur di awal wilayah es. Dekati perlahan, seperti saat kau menemukan Ignis.");
            case 6:return E(n,"Glacius dan Ignis bergantian menghangatkan dan mendinginkan mangkuk airku.",
                "Bagaimana kupanggil salah satu tanpa membuat mereka berebut?",
                "Gunakan Tab atau GANTI. Setelah berhasil, tunggu angka di tombol habis. Di PC, 1 memilih Ignis dan 2 memilih Glacius.");
            case 7:return E(n,"Coba perhatikan embun di sayap Glacius. Dia siap.",
                "Haruskah kubekukan air sekarang?",
                "Nyalakan obor dengan Ignis dulu. Setelah itu pilih Glacius dan arahkan Frost Wave ke air.");
            case 8:return E(n,"Hari ini Glacius boleh maju dulu.",
                "Bagaimana kalau dia melambatkan musuh tepat sebelum aku menyerang?",
                "Bagus. Embusannya memperlambat mereka sebentar. Setelah aman, bekukan air dulu, lalu panggil Ignis untuk obor.");
            case 9:return E(n,"Getaran kristal Cryomor bisa mencapai sayap nagamu.",
                "Kalau salah satu dari mereka kelelahan?",
                "Panggil yang lain. Naga yang tumbang akan pulih sendiri. Gunakan potion selagi kalian masih bisa bertarung.");
            case 10:return E(n,"Lihat, rambutku berdiri setiap kali kubuka gulungan ini.",
                "Ada gambar telur emas di dalamnya.",
                "Itu tanda Voltra. Saat dia menetas, arahkan petirnya ke inti emas di ruang berikutnya.");
            case 11:return E(n,"Voltra sudah mengenali suaramu. Sekarang ajari dia menunggu.",
                "Menunggu sampai sasarannya tepat di tengah lingkaran?",
                "Ya. Tahan E dan gerakkan mouse, atau geser jari dari tombol VOLTRA. Lepaskan saat lingkarannya tepat.");
            case 12:case 13:return E(n,"Tiga ukiran ini membentuk satu kalimat.",
                "Mangkuk, ombak, lalu bintang?",
                "Ignis menyalakan obor. Glacius membekukan air. Terakhir, Voltra mengisi inti di menara "+(n==12?"timur.":"barat."));
            case 14:return E(n,"Sayap Voltra ikut bergetar saat Voltazar memanggil petir.",
                "Aku tak ingin dia tersambar.",
                "Awasi lingkaran emas di lantai. Gunakan potion untuk memulihkan dirimu dan naga yang sedang aktif.");
            case 15:case 16:return E(n,"Ketiganya sudah tumbuh begitu berbeda. Masih ingat saat Ignis muat di kantongmu?",
                "Sekarang aku harus bergantian melatih mereka.",
                n==15?"Hanya naga aktif yang menerima EXP. Pilih teman bertarungmu sebelum memasuki Abyss.":"Periksa tahap evolusi di inkubator. Pergantian naga juga mengubah statistik yang ditampilkan.");
            case 17:return E(n,"Dengar suara di dalam batu itu. Ada tiga nada.",
                "Sama seperti tiga segel menara?",
                "Benar. Pakai api, lalu es. Di ruang terakhir, tahan skill Voltra dan bidik inti sampai lingkarannya terkunci.");
            case 18:return E(n,"Aku menggambar jalur terakhir di punggung tanganmu. Masih terlihat?",
                "Api, es, lalu petir. Panah terakhirnya menghadap timur.",
                "Benar. Tunggu sampai lantai es terbentuk. Seberangi jembatan, lalu bidik inti dengan Voltra.");
            case 19:return E(n,"Masing-masing naga menitipkan sesuatu untuk perjalananmu.",
                "Sisik merah, biru, dan emas. Akan kusimpan baik-baik.",
                "Saat dua cincin muncul, bagian tengahnya aman. Percayalah pada mereka, seperti mereka percaya padamu.");
            case 20:return E(n,"Kau ingat kantong wol yang kuberikan dulu?",
                "Masih kusimpan. Kenapa?",
                "Ignis tidur di atasnya. Glacius dan Voltra bergantian menjaganya. Kurasa mereka sudah benar-benar pulang.");
            default:return E(n,"Apa kabar teman kecilmu?","Dia sedang belajar.","Beri dia waktu. Naga pun perlu beristirahat.");
        }
    }

    public static KeeperLines Boss(int level,bool won)
    {
        string a,e,k;
        switch(level)
        {
            case 5:
                a=won?"Ignaroth tumbang. Lihat bahumu, Keeper. Sejak kapan abu di sini berwarna putih?":"Ignaroth sedang mengangkat lengannya. Perhatikan tanah di bawah kakimu.";
                e=won?"Itu salju, Arven. Ada serpihan cangkang di dalamnya. Masih terasa dingin, bahkan di dekat Ignis.":"Jaga Ignis dari semburan lava. Bergeraklah keluar dari lingkaran.";
                k=won?"Kalau ada telur lain di balik gerbang ini, aku ingin menemukannya. Ayo pulang dulu, Ignis.":"Ignis, kita tunggu sampai dia selesai menghantam tanah."; break;
            case 10:
                a=won?"Cryomor sudah jatuh. Ada tangga di bawah lapisan es itu. Ujungnya menembus awan.":"Cryomor sudah tahu kau datang. Lihat garis biru di lantai.";
                e=won?"Dengar. Setiap guntur berhenti, ada tiga ketukan kecil yang menjawab.":"Kristal akan menembus retakan itu. Segera pindah sebelum esnya pecah.";
                k=won?"Dulu Ignis juga mengetuk cangkangnya seperti itu. Besok kita naik ke reruntuhan.":"Baik. Kita bergerak begitu retakannya muncul."; break;
            case 15:
                a=won?"Voltazar tumbang. Aku bisa mendengar langkah di bawah menara. Berat sekali.":"Itu Voltazar. Saat garis merah muncul, lompat ke samping dengan dodge.";
                e=won?"Lambang mata itu milik Malgrath. Ketiga naga merasakannya, bahkan sebelum gerbang terbuka.":"Jauhi lingkaran emasnya. Semakin lemah dia, semakin rapat petirnya.";
                k=won?"Dulu aku masuk sendirian untuk mencari besi. Sekarang kami berempat. Kita bersiap di Camp, lalu turun bersama.":"Aku melihat jalurnya. Tunggu aba-abaku!"; break;
            case 20:
                a=won?"Aku bisa melihat fajar dari balik gerbang. Malgrath sudah jatuh.":"Malgrath menunggu. Kalau tanah terbelah membentuk silang, cari celah di antara garisnya.";
                e=won?"Panggil mereka semua. Tak ada lagi yang perlu berjaga sendirian.":"Saat dua cincin menyala, cari titik aman di tengah atau di luar keduanya.";
                k=won?"Ignis, Glacius, Voltra. Ayo pulang.":"Kita sudah sampai sejauh ini bersama. Kita selesaikan bersama."; break;
            default:throw new System.ArgumentOutOfRangeException(nameof(level));
        }
        var result=new KeeperLines((won?"won.":"intro.")+level,Voice.Arven,a,e,k);
        result.Speakers[1]=Voice.Elara;
        result.Speakers[2]=Voice.Keeper;
        return result;
    }
}
