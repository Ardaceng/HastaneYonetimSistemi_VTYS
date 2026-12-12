-- Görünümler

CREATE OR REPLACE VIEW vw_hasta_listesi AS
SELECT k.kisi_id AS hasta_id, k.tc_kimlik, k.ad, k.soyad,
       k.dogum_tarihi, k.cinsiyet, h.kan_grubu, h.sigorta_turu, k.telefon
FROM hastalar h
JOIN kisiler k ON h.hasta_id = k.kisi_id;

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

--İşlevler

-- Seçilen Polikliniğe Ait Doktorları Getiren Fonksiyon (UcRandevu.cs)
CREATE OR REPLACE FUNCTION fn_poliklinik_doktorlari_getir(p_poliklinik_adi VARCHAR)
RETURNS TABLE (doktor_id INT, doktor_adi TEXT) AS $$
BEGIN
    RETURN QUERY
    SELECT d.doktor_id,
           (d.unvan || ' ' || k.ad || ' ' || k.soyad)::TEXT AS doktor_adi
    FROM doktorlar d
    JOIN kisiler k ON d.doktor_id = k.kisi_id
    JOIN poliklinikler p ON d.poliklinik_id = p.poliklinik_id
    WHERE p.poliklinik_adi = p_poliklinik_adi
    ORDER BY k.ad, k.soyad;
END;
$$ LANGUAGE plpgsql;

-- Doktorun Belirli Tarihteki Aktif Randevu Sayısını Döndüren Fonksiyon (UcRandevu.cs)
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

-- Doktorun Belirli Tarihteki Boş Randevu Saatlerini Döndüren Fonksiyon (UcRandevu.cs)
CREATE OR REPLACE FUNCTION fn_doktor_bos_saatleri_getir(
    p_doktor_id INT,
    p_tarih DATE,
    p_haric_randevu_id INT DEFAULT -1
)
RETURNS TABLE (saat TEXT) AS $$
BEGIN
    RETURN QUERY
    WITH tum_saatler(s) AS (
        VALUES ('09:00'), ('09:30'), ('10:00'), ('10:30'), ('11:00'), ('11:30'),
               ('13:30'), ('14:00'), ('14:30'), ('15:00'), ('15:30'), ('16:00')
    )
    SELECT ts.s::TEXT AS saat
    FROM tum_saatler ts
    WHERE NOT EXISTS (
        SELECT 1
        FROM randevular r
        WHERE r.doktor_id = p_doktor_id
          AND r.randevu_tarihi = p_tarih
          AND TO_CHAR(r.randevu_saati, 'HH24:MI') = ts.s
          AND r.durum <> 'İptal'
          AND r.randevu_id <> p_haric_randevu_id
    )
    ORDER BY ts.s;
END;
$$ LANGUAGE plpgsql;

-- Yatış Ücreti Hesaplama Fonksiyonu: Gün Sayısı x Oda Günlük Ücreti (UcYatanHastaOda.cs)
CREATE OR REPLACE FUNCTION fn_yatis_ucret_hesapla(p_yatis_id INT)
RETURNS NUMERIC(10, 2) AS $$
DECLARE
    v_gun_sayisi INT;
    v_gunluk_ucret NUMERIC(10, 2);
BEGIN
    IF p_yatis_id IS NULL THEN
        RETURN 0;
    END IF;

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

-- Toplam Fatura Tutarı Hesaplama Fonksiyonu: Muayene + Tahlil + İlaç + Yatış (UcVezneFatura.cs)
CREATE OR REPLACE FUNCTION fn_fatura_tutar_hesapla(p_muayene_id INT, p_yatis_id INT)
RETURNS NUMERIC(10, 2) AS $$
DECLARE
    v_muayene_ucret NUMERIC(10, 2) := 0;
    v_tahlil_ucret  NUMERIC(10, 2) := 0;
    v_ilac_ucret    NUMERIC(10, 2) := 0;
    v_yatis_ucret   NUMERIC(10, 2) := 0;
