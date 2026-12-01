namespace HastaneYonetimSistemi.Modules
{
    // Eski "Sistem Ayarları" menüsündeki tanımlar, ait oldukları ekranlara dağıtıldı.
    // Her metot UcTanimEkrani şablonundan hazır bir ekran üretir.
    // SQL'e geçilince her ekranın SELECT/INSERT/UPDATE/DELETE sorguları aşağıdaki
    // parametrelere yazılacak.
    public static class Tanimlar
    {
        static readonly string[] Doktorlar = { "Dr. Ali Arda Dilek", "Dr. Yusuf Sunav", "Dr. Oktay Sürmeli" };
        static readonly string[] Poliklinikler = { "Kardiyoloji", "Dahiliye (İç Hastalıkları)", "Ortopedi", "Göz Hastalıkları", "Kulak Burun Boğaz", "Nöroloji" };

        // --- RANDEVU İŞLEMLERİ ALTINA ---

        // Tablo: doktor_nobetleri (nobet_id, personel_id, nobet_tarihi, baslangic_saati, bitis_saati)
        public static UcTanimEkrani Nobet() => new UcTanimEkrani("DOKTOR NÖBETLERİ",
            new[] {
                new AlanTanimi { Ad = "Doktor", Secenekler = Doktorlar },
                new AlanTanimi { Ad = "Nöbet Tarihi", Tarih = true },
                new AlanTanimi { Ad = "Başlangıç Saati", Secenekler = new[] { "08:00", "16:00", "00:00" } },
                new AlanTanimi { Ad = "Bitiş Saati", Secenekler = new[] { "16:00", "00:00", "08:00" } },
            },
            new[] {
                new object[] { "Dr. Ali Arda Dilek", System.DateTime.Today.ToString("yyyy-MM-dd"), "08:00", "16:00" },
                new object[] { "Dr. Yusuf Sunav", System.DateTime.Today.ToString("yyyy-MM-dd"), "16:00", "00:00" },
                new object[] { "Dr. Oktay Sürmeli", System.DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"), "08:00", "16:00" },
                new object[] { "Dr. Ali Arda Dilek", System.DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"), "00:00", "08:00" },
                new object[] { "Dr. Yusuf Sunav", System.DateTime.Today.AddDays(3).ToString("yyyy-MM-dd"), "08:00", "16:00" },
            },
            "SELECT n.nobet_id, (k.ad || ' ' || k.soyad) AS doktor, n.nobet_tarihi, n.baslangic_saati, n.bitis_saati FROM doktor_nobetleri n JOIN personeller p ON n.personel_id = p.personel_id JOIN kisiler k ON p.personel_id = k.kisi_id;",
            "INSERT INTO doktor_nobetleri (personel_id, nobet_tarihi, baslangic_saati, bitis_saati) VALUES (@personelId, @tarih, @baslangic, @bitis);",
            "UPDATE doktor_nobetleri SET personel_id=@personelId, nobet_tarihi=@tarih, baslangic_saati=@baslangic, bitis_saati=@bitis WHERE nobet_id=@id;",
            "DELETE FROM doktor_nobetleri WHERE nobet_id=@id;");

        // Tablo: poliklinikler (poliklinik_id, poliklinik_adi, kat_bilgisi, aktif_mi)
        public static UcTanimEkrani Poliklinik() => new UcTanimEkrani("POLİKLİNİK TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "Poliklinik Adı" },
                new AlanTanimi { Ad = "Kat", Secenekler = new[] { "Zemin", "1. Kat", "2. Kat", "3. Kat" } },
                new AlanTanimi { Ad = "Aktif mi", Secenekler = new[] { "Evet", "Hayır" } },
            },
            new[] {
                new object[] { "Kardiyoloji", "2. Kat", "Evet" },
                new object[] { "Dahiliye (İç Hastalıkları)", "1. Kat", "Evet" },
                new object[] { "Ortopedi", "Zemin", "Evet" },
                new object[] { "Göz Hastalıkları", "1. Kat", "Evet" },
                new object[] { "Kulak Burun Boğaz", "2. Kat", "Evet" },
                new object[] { "Nöroloji", "3. Kat", "Evet" },
            },
            "SELECT poliklinik_id, poliklinik_adi, kat_bilgisi, aktif_mi FROM poliklinikler ORDER BY poliklinik_adi;",
            "INSERT INTO poliklinikler (poliklinik_adi, kat_bilgisi, aktif_mi) VALUES (@ad, @kat, @aktifMi);",
            "UPDATE poliklinikler SET poliklinik_adi=@ad, kat_bilgisi=@kat, aktif_mi=@aktifMi WHERE poliklinik_id=@id;",
            "DELETE FROM poliklinikler WHERE poliklinik_id=@id;");

        // Tablolar: kisiler + personeller + doktorlar (kalıtım: önce kisiler, sonra personeller, sonra doktorlar)
        public static UcTanimEkrani Doktor() => new UcTanimEkrani("DOKTOR TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "TC Kimlik" , SadeceRakam = true },
                new AlanTanimi { Ad = "Ad" },
                new AlanTanimi { Ad = "Soyad" },
                new AlanTanimi { Ad = "Unvan", Secenekler = new[] { "Prof.", "Doç.", "Uzm.", "Dr." } },
                new AlanTanimi { Ad = "Poliklinik", Secenekler = Poliklinikler },
                new AlanTanimi { Ad = "Sicil No", SadeceRakam = true },
                new AlanTanimi { Ad = "Diploma No", SadeceRakam = true },
            },
            new[] {
                new object[] { "11111111111", "Ali Arda", "Dilek", "Dr.", "Kardiyoloji", "1001", "5001" },
                new object[] { "22222222222", "Yusuf", "Sunav", "Dr.", "Dahiliye (İç Hastalıkları)", "1002", "5002" },
                new object[] { "33333333333", "Oktay", "Sürmeli", "Dr.", "Ortopedi", "1003", "5003" },
            },
            "SELECT d.doktor_id, k.tc_kimlik, k.ad, k.soyad, d.unvan, pk.poliklinik_adi, p.sicil_no, d.diploma_no FROM doktorlar d JOIN personeller p ON d.doktor_id = p.personel_id JOIN kisiler k ON p.personel_id = k.kisi_id JOIN poliklinikler pk ON d.poliklinik_id = pk.poliklinik_id;",
            "1) INSERT INTO kisiler (...) RETURNING kisi_id; 2) INSERT INTO personeller (personel_id, sicil_no, ise_giris_tarihi, personel_tipi, maas) VALUES (..., 'Doktor', ...); 3) INSERT INTO doktorlar (doktor_id, poliklinik_id, unvan, diploma_no) VALUES (...);",
            "UPDATE kisiler SET ... WHERE kisi_id=@id; UPDATE personeller SET sicil_no=@sicil WHERE personel_id=@id; UPDATE doktorlar SET poliklinik_id=@pId, unvan=@unvan, diploma_no=@diploma WHERE doktor_id=@id;",
            "DELETE FROM doktorlar WHERE doktor_id=@id; DELETE FROM personeller WHERE personel_id=@id; DELETE FROM kisiler WHERE kisi_id=@id;");

        // --- DOKTOR MUAYENE ALTINA ---

        // Tablo: ilaclar (ilac_id, ilac_adi, barkod, etken_madde, kullanim_sekli)
        public static UcTanimEkrani Ilac() => new UcTanimEkrani("İLAÇ TANIMLARI",
            new[] {
                new AlanTanimi { Ad = "İlaç Adı" },
                new AlanTanimi { Ad = "Barkod", SadeceRakam = true },
                new AlanTanimi { Ad = "Etken Madde" },
                new AlanTanimi { Ad = "Kullanım Şekli" },
            },
            new[] {
                new object[] { "Parol 500mg", "8699546010011", "Parasetamol", "Tok karnına ağızdan" },
                new object[] { "Augmentin 1g", "8699522090018", "Amoksisilin + Klavulanik Asit", "12 saatte bir tok" },
                new object[] { "Coraspin 100mg", "8699546040018", "Asetilsalisilik Asit", "Günde 1 kez tok" },
                new object[] { "Deximol 500mg", "8699514010029", "Parasetamol + Klorfeniramin", "8 saatte bir" },
                new object[] { "Dikloron 50mg", "8699541010015", "Diklofenak Sodyum", "Tok karnına" },
                new object[] { "Nurofen 400mg", "8699578010012", "İbuprofen", "Tok karnına" },
                new object[] { "Majezik 100mg", "8699569010034", "Flurbiprofen", "Günde 2 kez tok" },
                new object[] { "Lansor 30mg", "8699569020045", "Lansoprazol", "Sabah aç karnına" },
                new object[] { "Beloc Zok 50mg", "8699786030019", "Metoprolol Süksinat", "Sabah 1 kez" },
                new object[] { "Ventolin İnhaler", "8699522520021", "Salbutamol", "Nefes darlığında 2 puf" },
                new object[] { "Dolorex 50mg", "8699514090088", "Diklofenak Potasyum", "Ağrı olduğunda tok" },
                new object[] { "Arveles 25mg", "8699832010052", "Deksketoprofen", "Günde en fazla 3 kez" },
            },
            "SELECT ilac_id, ilac_adi, barkod, etken_madde, kullanim_sekli FROM ilaclar ORDER BY ilac_adi;",
            "INSERT INTO ilaclar (ilac_adi, barkod, etken_madde, kullanim_sekli) VALUES (@ad, @barkod, @etken, @kullanim);",
            "UPDATE ilaclar SET ilac_adi=@ad, barkod=@barkod, etken_madde=@etken, kullanim_sekli=@kullanim WHERE ilac_id=@id;",
            "DELETE FROM ilaclar WHERE ilac_id=@id;");

        // --- VEZNE & FATURALANDIRMA ALTINA (HİZMET FİYAT TARİFESİ) ---

        // İsteğe bağlı 17. tablo: hizmet_tarifeleri (tarife_id, kategori, hizmet_adi, birim_fiyat)
        public static UcTanimEkrani FiyatTarifesi() => new UcTanimEkrani("HİZMET & FİYAT TARİFESİ",
            new[] {
                new AlanTanimi { Ad = "Kategori", Secenekler = new[] { "Muayene", "Tahlil / Görüntüleme", "Oda (Günlük)", "İlaç (Kutu)" } },
                new AlanTanimi { Ad = "Hizmet / Ürün Adı" },
                new AlanTanimi { Ad = "Birim Fiyat (₺)", SadeceRakam = true },
            },
            new[] {
                new object[] { "Muayene", "Dahiliye Muayenesi", "450" },
                new object[] { "Muayene", "Kardiyoloji Muayenesi", "600" },
                new object[] { "Muayene", "Ortopedi Muayenesi", "550" },
                new object[] { "Muayene", "Göz / KBB / Nöroloji Muayenesi", "500" },
                new object[] { "Tahlil / Görüntüleme", "Tam Kan Sayımı", "250" },
                new object[] { "Tahlil / Görüntüleme", "Biyokimya Paneli", "300" },
                new object[] { "Tahlil / Görüntüleme", "İdrar Tahlili", "150" },
                new object[] { "Tahlil / Görüntüleme", "EKG", "200" },
                new object[] { "Tahlil / Görüntüleme", "Röntgen", "350" },
                new object[] { "Tahlil / Görüntüleme", "Ultrason", "500" },
                new object[] { "Tahlil / Görüntüleme", "MR Görüntüleme", "1500" },
                new object[] { "Oda (Günlük)", "Standart Oda (Günlük)", "750" },
                new object[] { "Oda (Günlük)", "VIP Oda (Günlük)", "1800" },
                new object[] { "Oda (Günlük)", "Yoğun Bakım (Günlük)", "3000" },
                new object[] { "İlaç (Kutu)", "Parol 500mg / Standart Ağrı Kesici", "75" },
                new object[] { "İlaç (Kutu)", "Augmentin 1g / Antibiyotik", "180" },
                new object[] { "İlaç (Kutu)", "Beloc Zok / Kardiyoloji İlacı", "220" },
            },
            "SELECT tarife_id, kategori, hizmet_adi, birim_fiyat FROM hizmet_tarifeleri ORDER BY kategori, hizmet_adi;",
            "INSERT INTO hizmet_tarifeleri (kategori, hizmet_adi, birim_fiyat) VALUES (@kategori, @ad, @fiyat);",
            "UPDATE hizmet_tarifeleri SET kategori=@kategori, hizmet_adi=@ad, birim_fiyat=@fiyat WHERE tarife_id=@id;",
            "DELETE FROM hizmet_tarifeleri WHERE tarife_id=@id;");
    }
}
