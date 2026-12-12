using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;
using Npgsql;

namespace HastaneYonetimSistemi.Modules
{
    // Tüm Tanım Ekranları — 17 tablonun tüm referans/tanım sütunlarını (tarife_id dahil) canlı PostgreSQL ile yönetir.
    public static class Tanimlar
    {
        public static string[] AktifPoliklinikleriGetir()
        {
            var dt = DbHelper.SorguCalistir("SELECT poliklinik_adi FROM poliklinikler WHERE aktif_mi = TRUE ORDER BY poliklinik_adi;");
            return dt.Rows.Cast<DataRow>().Select(r => r["poliklinik_adi"].ToString()!).ToArray();
        }

        public static string[] DoktorlariGetir()
        {
            var dt = DbHelper.SorguCalistir(@"
                SELECT (d.unvan || ' ' || k.ad || ' ' || k.soyad) AS doktor_ad
                FROM doktorlar d
                JOIN kisiler k ON d.doktor_id = k.kisi_id
                ORDER BY k.ad, k.soyad;");
            return dt.Rows.Cast<DataRow>().Select(r => r["doktor_ad"].ToString()!).ToArray();
        }

        public static string[] OdalariGetir()
        {
            var dt = DbHelper.SorguCalistir("SELECT oda_numarasi FROM odalar ORDER BY oda_numarasi;");
            return dt.Rows.Cast<DataRow>().Select(r => r["oda_numarasi"].ToString()!).ToArray();
        }

        private static decimal FiyatCoz(string metin, decimal varsayilan = 0m)
        {
            return decimal.TryParse(metin.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : varsayilan;
        }

        // Yeni poliklinik, ilaç veya oda eklendiğinde/güncellendiğinde hizmet_tarifeleri tablosunda
        // uygun tarife yoksa otomatik oluşturur, varsa fiyatını günceller ve tarife_id döndürür.
        private static int TarifeSenkronla(string kategori, string hizmetAdi, decimal fiyat, int? mevcutTarifeId = null, string? paylasimTablosu = null)
        {
            string temizAd = hizmetAdi.Trim();

            // Sadece bu kayda özel mevcut bir tarife varsa doğrudan onun adını ve fiyatını güncelle
            if (mevcutTarifeId.HasValue && !string.IsNullOrEmpty(paylasimTablosu))
            {
                int kullananSayisi = Convert.ToInt32(DbHelper.TekDegerAl(
                    $"SELECT COUNT(*) FROM {paylasimTablosu} WHERE tarife_id = @tId;",
                    new NpgsqlParameter("@tId", mevcutTarifeId.Value)));
                if (kullananSayisi <= 1)
                {
                    DbHelper.KomutCalistir(
                        "UPDATE hizmet_tarifeleri SET hizmet_adi = @ad, birim_fiyat = @fiyat WHERE tarife_id = @tId;",
                        new NpgsqlParameter("@ad", temizAd),
                        new NpgsqlParameter("@fiyat", fiyat),
                        new NpgsqlParameter("@tId", mevcutTarifeId.Value));
                    return mevcutTarifeId.Value;
                }
            }

            object? bulunan = DbHelper.TekDegerAl(
                "SELECT tarife_id FROM hizmet_tarifeleri WHERE kategori = @kat AND LOWER(hizmet_adi) = LOWER(@ad) LIMIT 1;",
                new NpgsqlParameter("@kat", kategori),
                new NpgsqlParameter("@ad", temizAd));

            if (bulunan != null && bulunan != DBNull.Value)
            {
                int tId = Convert.ToInt32(bulunan);
                DbHelper.KomutCalistir(
                    "UPDATE hizmet_tarifeleri SET birim_fiyat = @fiyat WHERE tarife_id = @tId;",
                    new NpgsqlParameter("@fiyat", fiyat),
                    new NpgsqlParameter("@tId", tId));
                return tId;
            }

            return Convert.ToInt32(DbHelper.TekDegerAl(
                "INSERT INTO hizmet_tarifeleri (kategori, hizmet_adi, birim_fiyat) VALUES (@kat, @ad, @fiyat) RETURNING tarife_id;",
                new NpgsqlParameter("@kat", kategori),
                new NpgsqlParameter("@ad", temizAd),
                new NpgsqlParameter("@fiyat", fiyat)));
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
                       (COALESCE(d.unvan || ' ', '') || k.ad || ' ' || k.soyad) AS ""Doktor"",
                       TO_CHAR(n.nobet_tarihi, 'YYYY-MM-DD') AS ""Nöbet Tarihi"",
                       TO_CHAR(n.baslangic_saati, 'HH24:MI') AS ""Başlangıç Saati"",
                       TO_CHAR(n.bitis_saati, 'HH24:MI') AS ""Bitiş Saati""
                FROM doktor_nobetleri n
                JOIN personeller p ON n.personel_id = p.personel_id
                JOIN kisiler k ON p.personel_id = k.kisi_id
                LEFT JOIN doktorlar d ON p.personel_id = d.doktor_id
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
        // 2. POLİKLİNİK TANIMLARI (poliklinikler + hizmet_tarifeleri otomatik senkron)
        // Yeni poliklinik eklendiğinde (ör: Üroloji, Kadın Doğum) girilen Muayene Ücreti ile
        // hizmet_tarifeleri tablosunda otomatik "<Poliklinik Adı> Muayenesi" tarifesi açılır ve tarife_id bağlanır!
        // =====================================================================
        public static UcTanimEkrani Poliklinik() => new UcTanimEkrani("POLİKLİNİK TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "Poliklinik Adı" },
                new AlanTanimi { Ad = "Kat", Secenekler = new[] { "Zemin", "1. Kat", "2. Kat", "3. Kat" } },
                new AlanTanimi { Ad = "Aktif mi", Secenekler = new[] { "Evet", "Hayır" } },
                new AlanTanimi { Ad = "Muayene Ücreti (₺)", SadeceOndalik = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT p.poliklinik_id AS ""ID"", p.poliklinik_adi AS ""Poliklinik Adı"",
                       p.kat_bilgisi AS ""Kat"",
                       CASE WHEN p.aktif_mi THEN 'Evet' ELSE 'Hayır' END AS ""Aktif mi"",
                       COALESCE(ht.birim_fiyat, 500.00) AS ""Muayene Ücreti (₺)""
                FROM poliklinikler p
                LEFT JOIN hizmet_tarifeleri ht ON p.tarife_id = ht.tarife_id
                ORDER BY p.poliklinik_id;"),
            dbEkle: d =>
            {
                decimal ucret = FiyatCoz(d[3], 500m);
                int tarifeId = TarifeSenkronla("Muayene", $"{d[0].Trim()} Muayenesi", ucret);
                DbHelper.KomutCalistir(
                    "INSERT INTO poliklinikler (poliklinik_adi, kat_bilgisi, aktif_mi, tarife_id) VALUES (@ad, @kat, @aktif, @tId);",
                    new NpgsqlParameter("@ad", d[0].Trim()),
                    new NpgsqlParameter("@kat", d[1]),
                    new NpgsqlParameter("@aktif", d[2] == "Evet"),
                    new NpgsqlParameter("@tId", tarifeId));

                MessageBox.Show(
                    $"'{d[0].Trim()}' polikliniği ve muayene tarifesi (₺{ucret:N2}) oluşturuldu!\n\n" +
                    "Bu polikliniğe randevu alınabilmesi için şimdi 'Doktorlar' sekmesinden en az bir doktor atamanız gerekmektedir.",
                    "Doktor Ataması Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Information);
            },
            dbGuncelle: (id, d) =>
            {
                decimal ucret = FiyatCoz(d[3], 500m);
                object? eskiTarifeObj = DbHelper.TekDegerAl("SELECT tarife_id FROM poliklinikler WHERE poliklinik_id = @id;",
                    new NpgsqlParameter("@id", id));
                int? eskiTarifeId = (eskiTarifeObj == null || eskiTarifeObj == DBNull.Value) ? null : Convert.ToInt32(eskiTarifeObj);
                int tarifeId = TarifeSenkronla("Muayene", $"{d[0].Trim()} Muayenesi", ucret, eskiTarifeId, "poliklinikler");

                DbHelper.KomutCalistir(
                    "UPDATE poliklinikler SET poliklinik_adi=@ad, kat_bilgisi=@kat, aktif_mi=@aktif, tarife_id=@tId WHERE poliklinik_id=@id;",
                    new NpgsqlParameter("@ad", d[0].Trim()),
                    new NpgsqlParameter("@kat", d[1]),
                    new NpgsqlParameter("@aktif", d[2] == "Evet"),
                    new NpgsqlParameter("@tId", tarifeId),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM poliklinikler WHERE poliklinik_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 3. DOKTOR TANIMLARI (kisiler + personeller + doktorlar — doktor eklemenin TEK noktası)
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
                new AlanTanimi { Ad = "Maaş (₺)", SadeceOndalik = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT d.doktor_id AS ""ID"", k.tc_kimlik AS ""TC Kimlik"",
                       k.ad AS ""Ad"", k.soyad AS ""Soyad"", d.unvan AS ""Unvan"",
                       COALESCE(pk.poliklinik_adi, '') AS ""Poliklinik"",
                       p.sicil_no AS ""Sicil No"", COALESCE(d.diploma_no, '') AS ""Diploma No"",
                       COALESCE(p.maas, 95000) AS ""Maaş (₺)""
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
                decimal maas = FiyatCoz(d[7], 95000m);

                // Eğer daha önce Personeller sekmesinden eksik (doktorlar satırı olmadan) kaydedilmiş bir personel varsa otomatik tamamla
                object? mevcutKisiObj = DbHelper.TekDegerAl(
                    @"SELECT k.kisi_id FROM kisiler k
                      WHERE k.tc_kimlik = @tc
                        AND NOT EXISTS (SELECT 1 FROM doktorlar dk WHERE dk.doktor_id = k.kisi_id)
                        AND NOT EXISTS (SELECT 1 FROM hastalar h WHERE h.hasta_id = k.kisi_id);",
                    new NpgsqlParameter("@tc", d[0]));

                int kisiId;
                if (mevcutKisiObj != null && mevcutKisiObj != DBNull.Value)
                {
                    kisiId = Convert.ToInt32(mevcutKisiObj);
                    DbHelper.KomutCalistir(
                        "UPDATE kisiler SET ad=@ad, soyad=@soyad WHERE kisi_id=@id;",
                        new NpgsqlParameter("@ad", d[1]),
                        new NpgsqlParameter("@soyad", d[2]),
                        new NpgsqlParameter("@id", kisiId));

                    DbHelper.KomutCalistir(
                        @"INSERT INTO personeller (personel_id, sicil_no, ise_giris_tarihi, personel_tipi, maas)
                          VALUES (@id, @sicil, CURRENT_DATE, 'Doktor', @maas)
                          ON CONFLICT (personel_id) DO UPDATE
                          SET sicil_no = EXCLUDED.sicil_no, personel_tipi = 'Doktor', maas = EXCLUDED.maas;",
                        new NpgsqlParameter("@id", kisiId),
                        new NpgsqlParameter("@sicil", d[5]),
                        new NpgsqlParameter("@maas", maas));
                }
                else
                {
                    kisiId = Convert.ToInt32(DbHelper.TekDegerAl(
                        "INSERT INTO kisiler (tc_kimlik, ad, soyad) VALUES (@tc, @ad, @soyad) RETURNING kisi_id;",
                        new NpgsqlParameter("@tc", d[0]),
                        new NpgsqlParameter("@ad", d[1]),
                        new NpgsqlParameter("@soyad", d[2])));

                    DbHelper.KomutCalistir(
                        "INSERT INTO personeller (personel_id, sicil_no, ise_giris_tarihi, personel_tipi, maas) VALUES (@id, @sicil, CURRENT_DATE, 'Doktor', @maas);",
                        new NpgsqlParameter("@id", kisiId),
                        new NpgsqlParameter("@sicil", d[5]),
                        new NpgsqlParameter("@maas", maas));
                }

                DbHelper.KomutCalistir(
                    "INSERT INTO doktorlar (doktor_id, poliklinik_id, unvan, diploma_no) VALUES (@id, @pId, @unvan, @diploma);",
                    new NpgsqlParameter("@id", kisiId),
                    new NpgsqlParameter("@pId", pIdVal),
                    new NpgsqlParameter("@unvan", d[3]),
                    new NpgsqlParameter("@diploma", d[6]));
            },
            dbGuncelle: (id, d) =>
            {
                object? pIdObj = DbHelper.TekDegerAl("SELECT poliklinik_id FROM poliklinikler WHERE poliklinik_adi = @ad;",
                    new NpgsqlParameter("@ad", d[4]));
                object pIdVal = pIdObj ?? DBNull.Value;
                decimal maas = FiyatCoz(d[7], 95000m);

                DbHelper.KomutCalistir(
                    "UPDATE kisiler SET tc_kimlik=@tc, ad=@ad, soyad=@soyad WHERE kisi_id=@id;",
                    new NpgsqlParameter("@tc", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@soyad", d[2]),
                    new NpgsqlParameter("@id", id));

                DbHelper.KomutCalistir(
                    "UPDATE personeller SET sicil_no=@sicil, maas=@maas WHERE personel_id=@id;",
                    new NpgsqlParameter("@sicil", d[5]),
                    new NpgsqlParameter("@maas", maas),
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
        // 4. DİĞER PERSONEL TANIMLARI (Doktor dışındaki Hemşire, Sekreter, Teknisyen, İdari kadro)
        // Doktorlar yalnızca "Doktorlar" sekmesinden kaydedilir; çift kayıt karışıklığı tamamen önlendi.
        // =====================================================================
        public static UcTanimEkrani Personel() => new UcTanimEkrani("İDARİ & SAĞLIK PERSONELİ TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "TC Kimlik", SadeceRakam = true, MaxUzunluk = 11, TamUzunluk = 11 },
                new AlanTanimi { Ad = "Ad", SadeceHarf = true },
                new AlanTanimi { Ad = "Soyad", SadeceHarf = true },
                new AlanTanimi { Ad = "Telefon (10 Hane)", SadeceRakam = true, MaxUzunluk = 10, TamUzunluk = 10 },
                new AlanTanimi { Ad = "Sicil No", SadeceRakam = true },
                new AlanTanimi { Ad = "Görev / Kadro", Secenekler = new[] { "Hemşire", "Sekreter", "Teknisyen", "İdari Personel", "Güvenlik / Destek" } },
                new AlanTanimi { Ad = "İşe Giriş Tarihi", Tarih = true },
                new AlanTanimi { Ad = "Maaş (₺)", SadeceOndalik = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT p.personel_id AS ""ID"", k.tc_kimlik AS ""TC Kimlik"",
                       k.ad AS ""Ad"", k.soyad AS ""Soyad"",
                       COALESCE(k.telefon, '') AS ""Telefon (10 Hane)"",
                       p.sicil_no AS ""Sicil No"", p.personel_tipi AS ""Görev / Kadro"",
                       TO_CHAR(p.ise_giris_tarihi, 'YYYY-MM-DD') AS ""İşe Giriş Tarihi"",
                       COALESCE(p.maas, 0) AS ""Maaş (₺)""
                FROM personeller p
                JOIN kisiler k ON p.personel_id = k.kisi_id
                WHERE NOT EXISTS (SELECT 1 FROM doktorlar d WHERE d.doktor_id = p.personel_id)
                ORDER BY p.personel_id;"),
            dbEkle: d =>
            {
                decimal maas = FiyatCoz(d[7], 0m);
                int yeniKisiId = Convert.ToInt32(DbHelper.TekDegerAl(
                    "INSERT INTO kisiler (tc_kimlik, ad, soyad, telefon) VALUES (@tc, @ad, @soyad, @tel) RETURNING kisi_id;",
                    new NpgsqlParameter("@tc", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@soyad", d[2]),
                    new NpgsqlParameter("@tel", d[3])));

                DbHelper.KomutCalistir(
                    "INSERT INTO personeller (personel_id, sicil_no, personel_tipi, ise_giris_tarihi, maas) VALUES (@id, @sicil, @tip, @tarih, @maas);",
                    new NpgsqlParameter("@id", yeniKisiId),
                    new NpgsqlParameter("@sicil", d[4]),
                    new NpgsqlParameter("@tip", d[5]),
                    new NpgsqlParameter("@tarih", DateTime.Parse(d[6]).Date),
                    new NpgsqlParameter("@maas", maas));
            },
            dbGuncelle: (id, d) =>
            {
                decimal maas = FiyatCoz(d[7], 0m);
                DbHelper.KomutCalistir(
                    "UPDATE kisiler SET tc_kimlik=@tc, ad=@ad, soyad=@soyad, telefon=@tel WHERE kisi_id=@id;",
                    new NpgsqlParameter("@tc", d[0]),
                    new NpgsqlParameter("@ad", d[1]),
                    new NpgsqlParameter("@soyad", d[2]),
                    new NpgsqlParameter("@tel", d[3]),
                    new NpgsqlParameter("@id", id));

                DbHelper.KomutCalistir(
                    "UPDATE personeller SET sicil_no=@sicil, personel_tipi=@tip, ise_giris_tarihi=@tarih, maas=@maas WHERE personel_id=@id;",
                    new NpgsqlParameter("@sicil", d[4]),
                    new NpgsqlParameter("@tip", d[5]),
                    new NpgsqlParameter("@tarih", DateTime.Parse(d[6]).Date),
                    new NpgsqlParameter("@maas", maas),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM kisiler WHERE kisi_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 5. İLAÇ TANIMLARI (ilaclar + hizmet_tarifeleri otomatik kutu fiyatı senkron)
        // =====================================================================
        public static UcTanimEkrani Ilac() => new UcTanimEkrani("İLAÇ TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "İlaç Adı" },
                new AlanTanimi { Ad = "Barkod", SadeceRakam = true, MaxUzunluk = 20 },
                new AlanTanimi { Ad = "Etken Madde" },
                new AlanTanimi { Ad = "Kullanım Şekli" },
                new AlanTanimi { Ad = "Kutu Fiyatı (₺)", SadeceOndalik = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT i.ilac_id AS ""ID"", i.ilac_adi AS ""İlaç Adı"",
                       COALESCE(i.barkod, '') AS ""Barkod"",
                       COALESCE(i.etken_madde, '') AS ""Etken Madde"",
                       COALESCE(i.kullanim_sekli, '') AS ""Kullanım Şekli"",
                       COALESCE(ht.birim_fiyat, 100.00) AS ""Kutu Fiyatı (₺)""
                FROM ilaclar i
                LEFT JOIN hizmet_tarifeleri ht ON i.tarife_id = ht.tarife_id
                ORDER BY i.ilac_adi;"),
            dbEkle: d =>
            {
                decimal fiyat = FiyatCoz(d[4], 100m);
                int tarifeId = TarifeSenkronla("İlaç (Kutu)", d[0].Trim(), fiyat);
                DbHelper.KomutCalistir(
                    "INSERT INTO ilaclar (ilac_adi, barkod, etken_madde, kullanim_sekli, tarife_id) VALUES (@ad, @barkod, @etken, @kullanim, @tId);",
                    new NpgsqlParameter("@ad", d[0].Trim()),
                    new NpgsqlParameter("@barkod", d[1]),
                    new NpgsqlParameter("@etken", d[2]),
                    new NpgsqlParameter("@kullanim", d[3]),
                    new NpgsqlParameter("@tId", tarifeId));
            },
            dbGuncelle: (id, d) =>
            {
                decimal fiyat = FiyatCoz(d[4], 100m);
                object? eskiTarifeObj = DbHelper.TekDegerAl("SELECT tarife_id FROM ilaclar WHERE ilac_id = @id;",
                    new NpgsqlParameter("@id", id));
                int? eskiTarifeId = (eskiTarifeObj == null || eskiTarifeObj == DBNull.Value) ? null : Convert.ToInt32(eskiTarifeObj);
                int tarifeId = TarifeSenkronla("İlaç (Kutu)", d[0].Trim(), fiyat, eskiTarifeId, "ilaclar");

                DbHelper.KomutCalistir(
                    "UPDATE ilaclar SET ilac_adi=@ad, barkod=@barkod, etken_madde=@etken, kullanim_sekli=@kullanim, tarife_id=@tId WHERE ilac_id=@id;",
                    new NpgsqlParameter("@ad", d[0].Trim()),
                    new NpgsqlParameter("@barkod", d[1]),
                    new NpgsqlParameter("@etken", d[2]),
                    new NpgsqlParameter("@kullanim", d[3]),
                    new NpgsqlParameter("@tId", tarifeId),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM ilaclar WHERE ilac_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 6. ODA TANIMLARI (odalar + hizmet_tarifeleri otomatik tarife_id bağlantısı)
        // =====================================================================
        public static UcTanimEkrani Oda() => new UcTanimEkrani("ODA TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "Oda No" },
                new AlanTanimi { Ad = "Kat", Secenekler = new[] { "Zemin", "1. Kat", "2. Kat", "3. Kat" } },
                new AlanTanimi { Ad = "Oda Tipi", Secenekler = new[] { "Standart", "VIP", "Yoğun Bakım" } },
                new AlanTanimi { Ad = "Günlük Ücret (₺)", SadeceOndalik = true },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT o.oda_id AS ""ID"", o.oda_numarasi AS ""Oda No"",
                       COALESCE(o.kat, '') AS ""Kat"", o.oda_tipi AS ""Oda Tipi"",
                       o.gunluk_ucret AS ""Günlük Ücret (₺)""
                FROM odalar o
                ORDER BY o.oda_numarasi;"),
            dbEkle: d =>
            {
                decimal ucret = FiyatCoz(d[3], 750m);
                string tarifeAdi = d[2] == "Yoğun Bakım" ? "Yoğun Bakım (Günlük)" : $"{d[2]} Oda (Günlük)";
                int tarifeId = TarifeSenkronla("Oda (Günlük)", tarifeAdi, ucret);
                DbHelper.KomutCalistir(
                    "INSERT INTO odalar (oda_numarasi, kat, oda_tipi, gunluk_ucret, tarife_id) VALUES (@no, @kat, @tip, @ucret, @tId);",
                    new NpgsqlParameter("@no", d[0].Trim()),
                    new NpgsqlParameter("@kat", d[1]),
                    new NpgsqlParameter("@tip", d[2]),
                    new NpgsqlParameter("@ucret", ucret),
                    new NpgsqlParameter("@tId", tarifeId));
            },
            dbGuncelle: (id, d) =>
            {
                decimal ucret = FiyatCoz(d[3], 750m);
                string tarifeAdi = d[2] == "Yoğun Bakım" ? "Yoğun Bakım (Günlük)" : $"{d[2]} Oda (Günlük)";
                int tarifeId = TarifeSenkronla("Oda (Günlük)", tarifeAdi, ucret);
                DbHelper.KomutCalistir(
                    "UPDATE odalar SET oda_numarasi=@no, kat=@kat, oda_tipi=@tip, gunluk_ucret=@ucret, tarife_id=@tId WHERE oda_id=@id;",
                    new NpgsqlParameter("@no", d[0].Trim()),
                    new NpgsqlParameter("@kat", d[1]),
                    new NpgsqlParameter("@tip", d[2]),
                    new NpgsqlParameter("@ucret", ucret),
                    new NpgsqlParameter("@tId", tarifeId),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM odalar WHERE oda_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 7. YATAK TANIMLARI (yataklar — tüm 4 sütun aktif)
        // =====================================================================
        public static UcTanimEkrani Yatak() => new UcTanimEkrani("YATAK TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "Oda No", SecenekYukleyici = OdalariGetir },
                new AlanTanimi { Ad = "Yatak No" },
                new AlanTanimi { Ad = "Dolu mu", Secenekler = new[] { "Hayır", "Evet" } },
            },
            dbYukle: () => DbHelper.SorguCalistir(@"
                SELECT y.yatak_id AS ""ID"", o.oda_numarasi AS ""Oda No"",
                       y.yatak_numarasi AS ""Yatak No"",
                       CASE WHEN y.dolu_mu THEN 'Evet' ELSE 'Hayır' END AS ""Dolu mu""
                FROM yataklar y
                JOIN odalar o ON y.oda_id = o.oda_id
                ORDER BY o.oda_numarasi, y.yatak_numarasi;"),
            dbEkle: d =>
            {
                int odaId = Convert.ToInt32(DbHelper.TekDegerAl("SELECT oda_id FROM odalar WHERE oda_numarasi = @no;",
                    new NpgsqlParameter("@no", d[0])));
                DbHelper.KomutCalistir(
                    "INSERT INTO yataklar (oda_id, yatak_numarasi, dolu_mu) VALUES (@oId, @yNo, @dolu);",
                    new NpgsqlParameter("@oId", odaId),
                    new NpgsqlParameter("@yNo", d[1]),
                    new NpgsqlParameter("@dolu", d[2] == "Evet"));
            },
            dbGuncelle: (id, d) =>
            {
                int odaId = Convert.ToInt32(DbHelper.TekDegerAl("SELECT oda_id FROM odalar WHERE oda_numarasi = @no;",
                    new NpgsqlParameter("@no", d[0])));
                DbHelper.KomutCalistir(
                    "UPDATE yataklar SET oda_id=@oId, yatak_numarasi=@yNo, dolu_mu=@dolu WHERE yatak_id=@id;",
                    new NpgsqlParameter("@oId", odaId),
                    new NpgsqlParameter("@yNo", d[1]),
                    new NpgsqlParameter("@dolu", d[2] == "Evet"),
                    new NpgsqlParameter("@id", id));
            },
            dbSil: id => DbHelper.KomutCalistir("DELETE FROM yataklar WHERE yatak_id=@id;", new NpgsqlParameter("@id", id)));

        // =====================================================================
        // 8. HİZMET & FİYAT TARİFESİ (hizmet_tarifeleri)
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