BEGIN
    IF p_muayene_id IS NOT NULL THEN
        SELECT COALESCE(ht.birim_fiyat, 500.00)
        INTO v_muayene_ucret
        FROM muayeneler m
        JOIN randevular r ON m.randevu_id = r.randevu_id
        JOIN doktorlar d ON r.doktor_id = d.doktor_id
        LEFT JOIN poliklinikler p ON d.poliklinik_id = p.poliklinik_id
        LEFT JOIN hizmet_tarifeleri ht ON p.tarife_id = ht.tarife_id
        WHERE m.muayene_id = p_muayene_id;

        SELECT COALESCE(SUM(COALESCE(ht.birim_fiyat, 250.00)), 0)
        INTO v_tahlil_ucret
        FROM tahlil_sonuclari t
        LEFT JOIN hizmet_tarifeleri ht ON t.tarife_id = ht.tarife_id
        WHERE t.muayene_id = p_muayene_id;

        SELECT COALESCE(SUM(ri.kutu_adedi * COALESCE(ht.birim_fiyat, 75.00)), 0)
        INTO v_ilac_ucret
        FROM recete_ilaclari ri
        JOIN receteler rec ON ri.recete_id = rec.recete_id
        JOIN ilaclar i ON ri.ilac_id = i.ilac_id
        LEFT JOIN hizmet_tarifeleri ht ON i.tarife_id = ht.tarife_id
        WHERE rec.muayene_id = p_muayene_id;
    END IF;

    IF p_yatis_id IS NOT NULL THEN
        v_yatis_ucret := fn_yatis_ucret_hesapla(p_yatis_id);
    END IF;

    RETURN COALESCE(v_muayene_ucret, 0) + COALESCE(v_tahlil_ucret, 0)
         + COALESCE(v_ilac_ucret, 0) + COALESCE(v_yatis_ucret, 0);
END;
$$ LANGUAGE plpgsql;

-- Otomatik Fatura Oluşturma ve Birleştirme Saklı Yordamı (Stored Procedure) (UcVezneFatura.cs)
-- Faturalanmamış tüm muayene ve yatış kayıtlarını tarar; aynı hastanın açık (Ödenmedi) faturası varsa
-- muayene ve yatışı tek faturada birleştirir ve tüm ödenmemiş faturaların tutarını güncel tarifeden hesaplar.
CREATE OR REPLACE PROCEDURE sp_otomatik_faturalari_senkronize_et()
LANGUAGE plpgsql AS $$
DECLARE
    rec RECORD;
    v_acik_fatura_id INT;
BEGIN
    -- Faturası kesilmemiş muayeneleri işle
    FOR rec IN
        SELECT m.muayene_id, r.hasta_id
        FROM muayeneler m
        JOIN randevular r ON m.randevu_id = r.randevu_id
        WHERE NOT EXISTS (SELECT 1 FROM faturalar f WHERE f.muayene_id = m.muayene_id)
    LOOP
        SELECT fatura_id INTO v_acik_fatura_id
        FROM faturalar
        WHERE hasta_id = rec.hasta_id AND odeme_durumu = 'Ödenmedi' AND muayene_id IS NULL
        ORDER BY fatura_id DESC LIMIT 1;

        IF v_acik_fatura_id IS NOT NULL THEN
            UPDATE faturalar
            SET muayene_id = rec.muayene_id,
                toplam_tutar = fn_fatura_tutar_hesapla(rec.muayene_id, yatis_id)
            WHERE fatura_id = v_acik_fatura_id;
        ELSE
            INSERT INTO faturalar (hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi)
            VALUES (rec.hasta_id, rec.muayene_id, NULL,
                    fn_fatura_tutar_hesapla(rec.muayene_id, NULL), 'Ödenmedi', CURRENT_DATE);
        END IF;
    END LOOP;

    -- Faturası kesilmemiş yatışları işle (aynı hastanın açık muayene faturası varsa birleştir)
    FOR rec IN
        SELECT yk.yatis_id, yk.hasta_id
        FROM yatis_kayitlari yk
        WHERE NOT EXISTS (SELECT 1 FROM faturalar f WHERE f.yatis_id = yk.yatis_id)
    LOOP
        SELECT fatura_id INTO v_acik_fatura_id
        FROM faturalar
        WHERE hasta_id = rec.hasta_id AND odeme_durumu = 'Ödenmedi' AND yatis_id IS NULL
        ORDER BY fatura_id DESC LIMIT 1;

        IF v_acik_fatura_id IS NOT NULL THEN
            UPDATE faturalar
            SET yatis_id = rec.yatis_id,
                toplam_tutar = fn_fatura_tutar_hesapla(muayene_id, rec.yatis_id)
            WHERE fatura_id = v_acik_fatura_id;
        ELSE
            INSERT INTO faturalar (hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi)
            VALUES (rec.hasta_id, NULL, rec.yatis_id,
                    fn_fatura_tutar_hesapla(NULL, rec.yatis_id), 'Ödenmedi', CURRENT_DATE);
        END IF;
    END LOOP;

    -- Tüm 'Ödenmedi' durumundaki faturaların toplam tutarını (sonradan eklenen tahlil/ilaç/yatış günü dahil) güncelle
    UPDATE faturalar
    SET toplam_tutar = fn_fatura_tutar_hesapla(muayene_id, yatis_id)
    WHERE odeme_durumu = 'Ödenmedi'
      AND (muayene_id IS NOT NULL OR yatis_id IS NOT NULL);
