-- Tabloları temizleme
TRUNCATE TABLE
    faturalar, yatis_kayitlari, yataklar, odalar,
    tahlil_sonuclari, recete_ilaclari, receteler, ilaclar,
    doktor_nobetleri, muayeneler, randevular,
    doktorlar, personeller, poliklinikler,
    hastalar, kisiler, hizmet_tarifeleri
RESTART IDENTITY CASCADE;

-- Hizmet ve Fiyat Tarifesi
INSERT INTO hizmet_tarifeleri (tarife_id, kategori, hizmet_adi, birim_fiyat) VALUES
-- Muayene Tarifeleri (8 Poliklinik)
(1,  'Muayene',              'Kardiyoloji Muayenesi',                       600.00),
(2,  'Muayene',              'Dahiliye (İç Hastalıkları) Muayenesi',        450.00),
(3,  'Muayene',              'Ortopedi Muayenesi',                          550.00),
(4,  'Muayene',              'Göz Hastalıkları Muayenesi',                  500.00),
(5,  'Muayene',              'Kulak Burun Boğaz Muayenesi',                 500.00),
(6,  'Muayene',              'Nöroloji Muayenesi',                          550.00),
(7,  'Muayene',              'Üroloji Muayenesi',                           600.00),
(8,  'Muayene',              'Kadın Hastalıkları ve Doğum Muayenesi',       650.00),
-- Tahlil / Görüntüleme Tarifeleri (10 Adet)
(9,  'Tahlil / Görüntüleme', 'Tam Kan Sayımı',                              250.00),
(10, 'Tahlil / Görüntüleme', 'Biyokimya Paneli',                            300.00),
(11, 'Tahlil / Görüntüleme', 'İdrar Tahlili',                               150.00),
(12, 'Tahlil / Görüntüleme', 'Hormon Paneli',                               450.00),
(13, 'Tahlil / Görüntüleme', 'EKG',                                         200.00),
(14, 'Tahlil / Görüntüleme', 'Röntgen',                                     350.00),
(15, 'Tahlil / Görüntüleme', 'Ultrason',                                    500.00),
(16, 'Tahlil / Görüntüleme', 'Ekokardiyografi (EKO)',                       650.00),
(17, 'Tahlil / Görüntüleme', 'BT (Tomografi)',                             1100.00),
(18, 'Tahlil / Görüntüleme', 'MR Görüntüleme',                             1500.00),
-- Oda Tarifeleri (3 Tip)
(19, 'Oda (Günlük)',         'Standart Oda (Günlük)',                       750.00),
(20, 'Oda (Günlük)',         'VIP Oda (Günlük)',                           1800.00),
(21, 'Oda (Günlük)',         'Yoğun Bakım (Günlük)',                       3000.00),
-- İlaç (Kutu) Tarifeleri (9 Adet)
(22, 'İlaç (Kutu)',          'Parol 500mg',                                  75.00),
(23, 'İlaç (Kutu)',          'Augmentin 1g',                                180.00),
(24, 'İlaç (Kutu)',          'Beloc Zok 50mg',                              220.00),
(25, 'İlaç (Kutu)',          'Majezik 100mg',                               110.00),
(26, 'İlaç (Kutu)',          'Coraspin 100mg',                               65.00),
(27, 'İlaç (Kutu)',          'Nexium 40mg',                                 160.00),
(28, 'İlaç (Kutu)',          'Nurofen Cold',                                125.00),
(29, 'İlaç (Kutu)',          'Ventolin İnhaler',                            190.00),
(30, 'İlaç (Kutu)',          'Arveles 25mg',                                 95.00);

