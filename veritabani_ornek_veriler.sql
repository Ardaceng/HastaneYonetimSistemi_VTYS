-- =============================================================================
-- HASTANE YÖNETİM SİSTEMİ (VTYS) - ÖRNEK VERİ (SEED) SCRİPTİ
-- Uygulamadaki tüm geçici verilerin PostgreSQL tablolarına birebir aktarımıdır.
-- NOT: Önce veritabani_kurulum.sql dosyasını çalıştırıp tabloları oluşturun.
-- =============================================================================

-- 0. HİZMET & FİYAT TARİFESİ (Önce eklenir; poliklinikler, ilaclar, tahlil_sonuclari ve odalar buraya FK ile bağlıdır)
INSERT INTO hizmet_tarifeleri (tarife_id, kategori, hizmet_adi, birim_fiyat) VALUES
(1,  'Muayene',              'Dahiliye Muayenesi',                  450.00),
(2,  'Muayene',              'Kardiyoloji Muayenesi',               600.00),
(3,  'Muayene',              'Ortopedi Muayenesi',                  550.00),
(4,  'Muayene',              'Göz / KBB / Nöroloji Muayenesi',      500.00),
(5,  'Tahlil / Görüntüleme', 'Tam Kan Sayımı',                      250.00),
(6,  'Tahlil / Görüntüleme', 'Biyokimya Paneli',                    300.00),
(7,  'Tahlil / Görüntüleme', 'İdrar Tahlili',                       150.00),
(8,  'Tahlil / Görüntüleme', 'EKG',                                 200.00),
(9,  'Tahlil / Görüntüleme', 'Röntgen',                             350.00),
(10, 'Tahlil / Görüntüleme', 'Ultrason',                            500.00),
(11, 'Tahlil / Görüntüleme', 'MR Görüntüleme',                      1500.00),
(12, 'Oda (Günlük)',         'Standart Oda (Günlük)',               750.00),
(13, 'Oda (Günlük)',         'VIP Oda (Günlük)',                    1800.00),
(14, 'Oda (Günlük)',         'Yoğun Bakım (Günlük)',                3000.00),
(15, 'İlaç (Kutu)',          'Parol 500mg / Standart Ağrı Kesici',  75.00),
(16, 'İlaç (Kutu)',          'Augmentin 1g / Antibiyotik',          180.00),
(17, 'İlaç (Kutu)',          'Beloc Zok / Kardiyoloji İlacı',       220.00);

-- 1. KİŞİLER (1-8: Hastalar, 9-11: Doktorlar)
INSERT INTO kisiler (kisi_id, tc_kimlik, ad, soyad, dogum_tarihi, cinsiyet, telefon) VALUES
(1,  '12907520331', 'Ahmet',    'Yılmaz',  '1990-05-14', 'Erkek', '5321112233'),
(2,  '24567891234', 'Zeynep',   'Kaya',    '1995-08-22', 'Kadın', '5424445566'),
(3,  '35678901235', 'Mehmet',   'Demir',   '1985-11-03', 'Erkek', '5557778899'),
(4,  '41234567890', 'Ayşe',     'Çelik',   '1992-03-19', 'Kadın', '5332223344'),
(5,  '52345678901', 'Emre',     'Arslan',  '1988-07-08', 'Erkek', '5443334455'),
(6,  '63456789012', 'Fatma',    'Yıldız',  '1979-12-27', 'Kadın', '5056667788'),
(7,  '74567890123', 'Caner',    'Koç',     '2000-01-15', 'Erkek', '5308889900'),
(8,  '85678901234', 'Elif',     'Aydın',   '1998-09-30', 'Kadın', '5419990011'),
(9,  '11111111111', 'Ali Arda', 'Dilek',   '2003-04-10', 'Erkek', '5311001001'),
(10, '22222222222', 'Yusuf',    'Sunav',   '2003-06-15', 'Erkek', '5322002002'),
(11, '33333333333', 'Oktay',    'Sürmeli', '2003-09-20', 'Erkek', '5333003003');

-- 2. HASTALAR (Kalıtım: kisi_id 1-8)
INSERT INTO hastalar (hasta_id, kan_grubu, sigorta_turu) VALUES
(1, 'A Rh+',  'SGK'),
(2, '0 Rh+',  'Özel Sigorta'),
(3, 'B Rh-',  'SGK'),
(4, 'AB Rh+', 'SGK'),
(5, 'A Rh-',  'Ücretli'),
(6, '0 Rh-',  'SGK'),
(7, 'B Rh+',  'Özel Sigorta'),
(8, 'A Rh+',  'SGK');