END;
$$;

--Triggers

-- Yatak Doluluk Otomatik Güncelleme (yatis_kayitlari -> yataklar.dolu_mu)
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

-- Muayene Eklenince/Silinince Randevu Durumunu Otomatik Güncelleme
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

-- Yeni Muayene Kaydedildiğinde Otomatik Fatura Oluşturma / Birleştirme
CREATE OR REPLACE FUNCTION trg_fn_muayene_otomatik_fatura()
RETURNS TRIGGER AS $$
DECLARE
    v_hasta_id INT;
    v_acik_fatura_id INT;
BEGIN
    SELECT hasta_id INTO v_hasta_id FROM randevular WHERE randevu_id = NEW.randevu_id;
    IF v_hasta_id IS NULL THEN
        RETURN NEW;
    END IF;

    SELECT fatura_id INTO v_acik_fatura_id
    FROM faturalar
    WHERE hasta_id = v_hasta_id AND odeme_durumu = 'Ödenmedi' AND muayene_id IS NULL
    ORDER BY fatura_id DESC LIMIT 1;

    IF v_acik_fatura_id IS NOT NULL THEN
        UPDATE faturalar
        SET muayene_id = NEW.muayene_id,
            toplam_tutar = fn_fatura_tutar_hesapla(NEW.muayene_id, yatis_id)
        WHERE fatura_id = v_acik_fatura_id;
    ELSE
        INSERT INTO faturalar (hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi)
        VALUES (v_hasta_id, NEW.muayene_id, NULL,
                fn_fatura_tutar_hesapla(NEW.muayene_id, NULL), 'Ödenmedi', CURRENT_DATE);
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_muayene_otomatik_fatura ON muayeneler;
CREATE TRIGGER trg_muayene_otomatik_fatura
AFTER INSERT ON muayeneler
FOR EACH ROW EXECUTE FUNCTION trg_fn_muayene_otomatik_fatura();

-- Yatış Kaydedildiğinde/Taburcu Edildiğinde Otomatik Fatura Oluşturma / Birleştirme
CREATE OR REPLACE FUNCTION trg_fn_yatis_otomatik_fatura()
RETURNS TRIGGER AS $$
DECLARE
    v_mevcut_fatura_id INT;
    v_acik_fatura_id INT;
BEGIN
    SELECT fatura_id INTO v_mevcut_fatura_id
    FROM faturalar WHERE yatis_id = NEW.yatis_id LIMIT 1;

    IF v_mevcut_fatura_id IS NOT NULL THEN
        -- Zaten bu yatışa bağlı fatura varsa tutarını güncelle
        UPDATE faturalar
        SET toplam_tutar = fn_fatura_tutar_hesapla(muayene_id, NEW.yatis_id)
        WHERE fatura_id = v_mevcut_fatura_id AND odeme_durumu = 'Ödenmedi';
        RETURN NEW;
    END IF;

    -- Aynı hastanın henüz yatışı bağlanmamış açık (Ödenmedi) faturası varsa birleştir
    SELECT fatura_id INTO v_acik_fatura_id
    FROM faturalar
    WHERE hasta_id = NEW.hasta_id AND odeme_durumu = 'Ödenmedi' AND yatis_id IS NULL
    ORDER BY fatura_id DESC LIMIT 1;

    IF v_acik_fatura_id IS NOT NULL THEN
        UPDATE faturalar
        SET yatis_id = NEW.yatis_id,
            toplam_tutar = fn_fatura_tutar_hesapla(muayene_id, NEW.yatis_id)
        WHERE fatura_id = v_acik_fatura_id;
    ELSE
        INSERT INTO faturalar (hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi)
        VALUES (NEW.hasta_id, NULL, NEW.yatis_id,
                fn_fatura_tutar_hesapla(NULL, NEW.yatis_id), 'Ödenmedi', CURRENT_DATE);
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_yatis_otomatik_fatura ON yatis_kayitlari;
CREATE TRIGGER trg_yatis_otomatik_fatura
AFTER INSERT OR UPDATE ON yatis_kayitlari
FOR EACH ROW EXECUTE FUNCTION trg_fn_yatis_otomatik_fatura();
