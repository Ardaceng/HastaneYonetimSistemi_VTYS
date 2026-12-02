-- =============================================================================
-- HASTANE YÖNETİM SİSTEMİ (VTYS) - POSTGRESQL VERİTABANI KURULUM SCRİPTİ
-- Toplam 4 Modül, 17 Tablo (iskurallar.docx ile birebir uyumlu)
-- =============================================================================

-- (İsteğe bağlı) Yeniden çalıştırıldığında hata almamak için tabloları ters sırayla temizler:
DROP TABLE IF EXISTS faturalar CASCADE;
DROP TABLE IF EXISTS yatis_kayitlari CASCADE;
DROP TABLE IF EXISTS yataklar CASCADE;
DROP TABLE IF EXISTS odalar CASCADE;
DROP TABLE IF EXISTS tahlil_sonuclari CASCADE;
DROP TABLE IF EXISTS recete_ilaclari CASCADE;
DROP TABLE IF EXISTS ilaclar CASCADE;
DROP TABLE IF EXISTS receteler CASCADE;
DROP TABLE IF EXISTS doktor_nobetleri CASCADE;
DROP TABLE IF EXISTS muayeneler CASCADE;
DROP TABLE IF EXISTS randevular CASCADE;
DROP TABLE IF EXISTS doktorlar CASCADE;
DROP TABLE IF EXISTS personeller CASCADE;
DROP TABLE IF EXISTS poliklinikler CASCADE;
DROP TABLE IF EXISTS hizmet_tarifeleri CASCADE;
DROP TABLE IF EXISTS hastalar CASCADE;
DROP TABLE IF EXISTS kisiler CASCADE;

-- =============================================================================
-- 0. MERKEZİ FİYATLANDIRMA (REFERANS / TARİFE TABLOSU)
-- poliklinikler, ilaclar ve tahlil_sonuclari tabloları tarife_id (FK) ile buraya bağlanır.
-- =============================================================================
CREATE TABLE hizmet_tarifeleri (
    tarife_id   SERIAL PRIMARY KEY,
    kategori    VARCHAR(50) NOT NULL, -- Muayene, Tahlil / Görüntüleme, Oda (Günlük), İlaç (Kutu)
    hizmet_adi  VARCHAR(100) NOT NULL UNIQUE,
    birim_fiyat NUMERIC(10, 2) NOT NULL DEFAULT 0 CHECK (birim_fiyat >= 0)
);

-- =============================================================================
-- 1. İNSAN KAYNAKLARI, ROL VE KALITIM MODÜLÜ (4 Tablo) + POLİKLİNİKLER
-- =============================================================================

-- 1.1 Üst Tablo: kisiler
CREATE TABLE kisiler (
    kisi_id      SERIAL PRIMARY KEY,
    tc_kimlik    CHAR(11) NOT NULL UNIQUE,
    ad           VARCHAR(50) NOT NULL,
    soyad        VARCHAR(50) NOT NULL,
    dogum_tarihi DATE,
    cinsiyet     VARCHAR(10),
    telefon      VARCHAR(15)
);

-- 1.2 Alt Tablo (1:1 Kalıtım): hastalar
CREATE TABLE hastalar (
    hasta_id        INT PRIMARY KEY REFERENCES kisiler(kisi_id) ON DELETE CASCADE,
    kan_grubu       VARCHAR(10),
    acil_durum_kisi VARCHAR(100),
    acil_durum_tel  VARCHAR(15),
    sigorta_turu    VARCHAR(30)
);

