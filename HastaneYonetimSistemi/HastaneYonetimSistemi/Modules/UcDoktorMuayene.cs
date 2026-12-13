using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Npgsql;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    public class UcDoktorMuayene : UserControl, ISekmeYenilenebilir
    {
        private DataTable dtMuayeneler = new DataTable();     // muayeneler
        private DataTable dtReceteIlaclari = new DataTable(); // recete_ilaclari (seçili muayene / reçete)
        private DataTable dtIlaclar = new DataTable();        // ilaclar (sabit liste)

        private int seciliMuayeneId = -1;
        private int seciliRandevuId = -1;
        private int seciliTahlilId = -1;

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
        private Label lblSonucDegeri, lblReferansAraligi;
        private TextBox txtSonucDegeri, txtReferansAraligi;

        public UcDoktorMuayene()
        {
            this.BackColor = ThemeColors.ContentBg;
            BuildUI();
            VerileriYukle();

            // Açılışta ilk muayene kaydını otomatik yükle.
            // DataGridView satırları render edilmeden önce Rows["kolon"] erişimi NullReferenceException
            // fırlatır; bu yüzden HandleCreated ile erteleniyor.
            this.HandleCreated += (s, e) =>
            {
                if (dgvMuayeneler.Rows.Count > 0)
                    DgvMuayeneler_CellClick(dgvMuayeneler, new DataGridViewCellEventArgs(0, 0));
            };
        }

        // =========================================================================
        // 1. VERİTABANINDAN VERİ YÜKLEME
        // =========================================================================
        private void VerileriYukle()
        {
            // 1. Muayeneler
            dtMuayeneler = DbHelper.SorguCalistir(@"
                SELECT m.muayene_id, r.randevu_id, k.tc_kimlik AS ""Hasta TC"",
                       (k.ad || ' ' || k.soyad) AS ""Hasta Ad Soyad"",
                       (d.unvan || ' ' || dk.ad || ' ' || dk.soyad) AS ""Doktor"",
                       r.randevu_tarihi AS ""Tarih"", TO_CHAR(r.randevu_saati, 'HH24:MI') AS ""Saat"",
                       m.sikayet, m.bulgular, m.teshis_aciklamasi, m.muayene_tarihi
                FROM muayeneler m
                JOIN randevular r ON m.randevu_id = r.randevu_id
                JOIN hastalar h ON r.hasta_id = h.hasta_id
                JOIN kisiler k ON h.hasta_id = k.kisi_id
                JOIN doktorlar d ON r.doktor_id = d.doktor_id
                JOIN kisiler dk ON d.doktor_id = dk.kisi_id
                ORDER BY m.muayene_tarihi DESC;");
            dgvMuayeneler.DataSource = dtMuayeneler;

            // 2. Bekleyen Randevular (Sağdaki ComboBox)
            cmbRandevu.Items.Clear();
            var dtBekleyen = DbHelper.SorguCalistir(@"
                SELECT r.randevu_id, k.tc_kimlik, (k.ad || ' ' || k.soyad) AS ad,
                       TO_CHAR(r.randevu_tarihi, 'YYYY-MM-DD') AS tarih, TO_CHAR(r.randevu_saati, 'HH24:MI') AS saat
                FROM randevular r
                JOIN hastalar h ON r.hasta_id = h.hasta_id
                JOIN kisiler k ON h.hasta_id = k.kisi_id
                WHERE r.durum = 'Bekliyor'
                ORDER BY r.randevu_tarihi, r.randevu_saati;");
            foreach (DataRow r in dtBekleyen.Rows)
                cmbRandevu.Items.Add($"{r["tc_kimlik"]} - {r["ad"]}  {r["tarih"]} {r["saat"]}  [ID:{r["randevu_id"]}]");

            // 3. İlaç ve Tahlil Listeleri (PostgreSQL'den canlı çekilir)
            IlaclariYukle();
            TahlilTurleriniYukle();
        }

        // Sekmeye dönüldüğünde yeni eklenen ilaç ve tahlil/tarife türlerini tazeler
        public void SekmeSecildi()
        {
            IlaclariYukle();
            TahlilTurleriniYukle();
        }

        private void TahlilTurleriniYukle()
        {
            string eskiTur = cmbTahlilTuru.Text;
            var dtTurler = DbHelper.SorguCalistir(
                "SELECT hizmet_adi FROM hizmet_tarifeleri WHERE kategori = 'Tahlil / Görüntüleme' ORDER BY hizmet_adi;");
            cmbTahlilTuru.Items.Clear();
            foreach (DataRow r in dtTurler.Rows)
                cmbTahlilTuru.Items.Add(r["hizmet_adi"]?.ToString() ?? "");
            int idx = cmbTahlilTuru.FindStringExact(eskiTur);
            if (idx >= 0) cmbTahlilTuru.SelectedIndex = idx;
        }

        private void IlaclariYukle()
        {
            string eskiIlac = cmbIlac.Text;
            dtIlaclar = DbHelper.SorguCalistir("SELECT ilac_id, ilac_adi FROM ilaclar ORDER BY ilac_adi;");
            cmbIlac.Items.Clear();
            foreach (DataRow r in dtIlaclar.Rows)
                cmbIlac.Items.Add(r["ilac_adi"]?.ToString() ?? "");
            int idx = cmbIlac.FindStringExact(eskiIlac);
            if (idx >= 0) cmbIlac.SelectedIndex = idx;
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            // Başlık
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label
            {
                Text = "DOKTOR MUAYENE İŞLEMLERİ",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };
            var btnYeni = Btn("Yeni Muayene", ThemeColors.DarkButton, 150, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 155, 8);
            btnYeni.Click += (s, e) => FormuTemizle();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // Arama
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label
            {
                Text = "TC veya Hasta Adı Ara:",
                Font = new Font("Segoe UI", 10),
                AutoSize = true,
                Location = new Point(0, 14)
            };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(210, 11) };
            var btnSorgula = Btn("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(440, 10);
            btnSorgula.Click += BtnSorgula_Click;
            var btnTumu = Btn("Tümü", ThemeColors.MenuHoverBg, 70, 30);
            btnTumu.Location = new Point(550, 10);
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
            var pnlForm = new Panel
            {
                Dock = DockStyle.Right,
                Width = 310,
                BackColor = ThemeColors.ContentBg,
                AutoScroll = true
            };
            var tabForm = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f) };

            // --- Muayene sekmesi ---
            var pnlM = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            int y = 10;

            Lbl(pnlM, "Randevu (Bekliyor olanlar)", ref y, labelOnly: true);
            cmbRandevu = new ComboBox
            {
                Font = new Font("Segoe UI", 9f),
                Width = 280,
                Location = new Point(10, y),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            pnlM.Controls.Add(cmbRandevu);
            y += 44;

            Lbl(pnlM, "Muayene Tarihi", ref y, labelOnly: true);
            lblMuayeneTarihi = new Label
            {
                Text = DateTime.Today.ToString("dd.MM.yyyy"),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(10, y)
            };
            pnlM.Controls.Add(lblMuayeneTarihi);
            y += 40;

            txtSikayet  = MultiTxt(pnlM, "Şikayet *", ref y);
            txtBulgular = MultiTxt(pnlM, "Bulgular", ref y);
            txtTeshis = MultiTxt(pnlM, "Teşhis Açıklaması *", ref y);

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
            lblBarkod = new Label
            {
                Text = UretBarkod(),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(10, yr)
            };
            pnlR.Controls.Add(lblBarkod);
            yr += 36;

            txtGecerlilikSuresi = FieldTxt(pnlR, "Geçerlilik Süresi (gün) *", ref yr, rakamOnly: true);

            Lbl(pnlR, "İlaç Seç", ref yr, labelOnly: true);
            cmbIlac = new ComboBox
            {
                Font = new Font("Segoe UI", 9.5f),
                Width = 280,
                Location = new Point(10, yr),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            pnlR.Controls.Add(cmbIlac);
            yr += 44;

            txtDoz = FieldTxt(pnlR, "Doz (mg) *", ref yr, rakamOnly: true);
            txtKutuAdedi = FieldTxt(pnlR, "Kutu Adedi *", ref yr, rakamOnly: true);
            txtKullanimSuresi = FieldTxt(pnlR, "Kullanım Süresi (gün) *", ref yr, rakamOnly: true);

            var bIlacEkle = Btn("İlaç Ekle", ThemeColors.SaveGreen, 130, 36);
            var bIlacCikar = Btn("Seçiliyi Çıkar", ThemeColors.DeleteRed, 140, 36);
            bIlacEkle.Location = new Point(10, yr); bIlacEkle.Click += BtnIlacEkle_Click;
            bIlacCikar.Location = new Point(150, yr); bIlacCikar.Click += BtnIlacCikar_Click;
            pnlR.Controls.AddRange(new Control[] { bIlacEkle, bIlacCikar });

            var tabReceteForm = new TabPage("  Reçete/İlaç  ");
            tabReceteForm.Controls.Add(pnlR);

            // --- Tahlil sekmesi ---
            var pnlT = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            int yt = 10;

            Lbl(pnlT, "Tahlil Türü *", ref yt, labelOnly: true);
            cmbTahlilTuru = new ComboBox
            {
                Font = new Font("Segoe UI", 10f),
                Width = 280,
                Location = new Point(10, yt),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbTahlilTuru.SelectedIndexChanged += (s, e) => TahlilTuruneGoreFormuAyarla();
            pnlT.Controls.Add(cmbTahlilTuru);
            yt += 44;

            Lbl(pnlT, "İstek Tarihi", ref yt, labelOnly: true);
            dtpTahlilIstek = new DateTimePicker
            {
                Font = new Font("Segoe UI", 10f),
                Width = 280,
                Location = new Point(10, yt),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            pnlT.Controls.Add(dtpTahlilIstek);
            yt += 44;

            lblSonucDegeri = new Label { Text = "Sonuç Değeri", Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(10, yt) };
            txtSonucDegeri = new TextBox { Font = new Font("Segoe UI", 10f), Width = 280, Location = new Point(10, yt + 20) };
            pnlT.Controls.AddRange(new Control[] { lblSonucDegeri, txtSonucDegeri });
            yt += 52;

            lblReferansAraligi = new Label { Text = "Referans Aralığı", Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(10, yt) };
            txtReferansAraligi = new TextBox { Font = new Font("Segoe UI", 10f), Width = 280, Location = new Point(10, yt + 20) };
            pnlT.Controls.AddRange(new Control[] { lblReferansAraligi, txtReferansAraligi });
            yt += 52;

            // Durum otomatik belirlenir: Sonuç boş/'-' ise 'İstendi', sonuç girildiyse otomatik 'Sonuçlandı'
            cmbTahlilDurum = new ComboBox { Visible = false };
            cmbTahlilDurum.Items.AddRange(new string[] { "İstendi", "Sonuçlandı" });
            cmbTahlilDurum.SelectedIndex = 0;
            pnlT.Controls.Add(cmbTahlilDurum);

            var bTahlilEkle = Btn("Ekle / Güncelle", ThemeColors.SaveGreen, 130, 36);
            var bTahlilYeni = Btn("Temizle", ThemeColors.MenuHoverBg, 70, 36);
            var bTahlilSil = Btn("Sil", ThemeColors.DeleteRed, 70, 36);
            bTahlilEkle.Location = new Point(10, yt); bTahlilEkle.Click += BtnTahlilEkleGuncelle_Click;
            bTahlilYeni.Location = new Point(145, yt); bTahlilYeni.Click += (s, e) => TahlilFormunuTemizle();
            bTahlilSil.Location = new Point(220, yt); bTahlilSil.Click += BtnTahlilSil_Click;
            pnlT.Controls.AddRange(new Control[] { bTahlilEkle, bTahlilYeni, bTahlilSil });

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
            p.Controls.Add(new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(10, y)
            });
            var txt = new TextBox { Font = new Font("Segoe UI", 10f), Width = 280, Location = new Point(10, y + 20) };
            if (rakamOnly) txt.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
            p.Controls.Add(txt);
            y += 48;
            return txt;
        }

        // Çok satırlı TextBox (60px yükseklik)
        private TextBox MultiTxt(Panel p, string label, ref int y)
        {
            p.Controls.Add(new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(10, y)
            });
            var txt = new TextBox
            {
                Font = new Font("Segoe UI", 9.5f),
                Width = 280,
                Height = 60,
                Location = new Point(10, y + 18),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };
            p.Controls.Add(txt);
            y += 86;
            return txt;
        }

        // Yalnızca etiket ekler (labelOnly=true ise y'yi 22 artırır)
        private static void Lbl(Panel p, string text, ref int y, bool labelOnly = false)
        {
            p.Controls.Add(new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(10, y)
            });
            if (labelOnly) y += 22;
        }

        // Standart aksiyon butonu
        private static Button Btn(string text, Color bg, int w, int h)
        {
            var b = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(w, h),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        // DataGridView oluştur + başlık stili uygula
        private static DataGridView CreateGrid(DockStyle dock, int rowHeight)
        {
            var dgv = new DataGridView
            {
                Dock = dock,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f),
                RowTemplate = { Height = rowHeight }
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
        // 5. GRID TIKLAMA VE VERİ YÜKLEME
        // =========================================================================
        private void DgvMuayeneler_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvMuayeneler.Rows[e.RowIndex];
            seciliMuayeneId = Convert.ToInt32(row.Cells["muayene_id"].Value);
            seciliRandevuId = Convert.ToInt32(row.Cells["randevu_id"].Value);

            txtSikayet.Text = row.Cells["sikayet"].Value?.ToString() ?? "";
            txtBulgular.Text = row.Cells["bulgular"].Value?.ToString() ?? "";
            txtTeshis.Text = row.Cells["teshis_aciklamasi"].Value?.ToString() ?? "";
            lblMuayeneTarihi.Text = row.Cells["muayene_tarihi"].Value?.ToString()
                                    ?? DateTime.Today.ToString("dd.MM.yyyy");
            cmbRandevu.SelectedIndex = -1;

            YukleReceteIlaclari(seciliMuayeneId);
            YukleTahliller(seciliMuayeneId);
        }

        private void DgvTahlil_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvTahlil.Rows[e.RowIndex];
            seciliTahlilId = Convert.ToInt32(row.Cells["tahlil_id"].Value);
            cmbTahlilTuru.Text = row.Cells["Tahlil Türü"].Value?.ToString() ?? "";
            if (DateTime.TryParse(row.Cells["İstek Tarihi"].Value?.ToString(), out DateTime dt))
                dtpTahlilIstek.Value = dt;
            txtSonucDegeri.Text     = row.Cells["Sonuç Değeri"].Value?.ToString() ?? "";
            txtReferansAraligi.Text = row.Cells["Referans Aralığı"].Value?.ToString() ?? "";
            cmbTahlilDurum.Text     = row.Cells["Durum"].Value?.ToString() ?? "İstendi";
        }

        private void YukleReceteIlaclari(int muayeneId)
        {
            var dtRec = DbHelper.SorguCalistir(
                "SELECT barkod_no, TO_CHAR(yazilma_tarihi, 'YYYY-MM-DD') AS yazilma_tarihi, gecerlilik_suresi FROM receteler WHERE muayene_id = @mId;",
                new NpgsqlParameter("@mId", muayeneId));
            if (dtRec.Rows.Count > 0)
            {
                string barkod = dtRec.Rows[0]["barkod_no"]?.ToString() ?? "";
                string yTarih = dtRec.Rows[0]["yazilma_tarihi"]?.ToString() ?? "";
                lblBarkod.Text = $"{barkod} ({yTarih})";
                txtGecerlilikSuresi.Text = dtRec.Rows[0]["gecerlilik_suresi"]?.ToString() ?? "";
            }
            else
            {
                lblBarkod.Text = UretBarkod();
                txtGecerlilikSuresi.Clear();
            }

            dtReceteIlaclari = DbHelper.SorguCalistir(@"
                SELECT ri.id, ri.ilac_id, i.ilac_adi AS ""İlaç Adı"", ri.doz AS ""Doz"",
                       ri.kutu_adedi AS ""Kutu Adedi"", ri.kullanim_suresi AS ""Kullanım Süresi (gün)""
                FROM recete_ilaclari ri
                JOIN receteler rec ON ri.recete_id = rec.recete_id
                JOIN ilaclar i ON ri.ilac_id = i.ilac_id
                WHERE rec.muayene_id = @mId;",
                new NpgsqlParameter("@mId", muayeneId));
            dgvReceteIlac.DataSource = dtReceteIlaclari;
        }

        private void YukleTahliller(int muayeneId)
        {
            dgvTahlil.DataSource = DbHelper.SorguCalistir(@"
                SELECT tahlil_id, muayene_id, tahlil_turu AS ""Tahlil Türü"",
                       istek_tarihi AS ""İstek Tarihi"", sonuc_degeri AS ""Sonuç Değeri"",
                       referans_araligi AS ""Referans Aralığı"", durum AS ""Durum""
                FROM tahlil_sonuclari WHERE muayene_id = @mId;",
                new NpgsqlParameter("@mId", muayeneId));
            dgvTahlil.ClearSelection();
            seciliTahlilId = -1;
        }

        // =========================================================================
        // 6. ARAMA
        // =========================================================================
        private void BtnSorgula_Click(object sender, EventArgs e)
        {
            string f = txtAra.Text.Trim().Replace("'", "''"); // tek tırnağı escape et
            dtMuayeneler.DefaultView.RowFilter = string.IsNullOrEmpty(f) ? ""
                : $"[Hasta TC] LIKE '%{f}%' OR [Hasta Ad Soyad] LIKE '%{f}%'";
        }

        // =========================================================================
        // 7. MUAYENE KAYDET / GÜNCELLE / SİL
        // =========================================================================
        private void BtnKaydetMuayene_Click(object sender, EventArgs e)
        {
            string sikayet  = txtSikayet.Text.Trim();
            string bulgular = txtBulgular.Text.Trim();
            string teshis   = txtTeshis.Text.Trim();

            if (string.IsNullOrWhiteSpace(sikayet) && !Uyar("Şikayet alanı boş bırakılamaz.", "Eksik Bilgi", txtSikayet)) return;
            if (string.IsNullOrWhiteSpace(teshis) && !Uyar("Teşhis açıklaması boş bırakılamaz.", "Eksik Bilgi", txtTeshis)) return;

            if (seciliMuayeneId == -1)
            {
                // Yeni muayene
                if (cmbRandevu.SelectedIndex == -1 && !Uyar("Lütfen 'Bekliyor' durumunda bir randevu seçiniz.", "Randevu Seçilmedi", cmbRandevu)) return;

                int randevuIdYeni = ParseRandevuId(cmbRandevu.Text);

                // Aynı randevuya ikinci muayene kontrolü
                foreach (DataRow row in dtMuayeneler.Rows)
                {
                    if (Convert.ToInt32(row["randevu_id"]) == randevuIdYeni)
                    {
                        MessageBox.Show("Bu randevuya ait bir muayene kaydı zaten mevcut. Her randevuya yalnızca bir muayene yazılabilir.",
                            "Tekrar Muayene", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }

                int yeniMuayeneId = Convert.ToInt32(DbHelper.TekDegerAl(
                    @"INSERT INTO muayeneler (randevu_id, sikayet, bulgular, teshis_aciklamasi, muayene_tarihi)
                      VALUES (@rId, @sikayet, @bulgular, @teshis, CURRENT_DATE) RETURNING muayene_id;",
                    new NpgsqlParameter("@rId", randevuIdYeni),
                    new NpgsqlParameter("@sikayet", sikayet),
                    new NpgsqlParameter("@bulgular", bulgular),
                    new NpgsqlParameter("@teshis", teshis)));

                // Randevuyu 'Tamamlandı' yap + Reçete üst kaydını aç
                DbHelper.KomutCalistir("UPDATE randevular SET durum = 'Tamamlandı' WHERE randevu_id = @rId;",
                    new NpgsqlParameter("@rId", randevuIdYeni));

                int gecSure = int.TryParse(txtGecerlilikSuresi.Text.Trim(), out int gs) && gs > 0 ? gs : 7;
                string barkodTemiz = lblBarkod.Text.Split(' ')[0].Trim();
                DbHelper.KomutCalistir(
                    @"INSERT INTO receteler (muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi)
                      VALUES (@mId, @barkod, CURRENT_DATE, @sure);",
                    new NpgsqlParameter("@mId", yeniMuayeneId),
                    new NpgsqlParameter("@barkod", barkodTemiz),
                    new NpgsqlParameter("@sure", gecSure));

                VerileriYukle();
                MessageBox.Show("Muayene kaydedildi. Randevu 'Tamamlandı' olarak güncellendi.",
                    "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                // Güncelleme
                DbHelper.KomutCalistir(
                    "UPDATE muayeneler SET sikayet=@s, bulgular=@b, teshis_aciklamasi=@t WHERE muayene_id=@id;",
                    new NpgsqlParameter("@s", sikayet),
                    new NpgsqlParameter("@b", bulgular),
                    new NpgsqlParameter("@t", teshis),
                    new NpgsqlParameter("@id", seciliMuayeneId));

                if (int.TryParse(txtGecerlilikSuresi.Text.Trim(), out int gsGuncel) && gsGuncel > 0)
                {
                    DbHelper.KomutCalistir("UPDATE receteler SET gecerlilik_suresi=@sure WHERE muayene_id=@mId;",
                        new NpgsqlParameter("@sure", gsGuncel),
                        new NpgsqlParameter("@mId", seciliMuayeneId));
                }

                VerileriYukle();
                MessageBox.Show("Muayene güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            FormuTemizle();
        }

        private void BtnSilMuayene_Click(object sender, EventArgs e)
        {
            if (seciliMuayeneId == -1) { Uyar("Lütfen silinecek muayeneyi listeden seçiniz.", "Seçim Yok"); return; }

            if (MessageBox.Show("Bu muayene ve bağlı tüm reçete ilaçları ile tahlil kayıtları silinecektir.\nDevam etmek istiyor musunuz?",
                    "Muayene Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            int rId = seciliRandevuId;

            try
            {
                // ON DELETE CASCADE sayesinde reçete, reçete ilaçları ve tahliller de otomatik silinir
                DbHelper.KomutCalistir("DELETE FROM muayeneler WHERE muayene_id = @id;",
                    new NpgsqlParameter("@id", seciliMuayeneId));

                // Muayene silinince randevuyu tekrar 'Bekliyor' durumuna döndür
                if (rId > 0)
                {
                    DbHelper.KomutCalistir("UPDATE randevular SET durum = 'Bekliyor' WHERE randevu_id = @rId;",
                        new NpgsqlParameter("@rId", rId));
                }

                VerileriYukle();
                MessageBox.Show("Muayene silindi ve randevu tekrar 'Bekliyor' durumuna alındı.", "Silindi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                FormuTemizle();
            }
            catch (PostgresException ex) when (ex.SqlState == "23503")
            {
                MessageBox.Show("Bu muayeneye bağlı korunmalı kayıtlar (fatura vb.) bulunduğu için silinemez!",
                    "İlişkili Kayıt Koruması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // =========================================================================
        // 8. REÇETE İLAÇ EKLE / ÇIKAR
        // =========================================================================
        private void BtnIlacEkle_Click(object sender, EventArgs e)
        {
            if (seciliMuayeneId == -1) { Uyar("Önce bir muayene seçiniz veya kaydediniz.", "Muayene Yok"); return; }
            if (cmbIlac.SelectedIndex == -1) { Uyar("Lütfen eklenecek ilacı seçiniz.", "İlaç Seçilmedi"); return; }

            if (!int.TryParse(txtDoz.Text.Trim(), out int dozMg) || dozMg <= 0)
            { Uyar("Doz (mg) pozitif bir tam sayı olmalıdır (harf girilemez).", "Geçersiz Doz", txtDoz); return; }
            string doz = $"{dozMg} mg";
            if (!int.TryParse(txtKutuAdedi.Text.Trim(), out int kutu) || kutu <= 0)
            { Uyar("Kutu adedi pozitif bir tam sayı olmalıdır.", "Geçersiz Değer", txtKutuAdedi); return; }
            if (!int.TryParse(txtKullanimSuresi.Text.Trim(), out int sure) || sure <= 0)
            { Uyar("Kullanım süresi pozitif bir tam sayı (gün) olmalıdır.", "Geçersiz Değer", txtKullanimSuresi); return; }

            int ilacId = Convert.ToInt32(dtIlaclar.Rows[cmbIlac.SelectedIndex]["ilac_id"]);
            string ilacAdi = cmbIlac.Text;

            // Aynı ilaç aynı reçeteye iki kez eklenemesin
            foreach (DataRow row in dtReceteIlaclari.Rows)
            {
                if (Convert.ToInt32(row["ilac_id"]) == ilacId)
                {
                    MessageBox.Show($"'{ilacAdi}' bu reçeteye zaten eklenmiştir.", "Tekrar İlaç",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // Seçili muayeneye ait reçete kaydı yoksa oluştur
            object? recObj = DbHelper.TekDegerAl(
                "SELECT recete_id FROM receteler WHERE muayene_id = @mId;",
                new NpgsqlParameter("@mId", seciliMuayeneId));

            int gecSure = int.TryParse(txtGecerlilikSuresi.Text.Trim(), out int gs) && gs > 0 ? gs : 7;
            int receteId;
            string barkodTemiz = lblBarkod.Text.Split(' ')[0].Trim();
            if (recObj != null && recObj != DBNull.Value)
            {
                receteId = Convert.ToInt32(recObj);
                DbHelper.KomutCalistir("UPDATE receteler SET gecerlilik_suresi=@sure WHERE recete_id=@rId;",
                    new NpgsqlParameter("@sure", gecSure),
                    new NpgsqlParameter("@rId", receteId));
            }
            else
            {
                receteId = Convert.ToInt32(DbHelper.TekDegerAl(
                    @"INSERT INTO receteler (muayene_id, barkod_no, yazilma_tarihi, gecerlilik_suresi)
                      VALUES (@mId, @barkod, CURRENT_DATE, @sure) RETURNING recete_id;",
                    new NpgsqlParameter("@mId", seciliMuayeneId),
                    new NpgsqlParameter("@barkod", barkodTemiz),
                    new NpgsqlParameter("@sure", gecSure)));
            }

            DbHelper.KomutCalistir(
                @"INSERT INTO recete_ilaclari (recete_id, ilac_id, doz, kutu_adedi, kullanim_suresi)
                  VALUES (@rId, @iId, @doz, @kutu, @sure);",
                new NpgsqlParameter("@rId", receteId),
                new NpgsqlParameter("@iId", ilacId),
                new NpgsqlParameter("@doz", doz),
                new NpgsqlParameter("@kutu", kutu),
                new NpgsqlParameter("@sure", sure));

            YukleReceteIlaclari(seciliMuayeneId);

            cmbIlac.SelectedIndex = -1;
            txtDoz.Clear(); txtKutuAdedi.Clear(); txtKullanimSuresi.Clear();
        }

        private void BtnIlacCikar_Click(object sender, EventArgs e)
        {
            if (dgvReceteIlac.SelectedRows.Count == 0) { Uyar("Lütfen çıkarılacak ilacı seçiniz.", "Seçim Yok"); return; }

            int id = Convert.ToInt32(dgvReceteIlac.SelectedRows[0].Cells["id"].Value);
            DbHelper.KomutCalistir("DELETE FROM recete_ilaclari WHERE id = @id;",
                new NpgsqlParameter("@id", id));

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
            DateTime istekTarihi = dtpTahlilIstek.Value.Date;
            string sonuc = txtSonucDegeri.Text.Trim();
            bool goruntuleme = GoruntulemeTahliliMi(tur);
            string? referans = goruntuleme ? null : txtReferansAraligi.Text.Trim();

            // Durum otomatik belirlenir: Sonuç boş veya '-' ise 'İstendi', gerçek sonuç girildiyse 'Sonuçlandı'
            bool sonucVar = !string.IsNullOrWhiteSpace(sonuc) && sonuc != "-";
            string durum = sonucVar ? "Sonuçlandı" : "İstendi";

            // Aynı muayenede aynı tahlil türü zaten varsa (tablodan seçilmemiş olsa bile) yenisini ekleme, mevcut kaydı güncelle!
            int hedefTahlilId = seciliTahlilId;
            if (hedefTahlilId == -1)
            {
                object? mevcutObj = DbHelper.TekDegerAl(
                    "SELECT tahlil_id FROM tahlil_sonuclari WHERE muayene_id = @mId AND tahlil_turu = @tur ORDER BY tahlil_id DESC LIMIT 1;",
                    new NpgsqlParameter("@mId", seciliMuayeneId),
                    new NpgsqlParameter("@tur", tur));
                if (mevcutObj != null && mevcutObj != DBNull.Value)
                    hedefTahlilId = Convert.ToInt32(mevcutObj);
            }

            // Seçilen tahlil türüne göre hizmet_tarifeleri'nden tarife_id eşleştir
            object? tarifeObj = DbHelper.TekDegerAl(
                @"SELECT tarife_id FROM hizmet_tarifeleri
                  WHERE kategori = 'Tahlil / Görüntüleme' AND hizmet_adi ILIKE @ad
                  LIMIT 1;",
                new NpgsqlParameter("@ad", tur + "%"));
            object tarifeVal = tarifeObj ?? DBNull.Value;
            object refVal = string.IsNullOrEmpty(referans) ? DBNull.Value : referans;

            if (hedefTahlilId != -1)
            {
                DbHelper.KomutCalistir(
                    @"UPDATE tahlil_sonuclari
                      SET tahlil_turu=@tur, istek_tarihi=@tarih, sonuc_degeri=@sonuc,
                          referans_araligi=@ref, durum=@durum, tarife_id=@tId
                      WHERE tahlil_id=@id;",
                    new NpgsqlParameter("@tur", tur),
                    new NpgsqlParameter("@tarih", istekTarihi),
                    new NpgsqlParameter("@sonuc", sonucVar ? sonuc : (object)DBNull.Value),
                    new NpgsqlParameter("@ref", refVal),
                    new NpgsqlParameter("@durum", durum),
                    new NpgsqlParameter("@tId", tarifeVal),
                    new NpgsqlParameter("@id", hedefTahlilId));
            }
            else
            {
                DbHelper.KomutCalistir(
                    @"INSERT INTO tahlil_sonuclari (muayene_id, tahlil_turu, istek_tarihi, sonuc_degeri, referans_araligi, durum, tarife_id)
                      VALUES (@mId, @tur, @tarih, @sonuc, @ref, @durum, @tId);",
                    new NpgsqlParameter("@mId", seciliMuayeneId),
                    new NpgsqlParameter("@tur", tur),
                    new NpgsqlParameter("@tarih", istekTarihi),
                    new NpgsqlParameter("@sonuc", sonucVar ? sonuc : (object)DBNull.Value),
                    new NpgsqlParameter("@ref", refVal),
                    new NpgsqlParameter("@durum", durum),
                    new NpgsqlParameter("@tId", tarifeVal));
            }

            YukleTahliller(seciliMuayeneId);
            TahlilFormunuTemizle();
        }

        private void BtnTahlilSil_Click(object sender, EventArgs e)
        {
            if (seciliTahlilId == -1) { Uyar("Lütfen silinecek tahlili alttaki tablodan seçiniz.", "Seçim Yok"); return; }

            DbHelper.KomutCalistir("DELETE FROM tahlil_sonuclari WHERE tahlil_id = @id;",
                new NpgsqlParameter("@id", seciliTahlilId));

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
            dgvTahlil.DataSource = null; dgvTahlil.DataSource = new DataTable();
            dgvMuayeneler.ClearSelection();
        }

        private static bool GoruntulemeTahliliMi(string tur)
        {
            return tur.StartsWith("EKG", StringComparison.OrdinalIgnoreCase)
                || tur.StartsWith("Röntgen", StringComparison.OrdinalIgnoreCase)
                || tur.StartsWith("Ultrason", StringComparison.OrdinalIgnoreCase)
                || tur.StartsWith("Ekokardiyografi", StringComparison.OrdinalIgnoreCase)
                || tur.StartsWith("BT", StringComparison.OrdinalIgnoreCase)
                || tur.StartsWith("MR", StringComparison.OrdinalIgnoreCase);
        }

        // Laboratuvar tahlillerinde Referans Aralığı aktif & önerili; Görüntüleme/EKG'de devre dışı bırakılır.
        private void TahlilTuruneGoreFormuAyarla()
        {
            string tur = cmbTahlilTuru.Text;
            if (GoruntulemeTahliliMi(tur))
            {
                lblSonucDegeri.Text = "Rapor / Görüntüleme Bulgusu";
                lblReferansAraligi.Text = "Referans Aralığı";
                txtReferansAraligi.Clear();
                txtReferansAraligi.Enabled = false;
            }
            else
            {
                lblSonucDegeri.Text = "Sonuç Değeri";
                lblReferansAraligi.Text = "Referans Aralığı";
                txtReferansAraligi.Enabled = true;
                if (string.IsNullOrWhiteSpace(txtReferansAraligi.Text))
                {
                    if (tur.StartsWith("Tam Kan", StringComparison.OrdinalIgnoreCase))
                        txtReferansAraligi.Text = "WBC: 4.5-11.0 / HGB: 12-16 g/dL";
                    else if (tur.StartsWith("Biyokimya", StringComparison.OrdinalIgnoreCase))
                        txtReferansAraligi.Text = "Glukoz: 70-100 mg/dL";
                    else if (tur.StartsWith("İdrar", StringComparison.OrdinalIgnoreCase))
                        txtReferansAraligi.Text = "pH: 4.5-8.0, Protein: Negatif";
                    else if (tur.StartsWith("Hormon", StringComparison.OrdinalIgnoreCase))
                        txtReferansAraligi.Text = "TSH: 0.4-4.0 mIU/L";
                    else if (tur.Contains("D Vitamini", StringComparison.OrdinalIgnoreCase))
                        txtReferansAraligi.Text = "30 - 100 ng/mL";
                }
            }
        }

        private void TahlilFormunuTemizle()
        {
            seciliTahlilId = -1;
            cmbTahlilTuru.SelectedIndex = -1;
            dtpTahlilIstek.Value = DateTime.Today;
            txtSonucDegeri.Clear(); txtReferansAraligi.Clear();
            lblSonucDegeri.Text = "Sonuç Değeri";
            lblReferansAraligi.Text = "Referans Aralığı";
            txtReferansAraligi.Enabled = true;
            cmbTahlilDurum.SelectedIndex = 0;
            dgvTahlil?.ClearSelection();
        }

        // =========================================================================
        // 11. YARDIMCI: Randevu ID parse
        // =========================================================================
        private static int ParseRandevuId(string cmbText)
        {
            // Format: "... [ID:3]"
            int start = cmbText.LastIndexOf("[ID:", StringComparison.Ordinal);
            int end = cmbText.LastIndexOf(']');
            if (start < 0 || end <= start + 4) return -1;
            return int.TryParse(cmbText.Substring(start + 4, end - start - 4).Trim(), out int id) ? id : -1;
        }
    }
}
