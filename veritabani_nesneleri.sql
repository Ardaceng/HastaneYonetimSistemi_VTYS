-- =============================================================================
-- HASTANE YÖNETİM SİSTEMİ (VTYS) - VIEW, FUNCTION VE TRIGGER SCRİPTİ
-- Sunumda hocaya göstermek ve veritabanı iş kurallarını otomatikleştirmek içindir.
-- NOT: veritabani_kurulum.sql ve veritabani_ornek_veriler.sql sonrasında çalıştırın.
-- =============================================================================

-- =============================================================================
-- 1. VIEW'LAR (HAZIR BİRLEŞİK GÖRÜNÜMLER)
-- =============================================================================

-- 1.1 Kalıtımlı Hasta Listesi Görünümü (kisiler + hastalar)
CREATE OR REPLACE VIEW vw_hasta_listesi AS
SELECT k.kisi_id AS hasta_id, k.tc_kimlik, k.ad, k.soyad,
       k.dogum_tarihi, k.cinsiyet, h.kan_grubu, h.sigorta_turu, k.telefon
FROM hastalar h
JOIN kisiler k ON h.hasta_id = k.kisi_id;

-- 1.2 Detaylı Randevu Görünümü (randevular + hastalar + doktorlar + poliklinikler)
CREATE OR REPLACE VIEW vw_randevu_detay AS
SELECT r.randevu_id, k.tc_kimlik AS hasta_tc,
       (k.ad || ' ' || k.soyad) AS hasta_ad_soyad,
       p.poliklinik_adi,
       (d.unvan || ' ' || dk.ad || ' ' || dk.soyad) AS doktor_adi,
       r.randevu_tarihi, r.randevu_saati, r.durum
FROM randevular r
JOIN hastalar h ON r.hasta_id = h.hasta_id
JOIN kisiler k ON h.hasta_id = k.kisi_id
JOIN doktorlar d ON r.doktor_id = d.doktor_id
JOIN kisiler dk ON d.doktor_id = dk.kisi_id
JOIN poliklinikler p ON d.poliklinik_id = p.poliklinik_id;

-- =============================================================================
-- 2. FONKSİYONLAR / STORED PROCEDURE'LER
-- =============================================================================

-- 2.1 Yatış Ücreti Hesaplama Fonksiyonu (Gün Sayısı x Oda Günlük Ücreti)
CREATE OR REPLACE FUNCTION fn_yatis_ucret_hesapla(p_yatis_id INT)
RETURNS NUMERIC(10, 2) AS $$
DECLARE
    v_gun_sayisi INT;
    v_gunluk_ucret NUMERIC(10, 2);
BEGIN
    SELECT GREATEST(1, COALESCE(yk.cikis_tarihi, CURRENT_DATE) - yk.giris_tarihi),
           o.gunluk_ucret
    INTO v_gun_sayisi, v_gunluk_ucret
    FROM yatis_kayitlari yk
    JOIN yataklar yt ON yk.yatak_id = yt.yatak_id
    JOIN odalar o ON yt.oda_id = o.oda_id
    WHERE yk.yatis_id = p_yatis_id;

    RETURN COALESCE(v_gun_sayisi * v_gunluk_ucret, 0);
END;
$$ LANGUAGE plpgsql;

-- 2.2 Doktorun Belirli Tarihteki Aktif Randevu Sayısını Döndüren Fonksiyon
CREATE OR REPLACE FUNCTION fn_doktor_gunluk_randevu_sayisi(p_doktor_id INT, p_tarih DATE)
RETURNS INT AS $$
DECLARE
    v_sayi INT;
BEGIN
    SELECT COUNT(*) INTO v_sayi
    FROM randevular
    WHERE doktor_id = p_doktor_id
      AND randevu_tarihi = p_tarih
      AND durum <> 'İptal';
    RETURN v_sayi;
END;
$$ LANGUAGE plpgsql;

-- =============================================================================
-- 3. TRIGGER'LAR (TETİKLEYİCİLER)
-- =============================================================================

-- 3.1 Yatak Doluluk Otomatik Güncelleme Trigger'ı (yatis_kayitlari -> yataklar.dolu_mu)
CREATE OR REPLACE FUNCTION trg_fn_yatak_doluluk()
RETURNS TRIGGER AS $$
BEGIN
    IF (TG_OP = 'INSERT' OR TG_OP = 'UPDATE') THEN
        IF (TG_OP = 'UPDATE' AND OLD.yatak_id <> NEW.yatak_id) THEN
            UPDATE yataklar y
            SET dolu_mu = EXISTS (SELECT 1 FROM yatis_kayitlari yk WHERE yk.yatak_id = y.yatak_id AND yk.cikis_tarihi IS NULL)
            WHERE y.yatak_id = OLD.yatak_id;
        END IF;
        UPDATE yataklar y
        SET dolu_mu = EXISTS (SELECT 1 FROM yatis_kayitlari yk WHERE yk.yatak_id = y.yatak_id AND yk.cikis_tarihi IS NULL)
        WHERE y.yatak_id = NEW.yatak_id;
        RETURN NEW;
    ELSIF (TG_OP = 'DELETE') THEN
        UPDATE yataklar y
        SET dolu_mu = EXISTS (SELECT 1 FROM yatis_kayitlari yk WHERE yk.yatak_id = y.yatak_id AND yk.cikis_tarihi IS NULL)
        WHERE y.yatak_id = OLD.yatak_id;
        RETURN OLD;
    END IF;
    RETURN NULL;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_yatak_doluluk ON yatis_kayitlari;
CREATE TRIGGER trg_yatak_doluluk
AFTER INSERT OR UPDATE OR DELETE ON yatis_kayitlari
FOR EACH ROW EXECUTE FUNCTION trg_fn_yatak_doluluk();

-- 3.2 Muayene Eklenince/Silinince Randevu Durumunu Otomatik Güncelleyen Trigger
CREATE OR REPLACE FUNCTION trg_fn_muayene_randevu_durum()
RETURNS TRIGGER AS $$
BEGIN
    IF (TG_OP = 'INSERT') THEN
        UPDATE randevular SET durum = 'Tamamlandı' WHERE randevu_id = NEW.randevu_id;
        RETURN NEW;
    ELSIF (TG_OP = 'DELETE') THEN
        UPDATE randevular SET durum = 'Bekliyor' WHERE randevu_id = OLD.randevu_id;
        RETURN OLD;
    END IF;
    RETURN NULL;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_muayene_randevu_durum ON muayeneler;
CREATE TRIGGER trg_muayene_randevu_durum
AFTER INSERT OR DELETE ON muayeneler
FOR EACH ROW EXECUTE FUNCTION trg_fn_muayene_randevu_durum();