-- 2.1 Poliklinikler (Muayene ücreti için hizmet_tarifeleri'ne FK ile bağlı)
CREATE TABLE poliklinikler (
    poliklinik_id  SERIAL PRIMARY KEY,
    poliklinik_adi VARCHAR(100) NOT NULL UNIQUE,
    kat_bilgisi    VARCHAR(30),
    aktif_mi       BOOLEAN NOT NULL DEFAULT TRUE,
    tarife_id      INT REFERENCES hizmet_tarifeleri(tarife_id) ON DELETE SET NULL
);

-- 1.3 Alt Tablo (1:1 Kalıtım): personeller
CREATE TABLE personeller (
    personel_id      INT PRIMARY KEY REFERENCES kisiler(kisi_id) ON DELETE CASCADE,
    sicil_no         VARCHAR(20) NOT NULL UNIQUE,
    ise_giris_tarihi DATE DEFAULT CURRENT_DATE,
    personel_tipi    VARCHAR(30) NOT NULL, -- Doktor, Hemşire, Sekreter, Teknisyen
    maas             NUMERIC(10, 2)
);

-- 1.4 Alt Tablo (1:1 Kalıtım -> personeller): doktorlar
CREATE TABLE doktorlar (
    doktor_id     INT PRIMARY KEY REFERENCES personeller(personel_id) ON DELETE CASCADE,
    poliklinik_id INT REFERENCES poliklinikler(poliklinik_id) ON DELETE SET NULL,
    unvan         VARCHAR(30), -- Prof., Doç., Uzm., Dr.
    diploma_no    VARCHAR(30) UNIQUE
);

-- =============================================================================
-- 2. POLİKLİNİK, RANDEVU VE MUAYENE MODÜLÜ (Diğer 3 Tablo)
-- =============================================================================

-- 2.2 Randevular
CREATE TABLE randevular (
    randevu_id     SERIAL PRIMARY KEY,
    hasta_id       INT NOT NULL REFERENCES hastalar(hasta_id) ON DELETE CASCADE,
    doktor_id      INT NOT NULL REFERENCES doktorlar(doktor_id) ON DELETE CASCADE,
    randevu_tarihi DATE NOT NULL,
    randevu_saati  TIME NOT NULL,
    durum          VARCHAR(20) NOT NULL DEFAULT 'Bekliyor' -- Bekliyor, Tamamlandı, İptal
);

-- 2.3 Muayeneler (Her randevuya en fazla 1 muayene -> randevu_id UNIQUE)
CREATE TABLE muayeneler (
    muayene_id        SERIAL PRIMARY KEY,
    randevu_id        INT NOT NULL UNIQUE REFERENCES randevular(randevu_id) ON DELETE CASCADE,
    sikayet           TEXT NOT NULL,
    bulgular          TEXT,
    teshis_aciklamasi TEXT NOT NULL,
    muayene_tarihi    DATE NOT NULL DEFAULT CURRENT_DATE
);

-- 2.4 Doktor Nöbetleri
CREATE TABLE doktor_nobetleri (
    nobet_id        SERIAL PRIMARY KEY,
    personel_id     INT NOT NULL REFERENCES personeller(personel_id) ON DELETE CASCADE,
    nobet_tarihi    DATE NOT NULL,
    baslangic_saati TIME NOT NULL,
    bitis_saati     TIME NOT NULL
);

-- =============================================================================
-- 3. ECZANE, İLAÇ VE LABORATUVAR MODÜLÜ (4 Tablo)
-- =============================================================================

-- 3.1 Reçeteler
CREATE TABLE receteler (
    recete_id         SERIAL PRIMARY KEY,
    muayene_id        INT NOT NULL UNIQUE REFERENCES muayeneler(muayene_id) ON DELETE CASCADE,
    barkod_no         VARCHAR(30) NOT NULL UNIQUE,
    yazilma_tarihi    DATE NOT NULL DEFAULT CURRENT_DATE,
    gecerlilik_suresi INT NOT NULL DEFAULT 7
);

-- 3.2 İlaçlar (İlaç kutu fiyatı için hizmet_tarifeleri'ne FK ile bağlı)
CREATE TABLE ilaclar (
    ilac_id        SERIAL PRIMARY KEY,
    ilac_adi       VARCHAR(100) NOT NULL,
    barkod         VARCHAR(30) UNIQUE,
    etken_madde    VARCHAR(100),
    kullanim_sekli VARCHAR(100),
    tarife_id      INT REFERENCES hizmet_tarifeleri(tarife_id) ON DELETE SET NULL
);

-- 3.3 Reçete İlaçları (Çoka-Çok N:M Ara Tablo)
CREATE TABLE recete_ilaclari (
    id              SERIAL PRIMARY KEY,
    recete_id       INT NOT NULL REFERENCES receteler(recete_id) ON DELETE CASCADE,
    ilac_id         INT NOT NULL REFERENCES ilaclar(ilac_id) ON DELETE RESTRICT,
    doz             VARCHAR(50) NOT NULL,
    kutu_adedi      INT NOT NULL DEFAULT 1,
    kullanim_suresi INT NOT NULL,
    UNIQUE (recete_id, ilac_id)
);

-- 3.4 Tahlil Sonuçları (Tahlil ücreti için hizmet_tarifeleri'ne FK ile bağlı)
CREATE TABLE tahlil_sonuclari (
    tahlil_id        SERIAL PRIMARY KEY,
    muayene_id       INT NOT NULL REFERENCES muayeneler(muayene_id) ON DELETE CASCADE,
    tahlil_turu      VARCHAR(50) NOT NULL, -- Tam Kan, Biyokimya, EKG, MR, Röntgen vb.
    istek_tarihi     DATE NOT NULL DEFAULT CURRENT_DATE,
    sonuc_degeri     VARCHAR(100),
    referans_araligi VARCHAR(100),
    durum            VARCHAR(30) NOT NULL DEFAULT 'İstendi', -- İstendi, Sonuçlandı
    tarife_id        INT REFERENCES hizmet_tarifeleri(tarife_id) ON DELETE SET NULL
);

-- =============================================================================
-- 4. YATAN HASTA, ODA VE FATURALANDIRMA MODÜLÜ (4 Tablo)
-- =============================================================================

-- 4.1 Odalar (Günlük oda ücreti hem gunluk_ucret hem de hizmet_tarifeleri FK ile bağlı)
CREATE TABLE odalar (
    oda_id       SERIAL PRIMARY KEY,
    oda_numarasi VARCHAR(10) NOT NULL UNIQUE,
    kat          VARCHAR(20),
    oda_tipi     VARCHAR(30) NOT NULL, -- Standart, Yoğun Bakım, VIP
    gunluk_ucret NUMERIC(10, 2) NOT NULL DEFAULT 0,
    tarife_id    INT REFERENCES hizmet_tarifeleri(tarife_id) ON DELETE SET NULL
);

-- 4.2 Yataklar
CREATE TABLE yataklar (
    yatak_id       SERIAL PRIMARY KEY,
    oda_id         INT NOT NULL REFERENCES odalar(oda_id) ON DELETE CASCADE,
    yatak_numarasi VARCHAR(10) NOT NULL,
    dolu_mu        BOOLEAN NOT NULL DEFAULT FALSE,
    UNIQUE (oda_id, yatak_numarasi)
);

-- 4.3 Yatış Kayıtları
CREATE TABLE yatis_kayitlari (
    yatis_id          SERIAL PRIMARY KEY,
    hasta_id          INT NOT NULL REFERENCES hastalar(hasta_id) ON DELETE CASCADE,
    yatak_id          INT NOT NULL REFERENCES yataklar(yatak_id) ON DELETE RESTRICT,
    sorumlu_doktor_id INT NOT NULL REFERENCES doktorlar(doktor_id) ON DELETE RESTRICT,
    giris_tarihi      DATE NOT NULL DEFAULT CURRENT_DATE,
    cikis_tarihi      DATE
);

-- 4.4 Faturalar (muayene_id ve yatis_id Nullable)
CREATE TABLE faturalar (
    fatura_id     SERIAL PRIMARY KEY,
    hasta_id      INT NOT NULL REFERENCES hastalar(hasta_id) ON DELETE CASCADE,
    muayene_id    INT REFERENCES muayeneler(muayene_id) ON DELETE SET NULL,
    yatis_id      INT REFERENCES yatis_kayitlari(yatis_id) ON DELETE SET NULL,
    toplam_tutar  NUMERIC(10, 2) NOT NULL DEFAULT 0,
    odeme_durumu  VARCHAR(30) NOT NULL DEFAULT 'Ödenmedi', -- Ödenmedi, Ödendi
    fatura_tarihi DATE NOT NULL DEFAULT CURRENT_DATE
);