-- 3. POLİKLİNİKLER (tarife_id -> muayene ücreti)
INSERT INTO poliklinikler (poliklinik_id, poliklinik_adi, kat_bilgisi, aktif_mi, tarife_id) VALUES
(1, 'Kardiyoloji',                '2. Kat', TRUE, 2),
(2, 'Dahiliye (İç Hastalıkları)', '1. Kat', TRUE, 1),
(3, 'Ortopedi',                   'Zemin',  TRUE, 3),
(4, 'Göz Hastalıkları',           '1. Kat', TRUE, 4),
(5, 'Kulak Burun Boğaz',          '2. Kat', TRUE, 4),
(6, 'Nöroloji',                   '3. Kat', TRUE, 4);

-- 4. PERSONELLER (Kalıtım: kisi_id 9-11)
INSERT INTO personeller (personel_id, sicil_no, ise_giris_tarihi, personel_tipi, maas) VALUES
(9,  '1001', '2022-01-15', 'Doktor', 95000.00),
(10, '1002', '2022-03-01', 'Doktor', 95000.00),
(11, '1003', '2022-06-10', 'Doktor', 95000.00);

-- 5. DOKTORLAR (Kalıtım: personel_id 9-11)
INSERT INTO doktorlar (doktor_id, poliklinik_id, unvan, diploma_no) VALUES
(9,  1, 'Dr.', '5001'),
(10, 2, 'Dr.', '5002'),
(11, 3, 'Dr.', '5003');

-- 6. RANDEVULAR
INSERT INTO randevular (randevu_id, hasta_id, doktor_id, randevu_tarihi, randevu_saati, durum) VALUES
(1, 1, 9,  CURRENT_DATE,     '09:30', 'Bekliyor'),
(2, 2, 10, CURRENT_DATE,     '10:30', 'Tamamlandı'),
(3, 3, 11, CURRENT_DATE + 1, '14:00', 'Bekliyor'),
(4, 4, 9,  CURRENT_DATE,     '11:00', 'Tamamlandı'),
(5, 5, 10, CURRENT_DATE + 1, '09:00', 'Bekliyor'),
(6, 6, 11, CURRENT_DATE - 1, '15:30', 'Tamamlandı'),
(7, 7, 10, CURRENT_DATE,     '13:30', 'Tamamlandı'),
(8, 8, 9,  CURRENT_DATE + 2, '10:00', 'Bekliyor');

-- 7. MUAYENELER (Tamamlanan randevulara ait 4 muayene)
INSERT INTO muayeneler (muayene_id, randevu_id, sikayet, bulgular, teshis_aciklamasi, muayene_tarihi) VALUES
(1, 2, 'Baş ağrısı ve yorgunluk şikayeti.',        'Kan basıncı 130/85 mmHg, nabız 88/dk.',        'Hipertansiyon şüphesi — ilaç başlandı.',         CURRENT_DATE),
(2, 4, 'Göğüs sıkışması ve çarpıntı.',             'EKG sinüs taşikardisi, tansiyon 140/90 mmHg.', 'Aritmi değerlendirmesi — kardiyoloji takibi.',   CURRENT_DATE),
(3, 6, 'Sağ dizde şişlik ve yürümede zorluk.',     'Eklem aralığında daralma, hassasiyet mevcut.', 'Menisküs yırtığı şüphesi — MR istendi.',         CURRENT_DATE - 1),
(4, 7, 'Boğaz ağrısı ve yüksek ateş.',             'Tonsiller hiperemik, ateş 38.4 C.',            'Akut tonsillit — antibiyotik tedavisi.',         CURRENT_DATE);

-- 8. DOKTOR NÖBETLERİ
INSERT INTO doktor_nobetleri (nobet_id, personel_id, nobet_tarihi, baslangic_saati, bitis_saati) VALUES
(1, 9,  CURRENT_DATE,     '08:00', '16:00'),
(2, 10, CURRENT_DATE,     '16:00', '00:00'),
(3, 11, CURRENT_DATE + 1, '08:00', '16:00'),
(4, 9,  CURRENT_DATE + 2, '00:00', '08:00'),
(5, 10, CURRENT_DATE + 3, '08:00', '16:00');

