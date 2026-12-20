using UnityEngine;

// The save is the authority. No separate story counter or new save schema.
public static class ChapterStory
{
    public static bool HasScene(int level) => level==5 || level==10 || level==15;
    public static int Count(int completed) => Mathf.Clamp(completed/5,0,3);
    public static int Page(int completed,int selected)
    {
        int pages=Count(completed);
        return pages==0 ? 0 : 5*(selected<1 || selected>pages ? pages : selected);
    }
    public static string Next(int boss)
    {
        switch(boss)
        {
            case 5:return "THE FROZEN DEPTHS";
            case 10:return "THE STORMBOUND RUINS";
            case 15:return "THE FINAL ABYSS";
            default:return "";
        }
    }
    public static string Clue(int boss)
    {
        switch(boss)
        {
            case 5:return "Di balik gerbang yang membara, butir salju pertama jatuh.";
            case 10:return "Es terbelah. Dari menara di atas sana, guntur menjawab.";
            case 15:return "Saat kilat terakhir padam, sebuah mata terbuka di kedalaman.";
            default:return "";
        }
    }
    public static string Goal(int completed)
    {
        switch(completed)
        {
            case 1:return "Bersihkan dua ruangan di Lorong Basalt.";
            case 2:return "Nyalakan dua obor bersama Ignis.";
            case 3:return "Cari tiga obor di Ambang Kawah.";
            case 4:return "Hadapi Ignaroth di arena api.";
            case 5:return "Cari sumber hawa dingin di ruang pertama.";
            case 6:return "Bersihkan dua ruangan di timur.";
            case 7:return "Nyalakan obor, lalu bekukan air.";
            case 8:return "Bekukan air sebelum menyalakan obor.";
            case 9:return "Hadapi Cryomor di takhta es.";
            case 10:return "Ikuti suara guntur dan cari telur emas.";
            case 11:return "Bersihkan kedua ruang di Galeri Guntur.";
            case 12:return "Buka tiga segel menuju menara timur.";
            case 13:return "Seberangi jembatan barat menuju inti.";
            case 14:return "Bertahanlah dari terjangan Voltazar.";
            case 15:return "Telusuri dua ruang menuju timur.";
            case 16:return "Tembus pertahanan di lorong utara.";
            case 17:return "Buka tiga segel menuju barat.";
            case 18:return "Buka jalan timur menuju Malgrath.";
            case 19:return "Hadapi Malgrath bersama naga pilihanmu.";
            case 20:return "Petualangan selesai. Latihan tersedia di gerbang.";
            default:return "";
        }
    }
}
