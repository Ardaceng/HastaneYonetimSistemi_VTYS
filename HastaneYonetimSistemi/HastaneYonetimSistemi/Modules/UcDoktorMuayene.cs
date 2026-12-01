using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    public class UcDoktorMuayene : UserControl
    {
        // =========================================================================
        // 1. GEÇİCİ VERİLER
        // =========================================================================
        private DataTable dtMuayeneler;     // muayeneler
        private DataTable dtReceteler;      // receteler (muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi)
        private DataTable dtReceteIlaclari; // recete_ilaclari (seçili muayene / reçete)
        private DataTable dtTahliller;      // tahlil_sonuclari (seçili muayene)
        private DataTable dtIlaclar;        // ilaclar (sabit liste)

        private int seciliMuayeneId = -1;
        private int seciliRandevuId = -1;

        private DataGridView dgvMuayeneler, dgvReceteIlac, dgvTahlil;
        private TabControl tabAlt;
        private TextBox txtAra;

        // Muayene formu
        private ComboBox cmbRandevu;
        private TextBox txtSikayet, txtBulgular, txtTeshis;
        private Label lblMuayeneTarihi;

        // Reçete formu
        private Label lblBarkod;
        private TextBox txtGecerlilikSuresi, txtDoz, txtKutuAdedi, txtKullanimSuresi;
        private ComboBox cmbIlac;

        // Tahlil formu
        private ComboBox cmbTahlilTuru, cmbTahlilDurum;
        private DateTimePicker dtpTahlilIstek;
        private TextBox txtSonucDegeri, txtReferansAraligi;

        public UcDoktorMuayene()
        {
            this.BackColor = ThemeColors.ContentBg;
            InitDummyData();
            BuildUI();

            // Açılışta ilk muayene kaydını otomatik yükle.
            // DataGridView satırları render edilmeden önce Rows["kolon"] erişimi NullReferenceException
            // fırlatır; bu yüzden HandleCreated ile erteleniyor.
            this.HandleCreated += (s, e) =>
            {
                if (dgvMuayeneler.Rows.Count > 0)
                    DgvMuayeneler_CellClick(dgvMuayeneler, new DataGridViewCellEventArgs(0, 0));
            };
        }

        private void InitDummyData()
        {
            // TODO [SQL - SELECT]:
            // SELECT m.muayene_id, r.randevu_id, k.tc_kimlik,
            //        (k.ad || ' ' || k.soyad) AS hasta_ad_soyad,
            //        (dk.ad || ' ' || dk.soyad) AS doktor_adi,
            //        r.randevu_tarihi, r.randevu_saati,
            //        m.sikayet, m.bulgular, m.teshis_aciklamasi, m.muayene_tarihi
            // FROM muayeneler m
            // JOIN randevular r ON m.randevu_id = r.randevu_id
            // JOIN hastalar h ON r.hasta_id = h.hasta_id
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // JOIN doktorlar d ON r.doktor_id = d.doktor_id
            // JOIN kisiler dk ON d.doktor_id = dk.kisi_id
            // ORDER BY m.muayene_tarihi DESC;

            dtMuayeneler = new DataTable();
            foreach (var (col, type) in new (string, Type)[] {
                ("muayene_id", typeof(int)), ("randevu_id", typeof(int)),
                ("Hasta TC", typeof(string)), ("Hasta Ad Soyad", typeof(string)),
                ("Doktor", typeof(string)), ("Tarih", typeof(string)), ("Saat", typeof(string)),
                ("sikayet", typeof(string)), ("bulgular", typeof(string)),
                ("teshis_aciklamasi", typeof(string)), ("muayene_tarihi", typeof(string))
            }) dtMuayeneler.Columns.Add(col, type);

            dtMuayeneler.Rows.Add(1, 2, "24567891234", "Zeynep Kaya", "Dr. Yusuf Sunav",
                DateTime.Today.ToString("yyyy-MM-dd"), "10:30",
                "Baş ağrısı ve yorgunluk şikayeti.",
                "Kan basıncı 130/85 mmHg, nabız 88/dk.",
                "Hipertansiyon şüphesi — ilaç başlandı.",
                DateTime.Today.ToString("yyyy-MM-dd"));
            dtMuayeneler.Rows.Add(2, 4, "41234567890", "Ayşe Çelik", "Dr. Ali Arda Dilek",
                DateTime.Today.ToString("yyyy-MM-dd"), "11:00",
                "Göğüs sıkışması ve çarpıntı.",
                "EKG sinüs taşikardisi, tansiyon 140/90 mmHg.",
                "Aritmi değerlendirmesi — kardiyoloji takibi.",
                DateTime.Today.ToString("yyyy-MM-dd"));
            dtMuayeneler.Rows.Add(3, 6, "63456789012", "Fatma Yıldız", "Dr. Oktay Sürmeli",
                DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), "15:30",
                "Sağ dizde şişlik ve yürümede zorluk.",
                "Eklem aralığında daralma, hassasiyet mevcut.",
                "Menisküs yırtığı şüphesi — MR istendi.",
                DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"));
            dtMuayeneler.Rows.Add(4, 7, "74567890123", "Caner Koç", "Dr. Yusuf Sunav",
                DateTime.Today.ToString("yyyy-MM-dd"), "13:30",
                "Boğaz ağrısı ve yüksek ateş.",
                "Tonsiller hiperemik, ateş 38.4 C.",
                "Akut tonsillit — antibiyotik tedavisi.",
                DateTime.Today.ToString("yyyy-MM-dd"));

            // TODO [SQL - SELECT]: SELECT ilac_id, ilac_adi, barkod, etken_madde, kullanim_sekli FROM ilaclar ORDER BY ilac_adi;
            dtIlaclar = new DataTable();
            dtIlaclar.Columns.Add("ilac_id", typeof(int));
            dtIlaclar.Columns.Add("ilac_adi", typeof(string));
            dtIlaclar.Columns.Add("barkod", typeof(string));
            dtIlaclar.Columns.Add("etken_madde", typeof(string));
            dtIlaclar.Columns.Add("kullanim_sekli", typeof(string));
            dtIlaclar.Rows.Add(1, "Parol 500mg", "8699546010011", "Parasetamol", "Tok karnına ağızdan");
            dtIlaclar.Rows.Add(2, "Augmentin 1g", "8699522090018", "Amoksisilin + Klavulanik Asit", "12 saatte bir tok");
            dtIlaclar.Rows.Add(3, "Coraspin 100mg", "8699546040018", "Asetilsalisilik Asit", "Günde 1 kez tok");
            dtIlaclar.Rows.Add(4, "Deximol 500mg", "8699514010029", "Parasetamol + Klorfeniramin", "8 saatte bir");
            dtIlaclar.Rows.Add(5, "Dikloron 50mg", "8699541010015", "Diklofenak Sodyum", "Tok karnına");
            dtIlaclar.Rows.Add(6, "Nurofen 400mg", "8699578010012", "İbuprofen", "Tok karnına");
            dtIlaclar.Rows.Add(7, "Majezik 100mg", "8699569010034", "Flurbiprofen", "Günde 2 kez tok");
            dtIlaclar.Rows.Add(8, "Lansor 30mg", "8699569020045", "Lansoprazol", "Sabah aç karnına");
            dtIlaclar.Rows.Add(9, "Beloc Zok 50mg", "8699786030019", "Metoprolol Süksinat", "Sabah 1 kez");
            dtIlaclar.Rows.Add(10, "Ventolin İnhaler", "8699522520021", "Salbutamol", "Nefes darlığında 2 puf");
            dtIlaclar.Rows.Add(11, "Dolorex 50mg", "8699514090088", "Diklofenak Potasyum", "Ağrı olduğunda tok");
            dtIlaclar.Rows.Add(12, "Arveles 25mg", "8699832010052", "Deksketoprofen", "Günde en fazla 3 kez");

            // TODO [SQL - SELECT]:
            // SELECT recete_id, muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi
            // FROM receteler WHERE muayene_id = @muayeneId;
            dtReceteler = new DataTable();
            foreach (var (col, type) in new (string, Type)[] {
                ("recete_id", typeof(int)), ("muayene_id", typeof(int)),
                ("barkod_no", typeof(string)), ("yazilma_tarihi", typeof(string)),
                ("gecerlilik_suresi", typeof(int))
            }) dtReceteler.Columns.Add(col, type);
            dtReceteler.Rows.Add(1, 1, "RX202611241001", DateTime.Today.ToString("yyyy-MM-dd"), 7);
            dtReceteler.Rows.Add(2, 2, "RX202611241002", DateTime.Today.ToString("yyyy-MM-dd"), 10);
            dtReceteler.Rows.Add(3, 3, "RX202611231003", DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), 14);
            dtReceteler.Rows.Add(4, 4, "RX202611241004", DateTime.Today.ToString("yyyy-MM-dd"), 7);

            // TODO [SQL - SELECT]:
            // SELECT ri.id, ri.recete_id, ri.ilac_id, i.ilac_adi, ri.doz, ri.kutu_adedi, ri.kullanim_suresi
            // FROM recete_ilaclari ri
            // JOIN receteler rec ON ri.recete_id = rec.recete_id
            // JOIN ilaclar i ON ri.ilac_id = i.ilac_id
            // WHERE rec.muayene_id = @muayeneId;
            dtReceteIlaclari = new DataTable();
            foreach (var (col, type) in new (string, Type)[] {
                ("id", typeof(int)), ("muayene_id", typeof(int)), ("recete_id", typeof(int)), ("ilac_id", typeof(int)),
                ("İlaç Adı", typeof(string)), ("Doz", typeof(string)),
                ("Kutu Adedi", typeof(int)), ("Kullanım Süresi (gün)", typeof(int))
            }) dtReceteIlaclari.Columns.Add(col, type);
            dtReceteIlaclari.Rows.Add(1, 1, 1, 1, "Parol 500mg", "1x2 (sabah/akşam)", 2, 7);
            dtReceteIlaclari.Rows.Add(2, 2, 2, 9, "Beloc Zok 50mg", "1x1 (sabah)", 1, 30);
            dtReceteIlaclari.Rows.Add(3, 2, 2, 3, "Coraspin 100mg", "1x1 (tok)", 1, 30);
            dtReceteIlaclari.Rows.Add(4, 3, 3, 5, "Dikloron 50mg", "2x1 (tok)", 1, 10);
            dtReceteIlaclari.Rows.Add(5, 4, 4, 2, "Augmentin 1g", "2x1 (12 saatte bir)", 1, 7);
            dtReceteIlaclari.Rows.Add(6, 4, 4, 7, "Majezik 100mg", "2x1 (tok)", 1, 5);

            // TODO [SQL - SELECT]:
            // SELECT tahlil_id, muayene_id, tahlil_turu, istek_tarihi, sonuc_degeri, referans_araligi, durum
            // FROM tahlil_sonuclari WHERE muayene_id = @muayeneId;
            dtTahliller = new DataTable();
            foreach (var (col, type) in new (string, Type)[] {
                ("tahlil_id", typeof(int)), ("muayene_id", typeof(int)),
                ("Tahlil Türü", typeof(string)), ("İstek Tarihi", typeof(string)),
                ("Sonuç Değeri", typeof(string)), ("Referans Aralığı", typeof(string)),
                ("Durum", typeof(string))
            }) dtTahliller.Columns.Add(col, type);
            dtTahliller.Rows.Add(1, 1, "Tam Kan", DateTime.Today.ToString("yyyy-MM-dd"), "8200 /µL", "4000-11000 /µL", "Sonuçlandı");
            dtTahliller.Rows.Add(2, 2, "EKG", DateTime.Today.ToString("yyyy-MM-dd"), "Sinüs Taşikardisi", "60-100 /dk", "Sonuçlandı");
            dtTahliller.Rows.Add(3, 2, "Biyokimya", DateTime.Today.ToString("yyyy-MM-dd"), "Troponin < 0.01", "0-0.04 ng/mL", "Sonuçlandı");
            dtTahliller.Rows.Add(4, 3, "MR", DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), "Grade 2 Menisküs", "Normal", "Sonuçlandı");
            dtTahliller.Rows.Add(5, 3, "Röntgen", DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), "Kırık yok", "Normal", "Sonuçlandı");
            dtTahliller.Rows.Add(6, 4, "Tam Kan", DateTime.Today.ToString("yyyy-MM-dd"), "", "4000-11000 /µL", "İstendi");
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            // Başlık
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label { Text = "DOKTOR MUAYENE İŞLEMLERİ",
                Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = ThemeColors.TextDark,
                AutoSize = true, Location = new Point(0, 10) };
            var btnYeni = Btn("Yeni Muayene", ThemeColors.DarkButton, 150, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 155, 8);
            btnYeni.Click += (s, e) => FormuTemizle();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // Arama
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "TC veya Hasta Adı Ara:", Font = new Font("Segoe UI", 10),
                AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(170, 11) };
            var btnSorgula = Btn("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(400, 10);
            btnSorgula.Click += BtnSorgula_Click;
            var btnTumu = Btn("Tümü", ThemeColors.MenuHoverBg, 70, 30);
            btnTumu.Location = new Point(510, 10);
            btnTumu.Click += (s, e) => { txtAra.Clear(); dtMuayeneler.DefaultView.RowFilter = ""; };
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula, btnTumu });

            // Sağ form paneli
            var pnlForm = BuildFormPanel();

            // Orta: üstte muayene grid'i, altta sekmeler
            var pnlOrta = new Panel { Dock = DockStyle.Fill };

            dgvMuayeneler = CreateGrid(DockStyle.Top, 32);
            dgvMuayeneler.CellClick += DgvMuayeneler_CellClick;
            dgvMuayeneler.ColumnAdded += (s, e) => GizleSutun(e.Column,
                "muayene_id", "randevu_id", "sikayet", "bulgular", "teshis_aciklamasi", "muayene_tarihi");
            dgvMuayeneler.DataSource = dtMuayeneler;

            var pnlSplitter = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = ThemeColors.ContentBg };

            tabAlt = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f) };
            var tabRecete = new TabPage("  Reçete & İlaçlar  ");
            var tabTahlil = new TabPage("  Tahlil / Görüntüleme  ");

            dgvReceteIlac = CreateGrid(DockStyle.Fill, 32);
            dgvReceteIlac.ColumnAdded += (s, e) => GizleSutun(e.Column, "id", "muayene_id", "recete_id", "ilac_id");
            dgvReceteIlac.DataSource = new DataTable();
            tabRecete.Controls.Add(dgvReceteIlac);

            dgvTahlil = CreateGrid(DockStyle.Fill, 32);
            dgvTahlil.ColumnAdded += (s, e) => GizleSutun(e.Column, "tahlil_id", "muayene_id");
            dgvTahlil.DataSource = new DataTable();
            dgvTahlil.CellClick += DgvTahlil_CellClick;
            tabTahlil.Controls.Add(dgvTahlil);

            tabAlt.TabPages.Add(tabRecete);
            tabAlt.TabPages.Add(tabTahlil);

            pnlOrta.Controls.Add(tabAlt);
            pnlOrta.Controls.Add(pnlSplitter);
            pnlOrta.Controls.Add(dgvMuayeneler);

            this.Controls.Add(pnlOrta);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        // =========================================================================
        // 3. SAĞ FORM PANELİ
        // =========================================================================
        private Panel BuildFormPanel()
        {
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310,
                BackColor = ThemeColors.ContentBg, AutoScroll = true };
            var tabForm = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f) };

            // --- Muayene sekmesi ---
            var pnlM = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            int y = 10;

            Lbl(pnlM, "Randevu (Bekliyor olanlar)", ref y, labelOnly: true);
            cmbRandevu = new ComboBox { Font = new Font("Segoe UI", 9f), Width = 280,
                Location = new Point(10, y), DropDownStyle = ComboBoxStyle.DropDownList };
            // TODO [SQL - SELECT]:
            // SELECT r.randevu_id,
            //        (k.tc_kimlik || ' - ' || k.ad || ' ' || k.soyad || ' ' || r.randevu_tarihi || ' ' || r.randevu_saati) AS gosterim
            // FROM randevular r
            // JOIN hastalar h ON r.hasta_id = h.hasta_id
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // WHERE r.durum = 'Bekliyor'
            // ORDER BY r.randevu_tarihi, r.randevu_saati;
            cmbRandevu.Items.Add("12907520331 - Ahmet Yılmaz  " + DateTime.Today.ToString("yyyy-MM-dd") + " 09:30  [ID:1]");
            cmbRandevu.Items.Add("35678901235 - Mehmet Demir  " + DateTime.Today.AddDays(1).ToString("yyyy-MM-dd") + " 14:00  [ID:3]");
            cmbRandevu.Items.Add("52345678901 - Emre Arslan  " + DateTime.Today.AddDays(1).ToString("yyyy-MM-dd") + " 09:00  [ID:5]");
            cmbRandevu.Items.Add("85678901234 - Elif Aydın  " + DateTime.Today.AddDays(2).ToString("yyyy-MM-dd") + " 10:00  [ID:8]");
            pnlM.Controls.Add(cmbRandevu);
            y += 44;

            Lbl(pnlM, "Muayene Tarihi", ref y, labelOnly: true);
            lblMuayeneTarihi = new Label { Text = DateTime.Today.ToString("dd.MM.yyyy"),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold), ForeColor = ThemeColors.TextDark,
                AutoSize = true, Location = new Point(10, y) };
            pnlM.Controls.Add(lblMuayeneTarihi);
            y += 40;

            txtSikayet = MultiTxt(pnlM, "Şikayet *", ref y);
            txtBulgular = MultiTxt(pnlM, "Bulgular", ref y);
            txtTeshis   = MultiTxt(pnlM, "Teşhis Açıklaması *", ref y);

            var bKaydetM = Btn("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 38);
            bKaydetM.Location = new Point(10, y); bKaydetM.Click += BtnKaydetMuayene_Click;
            var bSilM = Btn("Sil", ThemeColors.DeleteRed, 100, 38);
            bSilM.Location = new Point(180, y); bSilM.Click += BtnSilMuayene_Click;
            pnlM.Controls.AddRange(new Control[] { bKaydetM, bSilM });

            var tabMuayene = new TabPage("  Muayene  ");
            tabMuayene.Controls.Add(pnlM);

            // --- Reçete/İlaç sekmesi ---
            var pnlR = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            int yr = 10;

            Lbl(pnlR, "Reçete Barkod No (Otomatik)", ref yr, labelOnly: true);
            lblBarkod = new Label { Text = UretBarkod(), Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(10, yr) };
            pnlR.Controls.Add(lblBarkod);
            yr += 36;

            txtGecerlilikSuresi = FieldTxt(pnlR, "Geçerlilik Süresi (gün) *", ref yr, rakamOnly: true);

            Lbl(pnlR, "İlaç Seç", ref yr, labelOnly: true);
            cmbIlac = new ComboBox { Font = new Font("Segoe UI", 9.5f), Width = 280,
                Location = new Point(10, yr), DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (DataRow r in dtIlaclar.Rows) cmbIlac.Items.Add(r["ilac_adi"].ToString());
            pnlR.Controls.Add(cmbIlac);
            yr += 44;

            txtDoz            = FieldTxt(pnlR, "Doz *", ref yr);
            txtKutuAdedi      = FieldTxt(pnlR, "Kutu Adedi *", ref yr, rakamOnly: true);
            txtKullanimSuresi = FieldTxt(pnlR, "Kullanım Süresi (gün) *", ref yr, rakamOnly: true);

            var bIlacEkle  = Btn("İlaç Ekle",      ThemeColors.SaveGreen, 130, 36);
            var bIlacCikar = Btn("Seçiliyi Çıkar", ThemeColors.DeleteRed, 140, 36);
            bIlacEkle.Location  = new Point(10, yr);  bIlacEkle.Click  += BtnIlacEkle_Click;
            bIlacCikar.Location = new Point(150, yr); bIlacCikar.Click += BtnIlacCikar_Click;
            pnlR.Controls.AddRange(new Control[] { bIlacEkle, bIlacCikar });

            var tabReceteForm = new TabPage("  Reçete/İlaç  ");
            tabReceteForm.Controls.Add(pnlR);

            // --- Tahlil sekmesi ---
            var pnlT = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            int yt = 10;

            Lbl(pnlT, "Tahlil Türü *", ref yt, labelOnly: true);
            cmbTahlilTuru = new ComboBox { Font = new Font("Segoe UI", 10f), Width = 280,
                Location = new Point(10, yt), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbTahlilTuru.Items.AddRange(new string[] { "Tam Kan", "Biyokimya", "İdrar Tahlili", "EKG", "Röntgen", "Ultrason", "MR" });
            pnlT.Controls.Add(cmbTahlilTuru);
            yt += 44;

            Lbl(pnlT, "İstek Tarihi", ref yt, labelOnly: true);
            dtpTahlilIstek = new DateTimePicker { Font = new Font("Segoe UI", 10f), Width = 280,
                Location = new Point(10, yt), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlT.Controls.Add(dtpTahlilIstek);
            yt += 44;

            txtSonucDegeri    = FieldTxt(pnlT, "Sonuç Değeri",    ref yt);
            txtReferansAraligi = FieldTxt(pnlT, "Referans Aralığı", ref yt);

            Lbl(pnlT, "Durum", ref yt, labelOnly: true);
            cmbTahlilDurum = new ComboBox { Font = new Font("Segoe UI", 10f), Width = 280,
                Location = new Point(10, yt), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbTahlilDurum.Items.AddRange(new string[] { "İstendi", "Sonuçlandı" });
            cmbTahlilDurum.SelectedIndex = 0;
            pnlT.Controls.Add(cmbTahlilDurum);
            yt += 44;

            var bTahlilEkle = Btn("Tahlil Ekle/Güncelle", ThemeColors.SaveGreen, 180, 36);
            var bTahlilSil  = Btn("Tahlil Sil",           ThemeColors.DeleteRed,  90, 36);
            bTahlilEkle.Location = new Point(10,  yt); bTahlilEkle.Click += BtnTahlilEkleGuncelle_Click;
            bTahlilSil.Location  = new Point(200, yt); bTahlilSil.Click  += BtnTahlilSil_Click;
            pnlT.Controls.AddRange(new Control[] { bTahlilEkle, bTahlilSil });

            var tabTahlilForm = new TabPage("  Tahlil  ");
            tabTahlilForm.Controls.Add(pnlT);

            tabForm.TabPages.Add(tabMuayene);
            tabForm.TabPages.Add(tabReceteForm);
            tabForm.TabPages.Add(tabTahlilForm);
            pnlForm.Controls.Add(tabForm);
            return pnlForm;
        }

        // =========================================================================
        // 4. YARDIMCI UI METOTLARI
        // =========================================================================

        // Tek satırlık etiket+TextBox (rakamOnly isteğe bağlı)
        private TextBox FieldTxt(Panel p, string label, ref int y, bool rakamOnly = false)
        {
            p.Controls.Add(new Label { Text = label, Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(10, y) });
            var txt = new TextBox { Font = new Font("Segoe UI", 10f), Width = 280, Location = new Point(10, y + 20) };
            if (rakamOnly) txt.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
            p.Controls.Add(txt);
            y += 48;
            return txt;
        }

        // Çok satırlı TextBox (60px yükseklik)
        private TextBox MultiTxt(Panel p, string label, ref int y)
        {
            p.Controls.Add(new Label { Text = label, Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(10, y) });
            var txt = new TextBox { Font = new Font("Segoe UI", 9.5f), Width = 280, Height = 60,
                Location = new Point(10, y + 18), Multiline = true, ScrollBars = ScrollBars.Vertical };
            p.Controls.Add(txt);
            y += 86;
            return txt;
        }

        // Yalnızca etiket ekler (y'yi 22 artırır)
        private static void Lbl(Panel p, string text, ref int y, bool labelOnly = false)
        {
            p.Controls.Add(new Label { Text = text, Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(10, y) });
            if (labelOnly) y += 22;
        }

        // Standart aksiyon butonu
        private static Button Btn(string text, Color bg, int w, int h)
        {
            var b = new Button { Text = text, BackColor = bg, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(w, h), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        // DataGridView oluştur + başlık stili uygula
        private static DataGridView CreateGrid(DockStyle dock, int rowHeight)
        {
            var dgv = new DataGridView
            {
                Dock = dock, BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, ReadOnly = true, AllowUserToAddRows = false,
                RowHeadersVisible = false, EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f), RowTemplate = { Height = rowHeight }
            };
            if (dock == DockStyle.Top) dgv.Height = 220;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SidebarBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 36;
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgv.DataBindingComplete += (s, e) =>
            {
                for (int i = dgv.Columns.Count - 1; i >= 0; i--)
                    if (dgv.Columns[i].Visible) { dgv.Columns[i].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; break; }
            };
            return dgv;
        }

        // Belirtilen sütunları gizle
        private static void GizleSutun(DataGridViewColumn col, params string[] gizliSutunlar)
        {
            foreach (var g in gizliSutunlar)
                if ((col.DataPropertyName ?? col.Name) == g) col.Visible = false;
        }

        private static string UretBarkod()
        {
            // Reçete barkodu: RX + tarih + rastgele 4 hane
            return "RX" + DateTime.Today.ToString("yyyyMMdd") + new Random().Next(1000, 9999);
        }

        // Doğrulama yardımcısı: false dönerse çağıran return etmeli
        private static bool Uyar(string mesaj, string baslik, Control? odak = null)
        {
            MessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            odak?.Focus();
            return false;
        }

        // =========================================================================
        // 5. GRID TIKLAMA
        // =========================================================================
        private void DgvMuayeneler_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvMuayeneler.Rows[e.RowIndex];
            seciliMuayeneId = Convert.ToInt32(row.Cells["muayene_id"].Value);
            seciliRandevuId = Convert.ToInt32(row.Cells["randevu_id"].Value);

            txtSikayet.Text         = row.Cells["sikayet"].Value?.ToString() ?? "";
            txtBulgular.Text        = row.Cells["bulgular"].Value?.ToString() ?? "";
            txtTeshis.Text          = row.Cells["teshis_aciklamasi"].Value?.ToString() ?? "";
            lblMuayeneTarihi.Text   = row.Cells["muayene_tarihi"].Value?.ToString()
                                      ?? DateTime.Today.ToString("dd.MM.yyyy");
            cmbRandevu.SelectedIndex = -1;

            YukleReceteIlaclari(seciliMuayeneId);
            YukleTahliller(seciliMuayeneId);
        }

        private void DgvTahlil_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvTahlil.Rows[e.RowIndex];
            cmbTahlilTuru.Text = row.Cells["Tahlil Türü"].Value?.ToString() ?? "";
            if (DateTime.TryParse(row.Cells["İstek Tarihi"].Value?.ToString(), out DateTime dt))
                dtpTahlilIstek.Value = dt;
            txtSonucDegeri.Text = row.Cells["Sonuç Değeri"].Value?.ToString() ?? "";
            txtReferansAraligi.Text = row.Cells["Referans Aralığı"].Value?.ToString() ?? "";
            cmbTahlilDurum.Text = row.Cells["Durum"].Value?.ToString() ?? "İstendi";
        }

        private void YukleReceteIlaclari(int muayeneId)
        {
            // TODO [SQL - SELECT]:
            // 1) Reçete üst bilgisini (barkod_no, gecerlilik_suresi) çekmek için:
            // SELECT recete_id, barkod_no, yazilma_tarihi, gecerlilik_suresi FROM receteler WHERE muayene_id = @muayeneId;
            foreach (DataRow rec in dtReceteler.Rows)
            {
                if ((int)rec["muayene_id"] == muayeneId)
                {
                    if (lblBarkod != null) lblBarkod.Text = rec["barkod_no"].ToString();
                    txtGecerlilikSuresi.Text = rec["gecerlilik_suresi"].ToString();
                    break;
                }
            }

            // 2) Reçetedeki ilaçları (recete_ilaclari + ilaclar JOIN) çekmek için:
            // SELECT ri.id, ri.recete_id, ri.ilac_id, i.ilac_adi, ri.doz, ri.kutu_adedi, ri.kullanim_suresi
            // FROM recete_ilaclari ri
            // JOIN receteler rec ON ri.recete_id = rec.recete_id
            // JOIN ilaclar i ON ri.ilac_id = i.ilac_id
            // WHERE rec.muayene_id = @muayeneId;
            dtReceteIlaclari.DefaultView.RowFilter = $"muayene_id = {muayeneId}";
            dgvReceteIlac.DataSource = null;
            dgvReceteIlac.DataSource = dtReceteIlaclari.DefaultView.ToTable();
        }

        private void YukleTahliller(int muayeneId)
        {
            // TODO [SQL - SELECT]:
            // SELECT tahlil_id, muayene_id, tahlil_turu, istek_tarihi,
            //        sonuc_degeri, referans_araligi, durum
            // FROM tahlil_sonuclari WHERE muayene_id = @muayeneId;
            dtTahliller.DefaultView.RowFilter = $"muayene_id = {muayeneId}";
            dgvTahlil.DataSource = null;
            dgvTahlil.DataSource = dtTahliller.DefaultView.ToTable();
        }

        // =========================================================================
        // 6. ARAMA
        // =========================================================================
        private void BtnSorgula_Click(object sender, EventArgs e)
        {
            string f = txtAra.Text.Trim().Replace("'", "''"); // tek tırnağı escape et
            // TODO [SQL - SELECT WHERE]:
            // WHERE k.tc_kimlik LIKE @filtre OR (k.ad || ' ' || k.soyad) ILIKE @filtre;
            dtMuayeneler.DefaultView.RowFilter = string.IsNullOrEmpty(f) ? ""
                : $"[Hasta TC] LIKE '%{f}%' OR [Hasta Ad Soyad] LIKE '%{f}%'";
        }

        // =========================================================================
        // 7. MUAYENE KAYDET / GÜNCELLE / SİL
        // =========================================================================
        private void BtnKaydetMuayene_Click(object sender, EventArgs e)
        {
            string sikayet = txtSikayet.Text.Trim();
            string bulgular = txtBulgular.Text.Trim();
            string teshis = txtTeshis.Text.Trim();

            if (string.IsNullOrWhiteSpace(sikayet)  && !Uyar("Şikayet alanı boş bırakılamaz.", "Eksik Bilgi", txtSikayet)) return;
            if (string.IsNullOrWhiteSpace(teshis)   && !Uyar("Teşhis açıklaması boş bırakılamaz.", "Eksik Bilgi", txtTeshis)) return;

            if (seciliMuayeneId == -1)
            {
                // Yeni muayene
                if (cmbRandevu.SelectedIndex == -1 && !Uyar("Lütfen 'Bekliyor' durumunda bir randevu seçiniz.", "Randevu Seçilmedi", cmbRandevu)) return;

                int randevuIdYeni = ParseRandevuId(cmbRandevu.Text);

                // Aynı randevuya ikinci muayene kontrolü
                // TODO [SQL - SELECT COUNT]: SELECT COUNT(*) FROM muayeneler WHERE randevu_id = @randevuId;
                foreach (DataRow row in dtMuayeneler.Rows)
                    if ((int)row["randevu_id"] == randevuIdYeni)
                    {
                        MessageBox.Show("Bu randevuya ait bir muayene kaydı zaten mevcut. Her randevuya yalnızca bir muayene yazılabilir.",
                            "Tekrar Muayene", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                // TODO [SQL - INSERT]:
                // INSERT INTO muayeneler (randevu_id, sikayet, bulgular, teshis_aciklamasi, muayene_tarihi)
                // VALUES (@randevuId, @sikayet, @bulgular, @teshisAciklamasi, @muayeneTarihi);
                int yeniId = dtMuayeneler.Rows.Count > 0
                    ? Convert.ToInt32(dtMuayeneler.Compute("MAX(muayene_id)", "")) + 1 : 1;

                EkleRandevuBilgisi(randevuIdYeni,
                    out string hastaTc, out string hastaAdSoyad,
                    out string doktor, out string tarih, out string saat);

                dtMuayeneler.Rows.Add(yeniId, randevuIdYeni, hastaTc, hastaAdSoyad,
                    doktor, tarih, saat, sikayet, bulgular, teshis,
                    DateTime.Today.ToString("yyyy-MM-dd"));

                GuncelleRandevuDurumu(randevuIdYeni, "Tamamlandı");

                // TODO [SQL - INSERT]:
                // INSERT INTO receteler (muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi)
                // VALUES (@muayeneId, @barkodNo, @yazilmaTarihi, @gecerlilikSuresi);
                int yeniReceteId = dtReceteler.Rows.Count > 0
                    ? Convert.ToInt32(dtReceteler.Compute("MAX(recete_id)", "")) + 1 : 1;
                int gecSure = int.TryParse(txtGecerlilikSuresi.Text.Trim(), out int gs) && gs > 0 ? gs : 7;
                dtReceteler.Rows.Add(yeniReceteId, yeniId, lblBarkod.Text, DateTime.Today.ToString("yyyy-MM-dd"), gecSure);

                MessageBox.Show("Muayene kaydedildi. Randevu 'Tamamlandı' olarak güncellendi.",
                    "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                if (cmbRandevu.SelectedIndex >= 0) cmbRandevu.Items.RemoveAt(cmbRandevu.SelectedIndex);
                seciliMuayeneId = yeniId;
                seciliRandevuId = randevuIdYeni;
            }
            else
            {
                // Güncelleme
                // TODO [SQL - UPDATE]:
                // UPDATE muayeneler SET sikayet=@sikayet, bulgular=@bulgular, teshis_aciklamasi=@teshisAciklamasi
                // WHERE muayene_id = @muayeneId;
                foreach (DataRow row in dtMuayeneler.Rows)
                    if ((int)row["muayene_id"] == seciliMuayeneId)
                    {
                        row["sikayet"] = sikayet; row["bulgular"] = bulgular; row["teshis_aciklamasi"] = teshis;
                        break;
                    }
                MessageBox.Show("Muayene güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            FormuTemizle();
        }

        private void BtnSilMuayene_Click(object sender, EventArgs e)
        {
            if (seciliMuayeneId == -1) { Uyar("Lütfen silinecek muayeneyi listeden seçiniz.", "Seçim Yok"); return; }

            if (MessageBox.Show("Bu muayene ve bağlı tüm reçete ilaçları ile tahlil kayıtları silinecektir.\nDevam etmek istiyor musunuz?",
                    "Muayene Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            // TODO [SQL - DELETE]:
            // DELETE FROM recete_ilaclari WHERE recete_id IN (SELECT recete_id FROM receteler WHERE muayene_id = @muayeneId);
            // DELETE FROM receteler WHERE muayene_id = @muayeneId;
            // DELETE FROM tahlil_sonuclari WHERE muayene_id = @muayeneId;
            // DELETE FROM muayeneler WHERE muayene_id = @muayeneId;
            for (int i = dtTahliller.Rows.Count - 1; i >= 0; i--)
                if ((int)dtTahliller.Rows[i]["muayene_id"] == seciliMuayeneId) dtTahliller.Rows.RemoveAt(i);
            for (int i = dtReceteIlaclari.Rows.Count - 1; i >= 0; i--)
                if ((int)dtReceteIlaclari.Rows[i]["muayene_id"] == seciliMuayeneId) dtReceteIlaclari.Rows.RemoveAt(i);
            for (int i = dtReceteler.Rows.Count - 1; i >= 0; i--)
                if ((int)dtReceteler.Rows[i]["muayene_id"] == seciliMuayeneId) dtReceteler.Rows.RemoveAt(i);
            foreach (DataRow row in dtMuayeneler.Rows)
                if ((int)row["muayene_id"] == seciliMuayeneId) { dtMuayeneler.Rows.Remove(row); break; }

            MessageBox.Show("Muayene ve bağlı kayıtlar silindi.", "Silindi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            FormuTemizle();
        }

        // =========================================================================
        // 8. REÇETE İLAÇ EKLE / ÇIKAR
        // =========================================================================
        private void BtnIlacEkle_Click(object sender, EventArgs e)
        {
            if (seciliMuayeneId == -1) { Uyar("Önce bir muayene seçiniz veya kaydediniz.", "Muayene Yok"); return; }
            if (cmbIlac.SelectedIndex == -1) { Uyar("Lütfen eklenecek ilacı seçiniz.", "İlaç Seçilmedi"); return; }

            string doz = txtDoz.Text.Trim();
            if (string.IsNullOrWhiteSpace(doz) && !Uyar("Doz bilgisi boş olamaz.", "Eksik Bilgi", txtDoz)) return;
            if (!int.TryParse(txtKutuAdedi.Text.Trim(), out int kutu) || kutu <= 0)
                { Uyar("Kutu adedi pozitif bir tam sayı olmalıdır.", "Geçersiz Değer", txtKutuAdedi); return; }
            if (!int.TryParse(txtKullanimSuresi.Text.Trim(), out int sure) || sure <= 0)
                { Uyar("Kullanım süresi pozitif bir tam sayı (gün) olmalıdır.", "Geçersiz Değer", txtKullanimSuresi); return; }

            int ilacId = (int)dtIlaclar.Rows[cmbIlac.SelectedIndex]["ilac_id"];
            string ilacAdi = cmbIlac.Text;

            // Aynı ilaç aynı muayenenin reçetesine iki kez eklenemesin
            // TODO [SQL - SELECT COUNT]:
            // SELECT COUNT(*) FROM recete_ilaclari ri
            // JOIN receteler rec ON ri.recete_id = rec.recete_id
            // WHERE rec.muayene_id = @muayeneId AND ri.ilac_id = @ilacId;
            foreach (DataRow row in dtReceteIlaclari.Rows)
                if ((int)row["muayene_id"] == seciliMuayeneId && (int)row["ilac_id"] == ilacId)
                {
                    MessageBox.Show($"'{ilacAdi}' bu reçeteye zaten eklenmiştir.", "Tekrar İlaç",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

            // Seçili muayeneye ait reçete kaydı yoksa oluştur, varsa geçerlilik süresini güncelle
            int receteId = -1;
            int gecerlilik = int.TryParse(txtGecerlilikSuresi.Text.Trim(), out int gs) && gs > 0 ? gs : 7;
            foreach (DataRow rec in dtReceteler.Rows)
            {
                if ((int)rec["muayene_id"] == seciliMuayeneId)
                {
                    receteId = (int)rec["recete_id"];
                    rec["gecerlilik_suresi"] = gecerlilik;
                    break;
                }
            }
            if (receteId == -1)
            {
                receteId = dtReceteler.Rows.Count > 0 ? Convert.ToInt32(dtReceteler.Compute("MAX(recete_id)", "")) + 1 : 1;
                dtReceteler.Rows.Add(receteId, seciliMuayeneId, lblBarkod.Text, DateTime.Today.ToString("yyyy-MM-dd"), gecerlilik);
            }

            // TODO [SQL - INSERT]:
            // INSERT INTO recete_ilaclari (recete_id, ilac_id, doz, kutu_adedi, kullanim_suresi)
            // VALUES (@receteId, @ilacId, @doz, @kutuAdedi, @kullanimSuresi);
            int yeniId = dtReceteIlaclari.Rows.Count > 0
                ? Convert.ToInt32(dtReceteIlaclari.Compute("MAX(id)", "")) + 1 : 1;
            dtReceteIlaclari.Rows.Add(yeniId, seciliMuayeneId, receteId, ilacId, ilacAdi, doz, kutu, sure);
            YukleReceteIlaclari(seciliMuayeneId);

            cmbIlac.SelectedIndex = -1;
            txtDoz.Clear(); txtKutuAdedi.Clear(); txtKullanimSuresi.Clear();
        }

        private void BtnIlacCikar_Click(object sender, EventArgs e)
        {
            if (dgvReceteIlac.SelectedRows.Count == 0) { Uyar("Lütfen çıkarılacak ilacı seçiniz.", "Seçim Yok"); return; }
            int id = Convert.ToInt32(dgvReceteIlac.SelectedRows[0].Cells["id"].Value);
            // TODO [SQL - DELETE]: DELETE FROM recete_ilaclari WHERE id = @id;
            foreach (DataRow row in dtReceteIlaclari.Rows)
                if ((int)row["id"] == id) { dtReceteIlaclari.Rows.Remove(row); break; }
            YukleReceteIlaclari(seciliMuayeneId);
        }

        // =========================================================================
        // 9. TAHLİL EKLE / GÜNCELLE / SİL
        // =========================================================================
        private void BtnTahlilEkleGuncelle_Click(object sender, EventArgs e)
        {
            if (seciliMuayeneId == -1) { Uyar("Önce bir muayene seçiniz.", "Muayene Yok"); return; }
            if (cmbTahlilTuru.SelectedIndex == -1 && !Uyar("Lütfen tahlil türünü seçiniz.", "Eksik Bilgi", cmbTahlilTuru)) return;

            string tur = cmbTahlilTuru.Text;
            string istekTarihi = dtpTahlilIstek.Value.ToString("yyyy-MM-dd");
            string sonuc = txtSonucDegeri.Text.Trim();
            string referans = txtReferansAraligi.Text.Trim();
            string durum = cmbTahlilDurum.Text;

            if (dgvTahlil.SelectedRows.Count > 0)
            {
                int tahlilId = Convert.ToInt32(dgvTahlil.SelectedRows[0].Cells["tahlil_id"].Value);
                // TODO [SQL - UPDATE]:
                // UPDATE tahlil_sonuclari
                // SET tahlil_turu=@tahlilTuru, istek_tarihi=@istekTarihi,
                //     sonuc_degeri=@sonucDegeri, referans_araligi=@referansAraligi, durum=@durum
                // WHERE tahlil_id = @tahlilId;
                foreach (DataRow row in dtTahliller.Rows)
                    if ((int)row["tahlil_id"] == tahlilId)
                    {
                        row["Tahlil Türü"] = tur; row["İstek Tarihi"] = istekTarihi;
                        row["Sonuç Değeri"] = sonuc; row["Referans Aralığı"] = referans; row["Durum"] = durum;
                        break;
                    }
            }
            else
            {
                // TODO [SQL - INSERT]:
                // INSERT INTO tahlil_sonuclari (muayene_id, tahlil_turu, istek_tarihi, sonuc_degeri, referans_araligi, durum)
                // VALUES (@muayeneId, @tahlilTuru, @istekTarihi, @sonucDegeri, @referansAraligi, @durum);
                int yeniId = dtTahliller.Rows.Count > 0
                    ? Convert.ToInt32(dtTahliller.Compute("MAX(tahlil_id)", "")) + 1 : 1;
                dtTahliller.Rows.Add(yeniId, seciliMuayeneId, tur, istekTarihi, sonuc, referans, durum);
            }
            YukleTahliller(seciliMuayeneId);
            TahlilFormunuTemizle();
        }

        private void BtnTahlilSil_Click(object sender, EventArgs e)
        {
            if (dgvTahlil.SelectedRows.Count == 0) { Uyar("Lütfen silinecek tahlili seçiniz.", "Seçim Yok"); return; }
            int tahlilId = Convert.ToInt32(dgvTahlil.SelectedRows[0].Cells["tahlil_id"].Value);
            // TODO [SQL - DELETE]: DELETE FROM tahlil_sonuclari WHERE tahlil_id = @tahlilId;
            foreach (DataRow row in dtTahliller.Rows)
                if ((int)row["tahlil_id"] == tahlilId) { dtTahliller.Rows.Remove(row); break; }
            YukleTahliller(seciliMuayeneId);
            TahlilFormunuTemizle();
        }

        // =========================================================================
        // 10. FORM TEMİZLEME
        // =========================================================================
        private void FormuTemizle()
        {
            seciliMuayeneId = seciliRandevuId = -1;
            cmbRandevu.SelectedIndex = -1;
            txtSikayet.Clear(); txtBulgular.Clear(); txtTeshis.Clear();
            lblMuayeneTarihi.Text = DateTime.Today.ToString("dd.MM.yyyy");
            if (lblBarkod != null) lblBarkod.Text = UretBarkod();
            txtGecerlilikSuresi.Clear();
            cmbIlac.SelectedIndex = -1;
            txtDoz.Clear(); txtKutuAdedi.Clear(); txtKullanimSuresi.Clear();
            TahlilFormunuTemizle();
            dgvReceteIlac.DataSource = null; dgvReceteIlac.DataSource = new DataTable();
            dgvTahlil.DataSource    = null; dgvTahlil.DataSource    = new DataTable();
            dgvMuayeneler.ClearSelection();
        }

        private void TahlilFormunuTemizle()
        {
            cmbTahlilTuru.SelectedIndex = -1;
            dtpTahlilIstek.Value = DateTime.Today;
            txtSonucDegeri.Clear(); txtReferansAraligi.Clear();
            cmbTahlilDurum.SelectedIndex = 0;
        }

        // =========================================================================
        // 11. YARDIMCI: Randevu ID parse & dummy bilgi doldurma
        // =========================================================================
        private static int ParseRandevuId(string cmbText)
        {
            // Format: "... [ID:3]"
            int start = cmbText.LastIndexOf("[ID:", StringComparison.Ordinal);
            int end   = cmbText.LastIndexOf(']');
            if (start < 0 || end <= start + 4) return -1;
            return int.TryParse(cmbText.Substring(start + 4, end - start - 4).Trim(), out int id) ? id : -1;
        }

        private static void EkleRandevuBilgisi(int randevuId,
            out string tc, out string adSoyad, out string doktor, out string tarih, out string saat)
        {
            // Dummy eşleşme — veritabanında JOIN sorgusuyla çekilecek
            if (randevuId == 1)
            { tc = "12907520331"; adSoyad = "Ahmet Yılmaz";  doktor = "Dr. Ali Arda Dilek";
              tarih = DateTime.Today.ToString("yyyy-MM-dd");           saat = "09:30"; }
            else if (randevuId == 3)
            { tc = "35678901235"; adSoyad = "Mehmet Demir";  doktor = "Dr. Oktay Sürmeli";
              tarih = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"); saat = "14:00"; }
            else if (randevuId == 5)
            { tc = "52345678901"; adSoyad = "Emre Arslan";   doktor = "Dr. Yusuf Sunav";
              tarih = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"); saat = "09:00"; }
            else if (randevuId == 8)
            { tc = "85678901234"; adSoyad = "Elif Aydın";    doktor = "Dr. Ali Arda Dilek";
              tarih = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"); saat = "10:00"; }
            else
            { tc = ""; adSoyad = ""; doktor = ""; tarih = DateTime.Today.ToString("yyyy-MM-dd"); saat = ""; }
        }

        private static void GuncelleRandevuDurumu(int randevuId, string yeniDurum)
        {
            // TODO [SQL - UPDATE]:
            // UPDATE randevular SET durum = @yeniDurum WHERE randevu_id = @randevuId;
            _ = randevuId; _ = yeniDurum;
        }
    }
}
