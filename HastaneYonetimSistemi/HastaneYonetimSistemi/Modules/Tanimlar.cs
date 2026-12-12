using System;
using System.Data;
using System.Globalization;
using System.Linq;
using HastaneYonetimSistemi.Helpers;
using Npgsql;

namespace HastaneYonetimSistemi.Modules
{
    // 5 Tanım Ekranının Tamamı (Doktor Nöbetleri, Poliklinikler, Doktorlar, İlaçlar, Fiyat Tarifesi)
    // Canlı PostgreSQL (DbHelper) ile çalışır.
    public static class Tanimlar
    {
        // PostgreSQL'den aktif poliklinik adlarını canlı çeker
        public static string[] AktifPoliklinikleriGetir()
        {
            var dt = DbHelper.SorguCalistir("SELECT poliklinik_adi FROM poliklinikler WHERE aktif_mi = TRUE ORDER BY poliklinik_adi;");
            return dt.Rows.Cast<DataRow>().Select(r => r["poliklinik_adi"].ToString()!).ToArray();
        }

        // PostgreSQL'den doktor adlarını canlı çeker
        public static string[] DoktorlariGetir()
        {
            var dt = DbHelper.SorguCalistir(@"
                SELECT (d.unvan || ' ' || k.ad || ' ' || k.soyad) AS doktor_ad
                FROM doktorlar d
                JOIN kisiler k ON d.doktor_id = k.kisi_id
                ORDER BY k.ad, k.soyad;");
            return dt.Rows.Cast<DataRow>().Select(r => r["doktor_ad"].ToString()!).ToArray();
        }

        // =====================================================================
        // 1. DOKTOR NÖBETLERİ (doktor_nobetleri)
        // =====================================================================
        public static UcTanimEkrani Nobet() => new UcTanimEkrani("DOKTOR NÖBETLERİ",
            new[] {
                new AlanTanimi { Ad = "Doktor", SecenekYukleyici = DoktorlariGetir },
                new AlanTanimi { Ad = "Nöbet Tarihi", Tarih = true },
                new AlanTanimi { Ad = "Başlangıç Saati", Secenekler = new[] { "08:00", "16:00", "00:00" } },
                new AlanTanimi { Ad = "Bitiş Saati", Secenekler = new[] { "16:00", "00:00", "08:00" } },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT n.nobet_id AS ""ID"",
                       (d.unvan || ' ' || k.ad || ' ' || k.soyad) AS ""Doktor"",
                       TO_CHAR(n.nobet_tarihi, 'YYYY-MM-DD') AS ""Nöbet Tarihi"",
                       TO_CHAR(n.baslangic_saati, 'HH24:MI') AS ""Başlangıç Saati"",
                       TO_CHAR(n.bitis_saati, 'HH24:MI') AS ""Bitiş Saati""
                FROM doktor_nobetleri n
                JOIN doktorlar d ON n.personel_id = d.doktor_id
                JOIN kisiler k ON d.doktor_id = k.kisi_id
                ORDER BY n.nobet_tarihi DESC, n.baslangic_saati;"),
            dbEkle: d =>
            {
                int pId = Convert.ToInt32(DbHelper.TekDegerAl(
                    "SELECT d.doktor_id FROM doktorlar d JOIN kisiler k ON d.doktor_id = k.kisi_id WHERE (d.unvan || ' ' || k.ad || ' ' || k.soyad) = @ad;",
                    new NpgsqlParameter("@ad", d[0])));
                DbHelper.KomutCalistir(
                    "INSERT INTO doktor_nobetleri (personel_id, nobet_tarihi, baslangic_saati, bitis_saati) VALUES (@pId, @tarih, @bas, @bit);",
                    new NpgsqlParameter("@pId", pId),
                    new NpgsqlParameter("@tarih", DateTime.Parse(d[1]).Date),
                    new NpgsqlParameter("@bas", TimeSpan.Parse(d[2])),
                    new NpgsqlParameter("@bit", TimeSpan.Parse(d[3])));
            },
            dbGuncelle: (id, d) =>
            {
                int pId = Convert.ToInt32(DbHelper.TekDegerAl(
                    "SELECT d.doktor_id FROM doktorlar d JOIN kisiler k ON d.doktor_id = k.kisi_id WHERE (d.unvan || ' ' || k.ad || ' ' || k.soyad) = @ad;",
                    new NpgsqlParameter("@ad", d[0])));
                DbHelper.KomutCalistir(
                    "UPDATE doktor_nobetleri SET personel_id=@pId, nobet_tarihi=@tarih, baslangic_saati=@bas, bitis_saati=@bit WHERE nobet_id=@id;",
                    new NpgsqlParameter("@pId", pId),
                    new NpgsqlParameter("@tarih", DateTime.Parse(d[1]).Date),
                    new NpgsqlParameter("@bas", TimeSpan.Parse(d[2])),
                    new NpgsqlParameter("@bit", TimeSpan.Parse(d[3])),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM doktor_nobetleri WHERE nobet_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 2. POLİKLİNİK TANIMLARI (poliklinikler)
        // =====================================================================
        public static UcTanimEkrani Poliklinik() => new UcTanimEkrani("POLİKLİNİK TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "Poliklinik Adı" },
                new AlanTanimi { Ad = "Kat", Secenekler = new[] { "Zemin", "1. Kat", "2. Kat", "3. Kat" } },
                new AlanTanimi { Ad = "Aktif mi", Secenekler = new[] { "Evet", "Hayır" } },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT poliklinik_id AS ""ID"", poliklinik_adi AS ""Poliklinik Adı"",
                       kat_bilgisi AS ""Kat"",
                       CASE WHEN aktif_mi THEN 'Evet' ELSE 'Hayır' END AS ""Aktif mi""
                FROM poliklinikler ORDER BY poliklinik_id;"),
            dbEkle: d => DbHelper.KomutCalistir(
                "INSERT INTO poliklinikler (poliklinik_adi, kat_bilgisi, aktif_mi) VALUES (@ad, @kat, @aktif);",
                new NpgsqlParameter("@ad", d[0]),
                new NpgsqlParameter("@kat", d[1]),
                new NpgsqlParameter("@aktif", d[2] == "Evet")),
            dbGuncelle: (id, d) => DbHelper.KomutCalistir(
                "UPDATE poliklinikler SET poliklinik_adi=@ad, kat_bilgisi=@kat, aktif_mi=@aktif WHERE poliklinik_id=@id;",
                new NpgsqlParameter("@ad", d[0]),
                new NpgsqlParameter("@kat", d[1]),
                new NpgsqlParameter("@aktif", d[2] == "Evet"),
                new NpgsqlParameter("@id", id)),
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM poliklinikler WHERE poliklinik_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 3. DOKTOR TANIMLARI (kisiler + personeller + doktorlar)
        // =====================================================================
        public static UcTanimEkrani Doktor() => new UcTanimEkrani("DOKTOR TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "TC Kimlik", SadeceRakam = true, MaxUzunluk = 11, TamUzunluk = 11 },
                new AlanTanimi { Ad = "Ad", SadeceHarf = true },
                new AlanTanimi { Ad = "Soyad", SadeceHarf = true },
                new AlanTanimi { Ad = "Unvan", Secenekler = new[] { "Prof. Dr.", "Doç. Dr.", "Uzm. Dr.", "Dr." } },
                new AlanTanimi { Ad = "Poliklinik", SecenekYukleyici = AktifPoliklinikleriGetir },
                new AlanTanimi { Ad = "Sicil No", SadeceRakam = true },
                new AlanTanimi { Ad = "Diploma No", SadeceRakam = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT d.doktor_id AS ""ID"", k.tc_kimlik AS ""TC Kimlik"",
                       k.ad AS ""Ad"", k.soyad AS ""Soyad"", d.unvan AS ""Unvan"",
                       COALESCE(pk.poliklinik_adi, '') AS ""Poliklinik"",
                       p.sicil_no AS ""Sicil No"", d.diploma_no AS ""Diploma No""
                FROM doktorlar d
                JOIN personeller p ON d.doktor_id = p.personel_id
                JOIN kisiler k ON p.personel_id = k.kisi_id
                LEFT JOIN poliklinikler pk ON d.poliklinik_id = pk.poliklinik_id
                ORDER BY d.doktor_id;"),
            dbEkle: d =>
            {
                object? pIdObj = DbHelper.TekDegerAl("SELECT poliklinik_id FROM poliklinikler WHERE poliklinik_adi = @ad;",
                    new NpgsqlParameter("@ad", d[4]));
                object pIdVal = pIdObj ?? DBNull.Value;

                int yeniKisiId = Convert.ToInt32(DbHelper.TekDegerAl(
                    "INSERT INTO kisiler (tc_kimlik, ad, soyad) VALUES (@tc, @ad, @soyad) RETURNING kisi_id;",
                    new NpgsqlParameter("@tc", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@soyad", d[2])));

                DbHelper.KomutCalistir(
                    "INSERT INTO personeller (personel_id, sicil_no, ise_giris_tarihi, personel_tipi, maas) VALUES (@id, @sicil, CURRENT_DATE, 'Doktor', 95000);",
                    new NpgsqlParameter("@id", yeniKisiId),
                    new NpgsqlParameter("@sicil", d[5]));

                DbHelper.KomutCalistir(
                    "INSERT INTO doktorlar (doktor_id, poliklinik_id, unvan, diploma_no) VALUES (@id, @pId, @unvan, @diploma);",
                    new NpgsqlParameter("@id", yeniKisiId),
                    new NpgsqlParameter("@pId", pIdVal),
                    new NpgsqlParameter("@unvan", d[3]),
                    new NpgsqlParameter("@diploma", d[6]));
            },
            dbGuncelle: (id, d) =>
            {
                object? pIdObj = DbHelper.TekDegerAl("SELECT poliklinik_id FROM poliklinikler WHERE poliklinik_adi = @ad;",
                    new NpgsqlParameter("@ad", d[4]));
                object pIdVal = pIdObj ?? DBNull.Value;

                DbHelper.KomutCalistir(
                    "UPDATE kisiler SET tc_kimlik=@tc, ad=@ad, soyad=@soyad WHERE kisi_id=@id;",
                    new NpgsqlParameter("@tc", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@soyad", d[2]),
                    new NpgsqlParameter("@id", id));

                DbHelper.KomutCalistir(
                    "UPDATE personeller SET sicil_no=@sicil WHERE personel_id=@id;",
                    new NpgsqlParameter("@sicil", d[5]),
                    new NpgsqlParameter("@id", id));

                DbHelper.KomutCalistir(
                    "UPDATE doktorlar SET poliklinik_id=@pId, unvan=@unvan, diploma_no=@diploma WHERE doktor_id=@id;",
                    new NpgsqlParameter("@pId", pIdVal),
                    new NpgsqlParameter("@unvan", d[3]),
                    new NpgsqlParameter("@diploma", d[6]),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM kisiler WHERE kisi_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 4. İLAÇ TANIMLARI (ilaclar)
        // =====================================================================
        public static UcTanimEkrani Ilac() => new UcTanimEkrani("İLAÇ TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "İlaç Adı" },
                new AlanTanimi { Ad = "Barkod", SadeceRakam = true, MaxUzunluk = 20 },
                new AlanTanimi { Ad = "Etken Madde" },
                new AlanTanimi { Ad = "Kullanım Şekli" },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT ilac_id AS ""ID"", ilac_adi AS ""İlaç Adı"",
                       COALESCE(barkod, '') AS ""Barkod"",
                       COALESCE(etken_madde, '') AS ""Etken Madde"",
                       COALESCE(kullanim_sekli, '') AS ""Kullanım Şekli""
                FROM ilaclar ORDER BY ilac_adi;"),
            dbEkle: d => DbHelper.KomutCalistir(
                "INSERT INTO ilaclar (ilac_adi, barkod, etken_madde, kullanim_sekli) VALUES (@ad, @barkod, @etken, @kullanim);",
                new NpgsqlParameter("@ad", d[0]),
                new NpgsqlParameter("@barkod", d[1]),
                new NpgsqlParameter("@etken", d[2]),
                new NpgsqlParameter("@kullanim", d[3])),
            dbGuncelle: (id, d) => DbHelper.KomutCalistir(
                "UPDATE ilaclar SET ilac_adi=@ad, barkod=@barkod, etken_madde=@etken, kullanim_sekli=@kullanim WHERE ilac_id=@id;",
                new NpgsqlParameter("@ad", d[0]),
                new NpgsqlParameter("@barkod", d[1]),
                new NpgsqlParameter("@etken", d[2]),
                new NpgsqlParameter("@kullanim", d[3]),
                new NpgsqlParameter("@id", id)),
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM ilaclar WHERE ilac_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 5. HİZMET & FİYAT TARİFESİ (hizmet_tarifeleri)
        // =====================================================================
        public static UcTanimEkrani FiyatTarifesi() => new UcTanimEkrani("HİZMET & FİYAT TARİFESİ",
            new[] {
                new AlanTanimi { Ad = "Kategori", Secenekler = new[] { "Muayene", "Tahlil / Görüntüleme", "Oda (Günlük)", "İlaç (Kutu)" } },
                new AlanTanimi { Ad = "Hizmet / Ürün Adı" },
                new AlanTanimi { Ad = "Birim Fiyat (₺)", SadeceOndalik = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT tarife_id AS ""ID"", kategori AS ""Kategori"",
                       hizmet_adi AS ""Hizmet / Ürün Adı"",
                       birim_fiyat AS ""Birim Fiyat (₺)""
                FROM hizmet_tarifeleri ORDER BY kategori, hizmet_adi;"),
            dbEkle: d =>
            {
                decimal fiyat = decimal.TryParse(d[2].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var f) ? f : 0m;
                DbHelper.KomutCalistir(
                    "INSERT INTO hizmet_tarifeleri (kategori, hizmet_adi, birim_fiyat) VALUES (@kat, @ad, @fiyat);",
                    new NpgsqlParameter("@kat", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@fiyat", fiyat));
            },
            dbGuncelle: (id, d) =>
            {
                decimal fiyat = decimal.TryParse(d[2].Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var f) ? f : 0m;
                DbHelper.KomutCalistir(
                    "UPDATE hizmet_tarifeleri SET kategori=@kat, hizmet_adi=@ad, birim_fiyat=@fiyat WHERE tarife_id=@id;",
                    new NpgsqlParameter("@kat", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@fiyat", fiyat),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM hizmet_tarifeleri WHERE tarife_id=@id;", new NpgsqlParameter("@id", id)));
    }
}