-- 9. İLAÇLAR (tarife_id -> kutu fiyatı)
INSERT INTO ilaclar (ilac_id, ilac_adi, barkod, etken_madde, kullanim_sekli, tarife_id) VALUES
(1,  'Parol 500mg',      '8699546010011', 'Parasetamol',                   'Tok karnına ağızdan',     15),
(2,  'Augmentin 1g',     '8699522090018', 'Amoksisilin + Klavulanik Asit', '12 saatte bir tok',       16),
(3,  'Coraspin 100mg',   '8699546040018', 'Asetilsalisilik Asit',          'Günde 1 kez tok',         15),
(4,  'Deximol 500mg',    '8699514010029', 'Parasetamol + Klorfeniramin',   '8 saatte bir',            15),
(5,  'Dikloron 50mg',    '8699541010015', 'Diklofenak Sodyum',             'Tok karnına',             15),
(6,  'Nurofen 400mg',    '8699578010012', 'İbuprofen',                     'Tok karnına',             15),
(7,  'Majezik 100mg',    '8699569010034', 'Flurbiprofen',                  'Günde 2 kez tok',         15),
(8,  'Lansor 30mg',      '8699569020045', 'Lansoprazol',                   'Sabah aç karnına',        15),
(9,  'Beloc Zok 50mg',   '8699786030019', 'Metoprolol Süksinat',           'Sabah 1 kez',             17),
(10, 'Ventolin İnhaler', '8699522520021', 'Salbutamol',                    'Nefes darlığında 2 puf',  16),
(11, 'Dolorex 50mg',     '8699514090088', 'Diklofenak Potasyum',           'Ağrı olduğunda tok',      15),
(12, 'Arveles 25mg',     '8699832010052', 'Deksketoprofen',                'Günde en fazla 3 kez',    15);

-- 10. REÇETELER
INSERT INTO receteler (recete_id, muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi) VALUES
(1, 1, 'RX202611241001', CURRENT_DATE,     7),
(2, 2, 'RX202611241002', CURRENT_DATE,     10),
(3, 3, 'RX202611231003', CURRENT_DATE - 1, 14),
(4, 4, 'RX202611241004', CURRENT_DATE,     7);

-- 11. REÇETE İLAÇLARI (N:M Ara Tablo)
INSERT INTO recete_ilaclari (id, recete_id, ilac_id, doz, kutu_adedi, kullanim_suresi) VALUES
(1, 1, 1, '1x2 (sabah/akşam)',   2, 7),
(2, 2, 9, '1x1 (sabah)',         1, 30),
(3, 2, 3, '1x1 (tok)',           1, 30),
(4, 3, 5, '2x1 (tok)',           1, 10),
(5, 4, 2, '2x1 (12 saatte bir)', 1, 7),
(6, 4, 7, '2x1 (tok)',           1, 5);

-- 12. TAHLİL SONUÇLARI (tarife_id -> tahlil ücreti)
INSERT INTO tahlil_sonuclari (tahlil_id, muayene_id, tahlil_turu, istek_tarihi, sonuc_degeri, referans_araligi, durum, tarife_id) VALUES
(1, 1, 'Tam Kan',   CURRENT_DATE,     '8200 /µL',          '4000-11000 /µL', 'Sonuçlandı', 5),
(2, 2, 'EKG',       CURRENT_DATE,     'Sinüs Taşikardisi', '60-100 /dk',     'Sonuçlandı', 8),
(3, 2, 'Biyokimya', CURRENT_DATE,     'Troponin < 0.01',   '0-0.04 ng/mL',   'Sonuçlandı', 6),
(4, 3, 'MR',        CURRENT_DATE - 1, 'Grade 2 Menisküs',  'Normal',         'Sonuçlandı', 11),
(5, 3, 'Röntgen',   CURRENT_DATE - 1, 'Kırık yok',         'Normal',         'Sonuçlandı', 9),
(6, 4, 'Tam Kan',   CURRENT_DATE,     NULL,                '4000-11000 /µL', 'İstendi',    5);

-- 13. ODALAR (tarife_id -> günlük oda ücreti)
INSERT INTO odalar (oda_id, oda_numarasi, kat, oda_tipi, gunluk_ucret, tarife_id) VALUES
(1, '101',  '1. Kat', 'Standart',    750.00,  12),
(2, '102',  '1. Kat', 'Standart',    750.00,  12),
(3, '201',  '2. Kat', 'VIP',         1800.00, 13),
(4, '202',  '2. Kat', 'VIP',         1800.00, 13),
(5, 'YB-1', 'Zemin',  'Yoğun Bakım', 3000.00, 14),
(6, 'YB-2', 'Zemin',  'Yoğun Bakım', 3000.00, 14);