-- Kişiler
INSERT INTO kisiler (kisi_id, tc_kimlik, ad, soyad, dogum_tarihi, cinsiyet, telefon) VALUES
-- 12 Hasta
(1,  '12907520331', 'Ahmet',     'Yılmaz',    '1990-05-14', 'Erkek', '5321112233'),
(2,  '24567891234', 'Zeynep',    'Kaya',      '1995-08-22', 'Kadın', '5424445566'),
(3,  '35678901235', 'Mehmet',    'Demir',     '1985-11-03', 'Erkek', '5557778899'),
(4,  '41234567890', 'Ayşe',      'Çelik',     '1992-03-19', 'Kadın', '5332223344'),
(5,  '52345678901', 'Emre',      'Arslan',    '1988-07-08', 'Erkek', '5443334455'),
(6,  '63456789012', 'Fatma',     'Yıldız',    '1979-12-27', 'Kadın', '5056667788'),
(7,  '74567890123', 'Caner',     'Koç',       '2000-01-15', 'Erkek', '5308889900'),
(8,  '85678901234', 'Elif',      'Aydın',     '1998-09-30', 'Kadın', '5419990011'),
(9,  '91234567811', 'Burak',     'Şahin',     '1983-04-21', 'Erkek', '5351234567'),
(10, '92345678922', 'Selin',     'Öztürk',    '1996-06-11', 'Kadın', '5462345678'),
(11, '93456789033', 'Kemal',     'Yıkar',     '1975-02-18', 'Erkek', '5073456789'),
(12, '94567890144', 'Merve',     'Aksoy',     '1991-10-05', 'Kadın', '5384567890'),
-- 16 Doktor (Her 8 polikliniğe 2'şer doktor; ilk 3 ekip doktoru korunmuştur)
(13, '11111111111', 'Ali Arda',  'Dilek',     '1994-04-10', 'Erkek', '5311001001'),
(14, '22222222222', 'Yusuf',     'Sunav',     '1995-06-15', 'Erkek', '5322002002'),
(15, '33333333333', 'Oktay',     'Sürmeli',   '1993-09-20', 'Erkek', '5333003003'),
(16, '11111111112', 'Hakan',     'Karahan',   '1980-02-14', 'Erkek', '5311001002'),
(17, '22222222223', 'Deniz',     'Acar',      '1984-11-05', 'Kadın', '5322002003'),
(18, '33333333334', 'Serkan',    'Yalçın',    '1978-07-19', 'Erkek', '5333003004'),
(19, '44444444441', 'Leyla',     'Erdoğan',   '1982-03-25', 'Kadın', '5344004001'),
(20, '44444444442', 'Murat',     'Kılıç',     '1986-08-12', 'Erkek', '5344004002'),
(21, '55555555551', 'Cem',       'Özkan',     '1981-01-30', 'Erkek', '5355005001'),
(22, '55555555552', 'Buse',      'Polat',     '1989-05-17', 'Kadın', '5355005002'),
(23, '66666666661', 'Tarık',     'Güneş',     '1976-12-09', 'Erkek', '5366006001'),
(24, '66666666662', 'Pınar',     'Kurt',      '1987-04-03', 'Kadın', '5366006002'),
(25, '77777777771', 'Ali',       'Ancak',     '1983-10-22', 'Erkek', '5377007001'),
(26, '77777777772', 'Gökhan',    'Bozkurt',   '1979-06-28', 'Erkek', '5377007002'),
(27, '88888888881', 'Ebru',      'Taş',       '1985-09-14', 'Kadın', '5388008001'),
(28, '88888888882', 'Gizem',     'Bulut',     '1990-02-07', 'Kadın', '5388008002'),
-- 10 Diğer Personel (Hemşire, Sekreter, Teknisyen, İdari Personel, Güvenlik)
(29, '61000000001', 'Ayşe',      'Kar',       '1993-05-12', 'Kadın', '5411001001'),
(30, '61000000002', 'Gamze',     'Doğan',     '1995-08-23', 'Kadın', '5411001002'),
(31, '61000000003', 'Tuğba',     'Sarı',      '1991-11-04', 'Kadın', '5411001003'),
(32, '61000000004', 'Melis',     'Kaplan',    '1997-02-19', 'Kadın', '5411001004'),
(33, '61000000005', 'Seda',      'Işık',      '1994-07-15', 'Kadın', '5422002001'),
(34, '61000000006', 'Oğuz',      'Yaman',     '1992-03-28', 'Erkek', '5422002002'),
(35, '61000000007', 'Kaan',      'Çetin',     '1989-10-10', 'Erkek', '5433003001'),
(36, '61000000008', 'Derya',     'Ünal',      '1996-01-25', 'Kadın', '5433003002'),
(37, '61000000009', 'Volkan',    'Aktaş',     '1984-06-06', 'Erkek', '5444004001'),
(38, '61000000010', 'Hasan',     'Kaya',      '1987-12-18', 'Erkek', '5455005001');

-- Hastalar
INSERT INTO hastalar (hasta_id, kan_grubu, sigorta_turu) VALUES
(1,  'A Rh+',  'SGK'),
(2,  '0 Rh+',  'Özel Sigorta'),
(3,  'B Rh-',  'SGK'),
(4,  'AB Rh+', 'SGK'),
(5,  'A Rh-',  'Ücretli'),
(6,  '0 Rh-',  'SGK'),
(7,  'B Rh+',  'Özel Sigorta'),
(8,  'A Rh+',  'SGK'),
(9,  '0 Rh+',  'SGK'),
(10, 'AB Rh-', 'Özel Sigorta'),
(11, 'B Rh+',  'SGK'),
(12, 'A Rh+',  'Ücretli');

-- Poliklinikler
INSERT INTO poliklinikler (poliklinik_id, poliklinik_adi, kat_bilgisi, aktif_mi, tarife_id) VALUES
(1, 'Kardiyoloji',                   '2. Kat', TRUE, 1),
(2, 'Dahiliye (İç Hastalıkları)',    '1. Kat', TRUE, 2),
(3, 'Ortopedi',                      'Zemin',  TRUE, 3),
(4, 'Göz Hastalıkları',              '1. Kat', TRUE, 4),
(5, 'Kulak Burun Boğaz',             '2. Kat', TRUE, 5),
(6, 'Nöroloji',                      '3. Kat', TRUE, 6),
(7, 'Üroloji',                       '2. Kat', TRUE, 7),
(8, 'Kadın Hastalıkları ve Doğum',   '3. Kat', TRUE, 8);

-- Personeller
INSERT INTO personeller (personel_id, sicil_no, ise_giris_tarihi, personel_tipi, maas) VALUES
-- 16 Doktor
(13, '1001', '2022-01-15', 'Doktor', 115000.00),
(14, '1002', '2022-03-01', 'Doktor', 110000.00),
(15, '1003', '2022-06-10', 'Doktor', 112000.00),
(16, '1004', '2018-09-01', 'Doktor', 145000.00),
(17, '1005', '2020-02-15', 'Doktor', 120000.00),
(18, '1006', '2017-05-20', 'Doktor', 140000.00),
(19, '1007', '2019-11-01', 'Doktor', 125000.00),
(20, '1008', '2021-04-12', 'Doktor', 105000.00),
(21, '1009', '2019-07-08', 'Doktor', 128000.00),
(22, '1010', '2023-01-10', 'Doktor', 98000.00),
(23, '1011', '2016-03-14', 'Doktor', 150000.00),
(24, '1012', '2021-09-01', 'Doktor', 115000.00),
(25, '1013', '2020-06-15', 'Doktor', 125000.00),
(26, '1014', '2018-04-01', 'Doktor', 135000.00),
(27, '1015', '2019-08-20', 'Doktor', 130000.00),
(28, '1016', '2022-10-01', 'Doktor', 108000.00),
-- 10 Diğer Personel
(29, '2001', '2021-02-01', 'Hemşire',           52000.00),
(30, '2002', '2022-05-15', 'Hemşire',           50000.00),
(31, '2003', '2020-08-10', 'Hemşire',           54000.00),
(32, '2004', '2023-03-01', 'Hemşire',           48000.00),
(33, '2005', '2021-06-15', 'Sekreter',          42000.00),
(34, '2006', '2022-09-01', 'Sekreter',          41000.00),
(35, '2007', '2019-04-12', 'Teknisyen',         55000.00),
(36, '2008', '2022-11-20', 'Teknisyen',         53000.00),
(37, '2009', '2018-01-10', 'İdari Personel',    58000.00),
(38, '2010', '2020-10-05', 'Güvenlik / Destek', 39000.00);

-- Doktorlar
INSERT INTO doktorlar (doktor_id, poliklinik_id, unvan, diploma_no) VALUES
(13, 1, 'Dr.',       '5001'), -- Kardiyoloji 1
(16, 1, 'Prof. Dr.', '5004'), -- Kardiyoloji 2
(14, 2, 'Dr.',       '5002'), -- Dahiliye 1
(17, 2, 'Uzm. Dr.',  '5005'), -- Dahiliye 2
(15, 3, 'Dr.',       '5003'), -- Ortopedi 1
(18, 3, 'Prof. Dr.', '5006'), -- Ortopedi 2
(19, 4, 'Doç. Dr.',  '5007'), -- Göz Hastalıkları 1
(20, 4, 'Uzm. Dr.',  '5008'), -- Göz Hastalıkları 2
(21, 5, 'Doç. Dr.',  '5009'), -- KBB 1
(22, 5, 'Uzm. Dr.',  '5010'), -- KBB 2
(23, 6, 'Prof. Dr.', '5011'), -- Nöroloji 1
(24, 6, 'Uzm. Dr.',  '5012'), -- Nöroloji 2
(25, 7, 'Doç. Dr.',  '5013'), -- Üroloji 1
(26, 7, 'Uzm. Dr.',  '5014'), -- Üroloji 2
(27, 8, 'Doç. Dr.',  '5015'), -- Kadın Doğum 1
(28, 8, 'Uzm. Dr.',  '5016'); -- Kadın Doğum 2

-- Randevular
INSERT INTO randevular (randevu_id, hasta_id, doktor_id, randevu_tarihi, randevu_saati, durum) VALUES
(1,  2,  14, CURRENT_DATE,     '09:30', 'Tamamlandı'),
(2,  4,  13, CURRENT_DATE,     '10:30', 'Tamamlandı'),
(3,  6,  15, CURRENT_DATE - 1, '11:00', 'Tamamlandı'),
(4,  7,  21, CURRENT_DATE,     '13:30', 'Tamamlandı'),
(5,  9,  23, CURRENT_DATE - 1, '14:00', 'Tamamlandı'),
(6,  10, 27, CURRENT_DATE,     '15:00', 'Tamamlandı'),
(7,  11, 25, CURRENT_DATE,     '11:30', 'Tamamlandı'),
(8,  12, 19, CURRENT_DATE - 1, '10:00', 'Tamamlandı'),
(9,  1,  13, CURRENT_DATE + 1, '09:00', 'Bekliyor'),
(10, 3,  15, CURRENT_DATE + 1, '14:00', 'Bekliyor'),
(11, 5,  17, CURRENT_DATE + 1, '10:30', 'Bekliyor'),
(12, 8,  16, CURRENT_DATE + 2, '11:00', 'Bekliyor'),
(13, 1,  24, CURRENT_DATE + 2, '15:30', 'Bekliyor'),
(14, 3,  20, CURRENT_DATE,     '16:00', 'İptal');

-- Muayeneler
INSERT INTO muayeneler (muayene_id, randevu_id, sikayet, bulgular, teshis_aciklamasi, muayene_tarihi) VALUES
(1, 1, 'Baş ağrısı ve halsizlik şikayeti.',            'Kan basıncı 135/85 mmHg, nabız 86/dk.',            'Hipertansiyon takibi — ilaç düzenlendi.',           CURRENT_DATE),
(2, 2, 'Göğüs sıkışması ve eforla çarpıntı.',          'EKG sinüs taşikardisi, tansiyon 140/90 mmHg.',     'Aritmi değerlendirmesi — kardiyoloji kontrolü.',    CURRENT_DATE),
(3, 3, 'Sağ dizde şişlik ve yürümede ağrı.',           'Eklem aralığında hassasiyet ve sıvı artışı.',      'Menisküs yırtığı şüphesi — MR ve istirahat.',       CURRENT_DATE - 1),
(4, 4, 'Boğaz ağrısı, yutkunma güçlüğü ve ateş.',      'Tonsiller hiperemik, ateş 38.4 C.',                'Akut tonsillit — antibiyotik tedavisi.',            CURRENT_DATE),
(5, 5, 'Tekrarlayan şiddetli migren atakları.',        'Nörolojik muayene doğal, ışık hassasiyeti var.',   'Auralı migren — beyin BT ve medikal tedavi.',       CURRENT_DATE - 1),
(6, 6, 'Rutin gebelik kontrolü ve karın ağrısı.',      'Genel durum iyi, vital bulgular stabil.',          'Normal gebelik izlemi — hormon ve ultrason.',       CURRENT_DATE),
(7, 7, 'Böbrek bölgesinde yan ağrısı ve yanma.',       'Kostovertebral açı hassasiyeti pozitif.',          'Nefrolitiazis (böbrek taşı) takibi.',               CURRENT_DATE),
(8, 8, 'Uzağı bulanık görme ve göz yorgunluğu.',       'Sağ -1.25, Sol -1.50 miyopi saptandı.',            'Miyopi — gözlük reçetesi düzenlendi.',              CURRENT_DATE - 1);

-- Doktor Nöbetleri
INSERT INTO doktor_nobetleri (nobet_id, personel_id, nobet_tarihi, baslangic_saati, bitis_saati) VALUES
(1,  13, CURRENT_DATE,     '08:00', '16:00'),
(2,  14, CURRENT_DATE,     '16:00', '00:00'),
(3,  15, CURRENT_DATE + 1, '08:00', '16:00'),
(4,  16, CURRENT_DATE + 1, '16:00', '00:00'),
(5,  17, CURRENT_DATE + 2, '00:00', '08:00'),
(6,  19, CURRENT_DATE + 2, '08:00', '16:00'),
(7,  21, CURRENT_DATE + 3, '08:00', '16:00'),
(8,  23, CURRENT_DATE + 3, '16:00', '00:00'),
(9,  25, CURRENT_DATE + 4, '08:00', '16:00'),
(10, 27, CURRENT_DATE + 4, '16:00', '00:00');

-- İlaçlar
INSERT INTO ilaclar (ilac_id, ilac_adi, barkod, etken_madde, kullanim_sekli, tarife_id) VALUES
(1,  'Parol 500mg',         '8699540010011', 'Parasetamol',         'Ağızdan (Tok)',  22),
(2,  'Augmentin 1g',        '8699522090125', 'Amoksisilin',         'Ağızdan (Tok)',  23),
(3,  'Beloc Zok 50mg',      '8699786030042', 'Metoprolol',          'Ağızdan (Sabah)',24),
(4,  'Majezik 100mg',       '8699514010099', 'Flurbiprofen',        'Ağızdan (Tok)',  25),
(5,  'Coraspin 100mg',      '8699546010101', 'Asetilsalisilik Asit','Ağızdan (Tok)',  26),
(6,  'Nexium 40mg',         '8699786010202', 'Esomeprazol',         'Ağızdan (Aç)',   27),
(7,  'Nurofen Cold',        '8699555010303', 'İbuprofen',           'Ağızdan (Tok)',  28),
(8,  'Ventolin İnhaler',    '8699522050404', 'Salbutamol',          'İnhalasyon',     29),
(9,  'Arveles 25mg',        '8699832010505', 'Deksketoprofen',      'Ağızdan (Tok)',  30),
(10, 'Aferin Forte',        '8699514020606', 'Parasetamol + Klor.', 'Ağızdan (Tok)',  22),
(11, 'Klamoks BID 1g',      '8699570090707', 'Amoksisilin + Klav.', 'Ağızdan (Tok)',  23),
(12, 'Dolorex 50mg',        '8699540030808', 'Diklofenak Potasyum', 'Ağızdan (Tok)',  25);

-- Reçeteler
INSERT INTO receteler (recete_id, muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi) VALUES
(1, 1, 'REC-2026-1001', CURRENT_DATE,     7),
(2, 2, 'REC-2026-1002', CURRENT_DATE,     14),
(3, 3, 'REC-2026-1003', CURRENT_DATE - 1, 7),
(4, 4, 'REC-2026-1004', CURRENT_DATE,     5),
(5, 5, 'REC-2026-1005', CURRENT_DATE - 1, 10),
(6, 6, 'REC-2026-1006', CURRENT_DATE,     10),
(7, 7, 'REC-2026-1007', CURRENT_DATE,     7),
(8, 8, 'REC-2026-1008', CURRENT_DATE - 1, 7);

-- Reçete İlaçları
INSERT INTO recete_ilaclari (id, recete_id, ilac_id, doz, kutu_adedi, kullanim_suresi) VALUES
(1,  1, 1, '500 mg',  2, 7),
(2,  1, 6, '40 mg',   1, 14),
(3,  2, 3, '50 mg',   1, 30),
(4,  2, 5, '100 mg',  1, 30),
(5,  3, 4, '100 mg',  2, 10),
(6,  3, 6, '40 mg',   1, 10),
(7,  4, 2, '1000 mg', 2, 7),
(8,  4, 1, '500 mg',  1, 5),
(9,  5, 9, '25 mg',   2, 7),
(10, 6, 1, '500 mg',  1, 5),
(11, 7, 12,'50 mg',   1, 7),
(12, 7, 2, '1000 mg', 1, 7);

-- Tahlil Sonuçları
INSERT INTO tahlil_sonuclari (tahlil_id, muayene_id, tahlil_turu, istek_tarihi, sonuc_degeri, referans_araligi, durum, tarife_id) VALUES
(1,  1, 'Tam Kan',               CURRENT_DATE,     'HGB: 13.8 g/dL',         'WBC: 4.5-11.0 / HGB: 12-16 g/dL', 'Sonuçlandı', 9),
(2,  1, 'Biyokimya',             CURRENT_DATE,     'Glukoz: 94 mg/dL',       'Glukoz: 70-100 mg/dL',            'Sonuçlandı', 10),
(3,  2, 'EKG',                   CURRENT_DATE,     'Sinüs taşikardisi',      NULL,                              'Sonuçlandı', 13),
(4,  2, 'Ekokardiyografi (EKO)', CURRENT_DATE,     'EF %60, kapaklar doğal', NULL,                              'Sonuçlandı', 16),
(5,  3, 'MR',                    CURRENT_DATE - 1, 'Medial menisküs 2. evre',NULL,                              'Sonuçlandı', 18),
(6,  3, 'Röntgen',               CURRENT_DATE - 1, 'Kemik kırığı izlenmedi', NULL,                              'Sonuçlandı', 14),
(7,  4, 'Tam Kan',               CURRENT_DATE,     'WBC: 13.4 (Yüksek)',     'WBC: 4.5-11.0 / HGB: 12-16 g/dL', 'Sonuçlandı', 9),
(8,  5, 'BT (Tomografi)',        CURRENT_DATE - 1, 'Kranial BT doğal',       NULL,                              'Sonuçlandı', 17),
(9,  6, 'Hormon Paneli',         CURRENT_DATE,     'TSH: 2.1 mIU/L',         'TSH: 0.4-4.0 mIU/L',              'Sonuçlandı', 12),
(10, 6, 'Ultrason',              CURRENT_DATE,     'Fetal kalp atımı doğal', NULL,                              'Sonuçlandı', 15),
(11, 7, 'İdrar Tahlili',         CURRENT_DATE,     'Eritrosit (+)',          'pH: 4.5-8.0, Protein: Negatif',   'Sonuçlandı', 11),
(12, 7, 'Ultrason',              CURRENT_DATE,     'Sol böbrekte 4mm taş',   NULL,                              'Sonuçlandı', 15);

-- Odalar
INSERT INTO odalar (oda_id, oda_numarasi, kat, oda_tipi, gunluk_ucret, tarife_id) VALUES
(1, '101', '1. Kat', 'Standart',     750.00, 19),
(2, '102', '1. Kat', 'Standart',     750.00, 19),
(3, '103', '1. Kat', 'Standart',     750.00, 19),
(4, '201', '2. Kat', 'VIP',         1800.00, 20),
(5, '202', '2. Kat', 'VIP',         1800.00, 20),
(6, '301', '3. Kat', 'Yoğun Bakım', 3000.00, 21),
(7, '302', '3. Kat', 'Yoğun Bakım', 3000.00, 21),
(8, '104', '1. Kat', 'Standart',     750.00, 19);

-- Yataklar
INSERT INTO yataklar (yatak_id, oda_id, yatak_numarasi, dolu_mu) VALUES
(1,  1, 'Y-1', TRUE),
(2,  1, 'Y-2', FALSE),
(3,  2, 'Y-1', FALSE),
(4,  2, 'Y-2', FALSE),
(5,  3, 'Y-1', FALSE),
(6,  4, 'Y-1', TRUE),
(7,  5, 'Y-1', FALSE),
(8,  6, 'Y-1', FALSE),
(9,  7, 'Y-1', TRUE),
(10, 8, 'Y-1', FALSE),
(11, 8, 'Y-2', FALSE),
(12, 3, 'Y-2', FALSE);

-- Yatış Kayıtları
INSERT INTO yatis_kayitlari (yatis_id, hasta_id, yatak_id, sorumlu_doktor_id, giris_tarihi, cikis_tarihi) VALUES
(1, 1,  1, 13, CURRENT_DATE - 3, NULL),             -- Aktif (Standart 3 gün = 2250)
(2, 3,  5, 15, CURRENT_DATE - 5, CURRENT_DATE),     -- Taburcu (Standart 5 gün = 3750)
(3, 5,  6, 14, CURRENT_DATE - 2, NULL),             -- Aktif (VIP 2 gün = 3600)
(4, 6,  8, 15, CURRENT_DATE - 4, CURRENT_DATE - 2), -- Taburcu (Yoğun Bakım 2 gün = 6000) + Muayene 3!
(5, 9,  9, 23, CURRENT_DATE - 1, NULL),             -- Aktif (Yoğun Bakım 1 gün = 3000) + Muayene 5!
(6, 11, 7, 25, CURRENT_DATE - 2, CURRENT_DATE);     -- Taburcu (VIP 2 gün = 3600) + Muayene 7!

-- Faturalar
TRUNCATE TABLE faturalar RESTART IDENTITY CASCADE;

INSERT INTO faturalar (fatura_id, hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi) VALUES
(1,  2,  1,    NULL, 1310.00, 'Ödendi',   CURRENT_DATE),     -- 450 + 250 + 300 + (2*75+160)
(2,  4,  2,    NULL, 1735.00, 'Ödendi',   CURRENT_DATE),     -- 600 + 200 + 650 + (220+65)
(3,  6,  3,    4,    8780.00, 'Ödenmedi', CURRENT_DATE - 1), -- 550 + 1500 + 350 + (2*110+160) + 6000
(4,  7,  4,    NULL, 1185.00, 'Ödendi',   CURRENT_DATE),     -- 500 + 250 + (2*180+75)
(5,  9,  5,    5,    4840.00, 'Ödenmedi', CURRENT_DATE - 1), -- 550 + 1100 + (2*95) + 3000
(6,  10, 6,    NULL, 1675.00, 'Ödendi',   CURRENT_DATE),     -- 650 + 450 + 500 + 75
(7,  11, 7,    6,    5140.00, 'Ödenmedi', CURRENT_DATE),     -- 600 + 150 + 500 + (110+180) + 3600
(8,  12, 8,    NULL,  500.00, 'Ödendi',   CURRENT_DATE - 1), -- 500
(9,  1,  NULL, 1,    2250.00, 'Ödenmedi', CURRENT_DATE),     -- 3 * 750
(10, 3,  NULL, 2,    3750.00, 'Ödendi',   CURRENT_DATE);     -- 5 * 750

-- Otomatik Artan ID Senkronizasyonu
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
