using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    // =========================================================================
    // YATAN HASTA, ODA VE YATAK YÖNETİMİ
    // Kullanılan Tablolar (veritabani_kurulum.sql ile birebir uyumlu):
    //   1) odalar          (oda_id, oda_numarasi, kat, oda_tipi, gunluk_ucret)
    //   2) yataklar        (yatak_id, oda_id, yatak_numarasi, dolu_mu)
    //   3) yatis_kayitlari (yatis_id, hasta_id, yatak_id, sorumlu_doktor_id, giris_tarihi, cikis_tarihi)
    // =========================================================================
    public class UcYatanHastaOda : UserControl
    {
        private DataTable dtOdalar;        // odalar
        private DataTable dtYataklar;      // yataklar (+ oda bilgisi)
        private DataTable dtYatislar;      // yatis_kayitlari (+ hasta, yatak, oda, doktor)

        private DataGridView dgvYatislar, dgvYataklar, dgvOdalar;
        private TextBox txtAra, txtHastaTc, txtHastaAdSoyad;
        private ComboBox cmbOda, cmbYatak, cmbDoktor;
        private DateTimePicker dtpGirisTarihi, dtpCikisTarihi;

        private int seciliYatisId = -1;
        private int eskiYatakId = -1;

        public UcYatanHastaOda()
        {
            this.BackColor = ThemeColors.ContentBg;
            InitDummyData();
            BuildUI();
            YenileGridler();
        }

        // =========================================================================
        // 1. GEÇİCİ VERİLER (İLERİDE SQL SELECT SORGULARI BURAYA YAZILACAK)
        // =========================================================================
        private void InitDummyData()
        {
            // --- 1) odalar ---
            // TODO [SQL - SELECT]:
            // SELECT oda_id, oda_numarasi, kat, oda_tipi, gunluk_ucret FROM odalar ORDER BY oda_numarasi;
            dtOdalar = new DataTable();
            dtOdalar.Columns.Add("oda_id", typeof(int));
            dtOdalar.Columns.Add("Oda No", typeof(string));
            dtOdalar.Columns.Add("Kat", typeof(string));
            dtOdalar.Columns.Add("Oda Tipi", typeof(string));
            dtOdalar.Columns.Add("Günlük Ücret (₺)", typeof(decimal));

            dtOdalar.Rows.Add(1, "101", "1. Kat", "Standart", 750.00m);
            dtOdalar.Rows.Add(2, "102", "1. Kat", "Standart", 750.00m);
            dtOdalar.Rows.Add(3, "201", "2. Kat", "VIP", 1800.00m);
            dtOdalar.Rows.Add(4, "202", "2. Kat", "VIP", 1800.00m);
            dtOdalar.Rows.Add(5, "YB-1", "Zemin", "Yoğun Bakım", 3000.00m);
            dtOdalar.Rows.Add(6, "YB-2", "Zemin", "Yoğun Bakım", 3000.00m);

            // --- 2) yataklar ---
            // TODO [SQL - SELECT]:
            // SELECT y.yatak_id, y.oda_id, o.oda_numarasi, o.oda_tipi, y.yatak_numarasi, y.dolu_mu
            // FROM yataklar y
            // JOIN odalar o ON y.oda_id = o.oda_id
            // ORDER BY o.oda_numarasi, y.yatak_numarasi;
            dtYataklar = new DataTable();
            dtYataklar.Columns.Add("yatak_id", typeof(int));
            dtYataklar.Columns.Add("oda_id", typeof(int));
            dtYataklar.Columns.Add("Oda No", typeof(string));
            dtYataklar.Columns.Add("Oda Tipi", typeof(string));
            dtYataklar.Columns.Add("Yatak No", typeof(string));
            dtYataklar.Columns.Add("dolu_mu", typeof(bool));
            dtYataklar.Columns.Add("Durum", typeof(string));

            dtYataklar.Rows.Add(1, 1, "101", "Standart", "Y-1", true, "Dolu");
            dtYataklar.Rows.Add(2, 1, "101", "Standart", "Y-2", false, "Boş");
            dtYataklar.Rows.Add(3, 2, "102", "Standart", "Y-1", false, "Boş");
            dtYataklar.Rows.Add(4, 2, "102", "Standart", "Y-2", false, "Boş");
            dtYataklar.Rows.Add(5, 3, "201", "VIP", "Y-1", false, "Boş");
            dtYataklar.Rows.Add(6, 4, "202", "VIP", "Y-1", true, "Dolu");
            dtYataklar.Rows.Add(7, 5, "YB-1", "Yoğun Bakım", "Y-1", false, "Boş");
            dtYataklar.Rows.Add(8, 6, "YB-2", "Yoğun Bakım", "Y-1", false, "Boş");

            // --- 3) yatis_kayitlari ---
            // TODO [SQL - SELECT]:
            // SELECT yk.yatis_id, yk.yatak_id, k.tc_kimlik, (k.ad || ' ' || k.soyad) AS hasta_ad_soyad,
            //        o.oda_numarasi, yt.yatak_numarasi, o.oda_tipi,
            //        (dk.ad || ' ' || dk.soyad) AS sorumlu_doktor,
            //        yk.giris_tarihi, yk.cikis_tarihi
            // FROM yatis_kayitlari yk
            // JOIN hastalar h ON yk.hasta_id = h.hasta_id
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // JOIN yataklar yt ON yk.yatak_id = yt.yatak_id
            // JOIN odalar o ON yt.oda_id = o.oda_id
            // JOIN doktorlar d ON yk.sorumlu_doktor_id = d.doktor_id
            // JOIN kisiler dk ON d.doktor_id = dk.kisi_id
            // ORDER BY yk.giris_tarihi DESC;
            dtYatislar = new DataTable();
            dtYatislar.Columns.Add("yatis_id", typeof(int));
            dtYatislar.Columns.Add("yatak_id", typeof(int));
            dtYatislar.Columns.Add("Hasta TC", typeof(string));
            dtYatislar.Columns.Add("Hasta Ad Soyad", typeof(string));
            dtYatislar.Columns.Add("Oda No", typeof(string));
            dtYatislar.Columns.Add("Yatak No", typeof(string));
            dtYatislar.Columns.Add("Oda Tipi", typeof(string));
            dtYatislar.Columns.Add("Sorumlu Doktor", typeof(string));
            dtYatislar.Columns.Add("Giriş Tarihi", typeof(string));
            dtYatislar.Columns.Add("Çıkış Tarihi", typeof(string));

            dtYatislar.Rows.Add(1, 1, "12907520331", "Ahmet Yılmaz", "101", "Y-1", "Standart",
                "Dr. Ali Arda Dilek", DateTime.Today.AddDays(-3).ToString("yyyy-MM-dd"), "");
            dtYatislar.Rows.Add(2, 5, "35678901235", "Mehmet Demir", "201", "Y-1", "VIP",
                "Dr. Oktay Sürmeli", DateTime.Today.AddDays(-5).ToString("yyyy-MM-dd"), DateTime.Today.ToString("yyyy-MM-dd"));
            dtYatislar.Rows.Add(3, 6, "52345678901", "Emre Arslan", "202", "Y-1", "VIP",
                "Dr. Yusuf Sunav", DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd"), "");
            dtYatislar.Rows.Add(4, 7, "63456789012", "Fatma Yıldız", "YB-1", "Y-1", "Yoğun Bakım",
                "Dr. Ali Arda Dilek", DateTime.Today.AddDays(-4).ToString("yyyy-MM-dd"), DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd"));
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            // ÜST BAŞLIK
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label
            {
                Text = "YATAN HASTA, ODA VE YATAK YÖNETİMİ",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };
            var btnYeni = CreateActionButton("Yeni Yatış Kaydı", ThemeColors.DarkButton, 155, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 160, 8);
            btnYeni.Click += (s, e) => FormuTemizle();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // ARAMA ÇUBUĞU
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "Hasta TC / Oda Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(155, 11), MaxLength = 20 };
            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(385, 10);
            btnSorgula.Click += BtnSorgula_Click;
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula });

            // SAĞ FORM PANELİ
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, BackColor = ThemeColors.ContentBg, AutoScroll = true };
            int y = 5;

            txtHastaTc = AddFormField(pnlForm, "Hasta TC Kimlik No (11 Hane)", ref y);
            txtHastaTc.MaxLength = 11;
            txtHastaTc.KeyPress += SadeceRakam_KeyPress;

            txtHastaAdSoyad = AddFormField(pnlForm, "Hasta Ad Soyad", ref y);
            txtHastaAdSoyad.KeyPress += SadeceHarf_KeyPress;

            // Oda Seçimi -> Yatakları filtreler
            cmbOda = AddComboField(pnlForm, "Oda Seçimi", Array.Empty<string>(), ref y);
            foreach (DataRow r in dtOdalar.Rows)
                cmbOda.Items.Add($"{r["Oda No"]} - {r["Oda Tipi"]} ({r["Kat"]})");
            cmbOda.SelectedIndexChanged += (s, e) => YataklariDoldur();

            // Yatak Seçimi (yataklar.yatak_id)
            cmbYatak = AddComboField(pnlForm, "Yatak Seçimi (yataklar)", Array.Empty<string>(), ref y);

            // Sorumlu Doktor (yatis_kayitlari.sorumlu_doktor_id)
            cmbDoktor = AddComboField(pnlForm, "Sorumlu Doktor", new[] { "Dr. Ali Arda Dilek", "Dr. Yusuf Sunav", "Dr. Oktay Sürmeli" }, ref y);

            // Giriş Tarihi (yatis_kayitlari.giris_tarihi)
            pnlForm.Controls.Add(MakeLabel("Giriş Tarihi", 20, y));
            dtpGirisTarihi = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlForm.Controls.Add(dtpGirisTarihi);
            y += 54;

            // Çıkış Tarihi (yatis_kayitlari.cikis_tarihi - Nullable)
            pnlForm.Controls.Add(MakeLabel("Çıkış Tarihi (Taburcu olduysa işaretle)", 20, y));
            dtpCikisTarihi = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), Format = DateTimePickerFormat.Short, Value = DateTime.Today, ShowCheckBox = true, Checked = false };
            pnlForm.Controls.Add(dtpCikisTarihi);
            y += 60;

            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 40);
            btnKaydet.Location = new Point(20, y);
            btnKaydet.Click += BtnKaydet_Click;

            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 100, 40);
            btnSil.Location = new Point(190, y);
            btnSil.Click += BtnSil_Click;

            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // ORTA SEKMELER: Yatış Kayıtları / Yatak Durumu / Odalar
            var tabAlt = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10f) };

            var pageYatis = new TabPage("  Yatış Kayıtları  ");
            dgvYatislar = CreateDgv();
            dgvYatislar.CellClick += DgvYatislar_CellClick;
            pageYatis.Controls.Add(dgvYatislar);

            var pageYatak = new TabPage("  Yatak Durumu (yataklar)  ");
            dgvYataklar = CreateDgv();
            dgvYataklar.DataBindingComplete += (s, e) => RenklendirYataklar();
            pageYatak.Controls.Add(dgvYataklar);

            var pageOda = new TabPage("  Odalar (odalar)  ");
            dgvOdalar = CreateDgv();
            pageOda.Controls.Add(dgvOdalar);

            tabAlt.TabPages.AddRange(new[] { pageYatis, pageYatak, pageOda });

            this.Controls.Add(tabAlt);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        private void YenileGridler()
        {
            dgvYatislar.DataSource = null;
            dgvYatislar.DataSource = dtYatislar;
            AyarlaSutunlar(dgvYatislar, new[] { "yatis_id", "yatak_id" });

            dgvYataklar.DataSource = null;
            dgvYataklar.DataSource = dtYataklar;
            AyarlaSutunlar(dgvYataklar, new[] { "yatak_id", "oda_id", "dolu_mu" });
            RenklendirYataklar();

            dgvOdalar.DataSource = null;
            dgvOdalar.DataSource = dtOdalar;
            AyarlaSutunlar(dgvOdalar, new[] { "oda_id" });
        }

        private static void AyarlaSutunlar(DataGridView dgv, string[] gizli)
        {
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            foreach (var g in gizli)
                if (dgv.Columns.Contains(g)) dgv.Columns[g].Visible = false;

            for (int i = dgv.Columns.Count - 1; i >= 0; i--)
                if (dgv.Columns[i].Visible)
                {
                    dgv.Columns[i].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    break;
                }
        }

        private void RenklendirYataklar()
        {
            foreach (DataGridViewRow row in dgvYataklar.Rows)
            {
                bool dolu = row.Cells["Durum"].Value?.ToString() == "Dolu";
                row.DefaultCellStyle.BackColor = dolu ? Color.FromArgb(255, 230, 230) : Color.FromArgb(230, 255, 230);
            }
        }

        private void YataklariDoldur()
        {
            cmbYatak.Items.Clear();
            if (cmbOda.SelectedIndex == -1) return;

            string odaNo = cmbOda.Text.Split('-')[0].Trim();
            foreach (DataRow r in dtYataklar.Rows)
            {
                if (r["Oda No"].ToString() == odaNo)
                    cmbYatak.Items.Add($"{r["Yatak No"]} ({r["Durum"]}) [ID:{r["yatak_id"]}]");
            }
            if (cmbYatak.Items.Count > 0) cmbYatak.SelectedIndex = 0;
        }

        // =========================================================================
        // 3. İŞLEM OLAYLARI (EKLE / GÜNCELLE / SİL / ARA)
        // =========================================================================
        private void BtnSorgula_Click(object? sender, EventArgs e)
        {
            string f = txtAra.Text.Trim().Replace("'", "''");
            // TODO [SQL - SELECT WHERE]:
            // WHERE k.tc_kimlik LIKE @filtre OR o.oda_numarasi ILIKE @filtre;
            dtYatislar.DefaultView.RowFilter = string.IsNullOrEmpty(f) ? "" :
                $"[Hasta TC] LIKE '%{f}%' OR [Hasta Ad Soyad] LIKE '%{f}%' OR [Oda No] LIKE '%{f}%'";
        }

        private void DgvYatislar_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvYatislar.Rows[e.RowIndex];

            seciliYatisId = Convert.ToInt32(row.Cells["yatis_id"].Value);
            eskiYatakId = Convert.ToInt32(row.Cells["yatak_id"].Value);

            txtHastaTc.Text = row.Cells["Hasta TC"].Value?.ToString() ?? "";
            txtHastaAdSoyad.Text = row.Cells["Hasta Ad Soyad"].Value?.ToString() ?? "";

            string odaNo = row.Cells["Oda No"].Value?.ToString() ?? "";
            foreach (var item in cmbOda.Items)
                if (item.ToString()!.StartsWith(odaNo + " -")) { cmbOda.SelectedItem = item; break; }

            foreach (var item in cmbYatak.Items)
                if (item.ToString()!.Contains($"[ID:{eskiYatakId}]")) { cmbYatak.SelectedItem = item; break; }

            cmbDoktor.Text = row.Cells["Sorumlu Doktor"].Value?.ToString() ?? "";

            if (DateTime.TryParse(row.Cells["Giriş Tarihi"].Value?.ToString(), out var gt))
                dtpGirisTarihi.Value = gt;

            string cikisStr = row.Cells["Çıkış Tarihi"].Value?.ToString() ?? "";
            dtpCikisTarihi.Checked = DateTime.TryParse(cikisStr, out var ct);
            if (dtpCikisTarihi.Checked) dtpCikisTarihi.Value = ct;
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            string tc = txtHastaTc.Text.Trim();
            string adSoyad = txtHastaAdSoyad.Text.Trim();

            if (tc.Length != 11 || !tc.All(char.IsDigit))
            {
                MessageBox.Show("Hasta TC Kimlik Numarası 11 haneli ve sadece rakam olmalıdır.", "Geçersiz TC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaTc.Focus(); return;
            }
            if (string.IsNullOrWhiteSpace(adSoyad) || !adSoyad.All(c => char.IsLetter(c) || char.IsWhiteSpace(c)))
            {
                MessageBox.Show("Hasta Ad Soyad boş olamaz ve sadece harflerden oluşmalıdır.", "Geçersiz Ad Soyad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaAdSoyad.Focus(); return;
            }
            if (cmbOda.SelectedIndex == -1 || cmbYatak.SelectedIndex == -1 || cmbDoktor.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Oda, Yatak ve Sorumlu Doktor seçimlerini yapınız.", "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (dtpCikisTarihi.Checked && dtpCikisTarihi.Value.Date < dtpGirisTarihi.Value.Date)
            {
                MessageBox.Show("Çıkış tarihi, giriş tarihinden önce olamaz.", "Geçersiz Tarih", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int secilenYatakId = ParseYatakId(cmbYatak.Text);
            DataRow? yatakRow = dtYataklar.Rows.Cast<DataRow>().FirstOrDefault(r => (int)r["yatak_id"] == secilenYatakId);
            if (yatakRow == null) return;

            bool aktifYatis = !dtpCikisTarihi.Checked;
            if (aktifYatis && (bool)yatakRow["dolu_mu"] && secilenYatakId != eskiYatakId)
            {
                MessageBox.Show("Seçilen yatak şu an DOLU! Lütfen boş bir yatak seçiniz.", "Yatak Dolu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string odaNo = yatakRow["Oda No"].ToString()!;
            string yatakNo = yatakRow["Yatak No"].ToString()!;
            string odaTipi = yatakRow["Oda Tipi"].ToString()!;
            string girisTarihi = dtpGirisTarihi.Value.ToString("yyyy-MM-dd");
            string cikisTarihi = dtpCikisTarihi.Checked ? dtpCikisTarihi.Value.ToString("yyyy-MM-dd") : "";

            if (seciliYatisId == -1)
            {
                // TODO [SQL - INSERT]:
                // INSERT INTO yatis_kayitlari (hasta_id, yatak_id, sorumlu_doktor_id, giris_tarihi, cikis_tarihi)
                // VALUES (@hastaId, @yatakId, @sorumluDoktorId, @girisTarihi, @cikisTarihi);
                // TODO [SQL - TRIGGER]: Yeni yatış eklendiğinde yataklar.dolu_mu = TRUE yapan trigger çalışır.
                int yeniId = dtYatislar.Rows.Count > 0 ? Convert.ToInt32(dtYatislar.Compute("MAX(yatis_id)", "")) + 1 : 1;
                dtYatislar.Rows.Add(yeniId, secilenYatakId, tc, adSoyad, odaNo, yatakNo, odaTipi, cmbDoktor.Text, girisTarihi, cikisTarihi);
            }
            else
            {
                // TODO [SQL - UPDATE]:
                // UPDATE yatis_kayitlari
                // SET yatak_id = @yatakId, sorumlu_doktor_id = @sorumluDoktorId,
                //     giris_tarihi = @girisTarihi, cikis_tarihi = @cikisTarihi
                // WHERE yatis_id = @seciliYatisId;
                // TODO [SQL - TRIGGER]: cikis_tarihi girildiğinde (taburcu) yataklar.dolu_mu = FALSE yapan trigger çalışır.
                if (eskiYatakId != -1 && eskiYatakId != secilenYatakId)
                    YatakDurumuGuncelle(eskiYatakId, false);

                foreach (DataRow row in dtYatislar.Rows)
                {
                    if ((int)row["yatis_id"] == seciliYatisId)
                    {
                        row["yatak_id"] = secilenYatakId;
                        row["Hasta TC"] = tc;
                        row["Hasta Ad Soyad"] = adSoyad;
                        row["Oda No"] = odaNo;
                        row["Yatak No"] = yatakNo;
                        row["Oda Tipi"] = odaTipi;
                        row["Sorumlu Doktor"] = cmbDoktor.Text;
                        row["Giriş Tarihi"] = girisTarihi;
                        row["Çıkış Tarihi"] = cikisTarihi;
                        break;
                    }
                }
            }

            // Trigger simülasyonu: Çıkış tarihi boşsa yatak DOLU, doluysa (taburcu) yatak BOŞ olur
            YatakDurumuGuncelle(secilenYatakId, aktifYatis);
            YenileGridler();
            FormuTemizle();
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            if (seciliYatisId == -1) return;
            if (MessageBox.Show("Seçili yatış kaydı silinecek. Onaylıyor musunuz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            // TODO [SQL - DELETE]:
            // DELETE FROM yatis_kayitlari WHERE yatis_id = @seciliYatisId;
            foreach (DataRow row in dtYatislar.Rows)
            {
                if ((int)row["yatis_id"] == seciliYatisId)
                {
                    int yId = (int)row["yatak_id"];
                    dtYatislar.Rows.Remove(row);
                    YatakDurumuGuncelle(yId, false);
                    break;
                }
            }
            YenileGridler();
            FormuTemizle();
        }

        private void YatakDurumuGuncelle(int yatakId, bool doluMu)
        {
            // TODO [SQL - UPDATE / TRIGGER]: UPDATE yataklar SET dolu_mu = @doluMu WHERE yatak_id = @yatakId;
            foreach (DataRow r in dtYataklar.Rows)
            {
                if ((int)r["yatak_id"] == yatakId)
                {
                    r["dolu_mu"] = doluMu;
                    r["Durum"] = doluMu ? "Dolu" : "Boş";
                    break;
                }
            }
        }

        private void FormuTemizle()
        {
            seciliYatisId = -1;
            eskiYatakId = -1;
            txtHastaTc.Clear();
            txtHastaAdSoyad.Clear();
            cmbOda.SelectedIndex = -1;
            cmbYatak.Items.Clear();
            cmbDoktor.SelectedIndex = -1;
            dtpGirisTarihi.Value = DateTime.Today;
            dtpCikisTarihi.Checked = false;
            dtpCikisTarihi.Value = DateTime.Today;
            dgvYatislar.ClearSelection();
        }

        // =========================================================================
        // 4. YARDIMCI METOTLAR
        // =========================================================================
        private static int ParseYatakId(string text)
        {
            int start = text.LastIndexOf("[ID:", StringComparison.Ordinal);
            int end = text.LastIndexOf(']');
            if (start < 0 || end <= start + 4) return -1;
            return int.TryParse(text.Substring(start + 4, end - start - 4), out int id) ? id : -1;
        }

        private void SadeceRakam_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void SadeceHarf_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && !char.IsWhiteSpace(e.KeyChar)) e.Handled = true;
        }

        private TextBox AddFormField(Panel parent, string label, ref int y)
        {
            parent.Controls.Add(MakeLabel(label, 20, y));
            var txt = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20) };
            parent.Controls.Add(txt);
            y += 54;
            return txt;
        }

        private ComboBox AddComboField(Panel parent, string label, string[] items, ref int y)
        {
            parent.Controls.Add(MakeLabel(label, 20, y));
            var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), DropDownStyle = ComboBoxStyle.DropDownList };
            cmb.Items.AddRange(items);
            parent.Controls.Add(cmb);
            y += 54;
            return cmb;
        }

        private static Label MakeLabel(string text, int x, int y) =>
            new Label { Text = text, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(x, y) };

        private static Button CreateActionButton(string text, Color bg, int w, int h)
        {
            var btn = new Button { Text = text, BackColor = bg, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Size = new Size(w, h), Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static DataGridView CreateDgv()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false,
                EnableHeadersVisualStyles = false, Font = new Font("Segoe UI", 9.5f), RowTemplate = { Height = 32 }
            };
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SidebarBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 36;
            return dgv;
        }
    }
}