-- 14. YATAKLAR (Yatak 1 ve Yatak 6 şu an aktif yatış nedeniyle DOLU)
INSERT INTO yataklar (yatak_id, oda_id, yatak_numarasi, dolu_mu) VALUES
(1, 1, 'Y-1', TRUE),
(2, 1, 'Y-2', FALSE),
(3, 2, 'Y-1', FALSE),
(4, 2, 'Y-2', FALSE),
(5, 3, 'Y-1', FALSE),
(6, 4, 'Y-1', TRUE),
(7, 5, 'Y-1', FALSE),
(8, 6, 'Y-1', FALSE);

-- 15. YATIŞ KAYITLARI
INSERT INTO yatis_kayitlari (yatis_id, hasta_id, yatak_id, sorumlu_doktor_id, giris_tarihi, cikis_tarihi) VALUES
(1, 1, 1, 9,  CURRENT_DATE - 3, NULL),
(2, 3, 5, 11, CURRENT_DATE - 5, CURRENT_DATE),
(3, 5, 6, 10, CURRENT_DATE - 2, NULL),
(4, 6, 7, 9,  CURRENT_DATE - 4, CURRENT_DATE - 2);

-- 16. FATURALAR
INSERT INTO faturalar (fatura_id, hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi) VALUES
(1, 2, 1,    NULL, 850.00,  'Ödendi',   CURRENT_DATE),
(2, 1, NULL, 1,    2250.00, 'Ödenmedi', CURRENT_DATE),
(3, 3, NULL, 2,    9000.00, 'Ödendi',   CURRENT_DATE),
(4, 4, 2,    NULL, 1395.00, 'Ödendi',   CURRENT_DATE),
(5, 6, 3,    4,    8475.00, 'Ödenmedi', CURRENT_DATE - 1),
(6, 7, 4,    NULL, 1005.00, 'Ödendi',   CURRENT_DATE);

-- =============================================================================
-- SEQUENCE (OTOMATİK ARTAN ID) SENKRONİZASYONU
-- =============================================================================
SELECT setval(pg_get_serial_sequence('hizmet_tarifeleri','tarife_id'),     (SELECT MAX(tarife_id)     FROM hizmet_tarifeleri));
SELECT setval(pg_get_serial_sequence('kisiler',          'kisi_id'),       (SELECT MAX(kisi_id)       FROM kisiler));
SELECT setval(pg_get_serial_sequence('poliklinikler',    'poliklinik_id'), (SELECT MAX(poliklinik_id) FROM poliklinikler));
SELECT setval(pg_get_serial_sequence('randevular',       'randevu_id'),    (SELECT MAX(randevu_id)    FROM randevular));
SELECT setval(pg_get_serial_sequence('muayeneler',       'muayene_id'),    (SELECT MAX(muayene_id)    FROM muayeneler));
SELECT setval(pg_get_serial_sequence('doktor_nobetleri', 'nobet_id'),      (SELECT MAX(nobet_id)      FROM doktor_nobetleri));
SELECT setval(pg_get_serial_sequence('ilaclar',          'ilac_id'),       (SELECT MAX(ilac_id)       FROM ilaclar));
SELECT setval(pg_get_serial_sequence('receteler',        'recete_id'),     (SELECT MAX(recete_id)     FROM receteler));
SELECT setval(pg_get_serial_sequence('recete_ilaclari',  'id'),            (SELECT MAX(id)            FROM recete_ilaclari));
SELECT setval(pg_get_serial_sequence('tahlil_sonuclari', 'tahlil_id'),     (SELECT MAX(tahlil_id)     FROM tahlil_sonuclari));
SELECT setval(pg_get_serial_sequence('odalar',           'oda_id'),        (SELECT MAX(oda_id)        FROM odalar));
SELECT setval(pg_get_serial_sequence('yataklar',         'yatak_id'),      (SELECT MAX(yatak_id)      FROM yataklar));
SELECT setval(pg_get_serial_sequence('yatis_kayitlari',  'yatis_id'),      (SELECT MAX(yatis_id)      FROM yatis_kayitlari));
SELECT setval(pg_get_serial_sequence('faturalar',        'fatura_id'),     (SELECT MAX(fatura_id)     FROM faturalar));
