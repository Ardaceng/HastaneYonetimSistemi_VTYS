using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    // =========================================================================
    // YATAN HASTA & ODA YÖNETİMİ
    // İş Kuralları:
    //   - Hasta TC kimlik numarası tam 11 haneli ve yalnızca rakamlardan oluşmalıdır.
    //   - Ad ve Soyad alanları yalnızca harf içermelidir (boşluk dahil).
    //   - Yatış tarihi bugünden geri olamaz (geçmiş tarih kabul edilmez).
    //   - Taburcu tarihi yatış tarihinden önce olamaz.
    //   - Aynı oda numarasında doluluk kapasitesi kontrolü yapılır
    //     (gerçek DB geçişinde: SELECT COUNT(*) FROM yatis_kayitlari WHERE oda_id=@odaId AND durum='Yatıyor').
    //   - Oda tipi: Tek Kişilik / Çift Kişilik / 3 Kişilik / Yoğun Bakım.
    //   - Durum: Yatıyor / Taburcu / Transfer.
    // =========================================================================
    public class UcYatanHastaOda : UserControl
    {
        // ---- Veri tabloları ----
        private DataTable dtYatislar;   // yatis_kayitlari
        private DataTable dtOdalar;     // odalar (oda no, kat, tip)

        // ---- Üst grid ----
        private DataGridView dgvYatislar;
        private TextBox txtAra;

        // ---- Sağ form – Yatış kaydı ----
        private TextBox txtHastaTc, txtHastaAdSoyad;
        private ComboBox cmbOda, cmbDoktor, cmbDurum;
        private DateTimePicker dtpYatisTarihi, dtpTaburcuTarihi;
        private TextBox txtTani, txtNotlar;

        // ---- Alt sekme – Oda listesi ----
        private DataGridView dgvOdalar;

        private int seciliYatisId = -1;

        public UcYatanHastaOda()
        {
            this.BackColor = ThemeColors.ContentBg;
            InitDummyData();
            BuildUI();

            // Grid sütun ayarları
            dgvYatislar.Columns["yatis_id"].Visible = false;
            dgvYatislar.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgvYatislar.Columns["Tanı / Durum"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            foreach (DataGridViewColumn c in dgvYatislar.Columns) c.MinimumWidth = 70;
        }

        // =========================================================================
        // 1. GEÇİCİ VERİLER
        // =========================================================================
        private void InitDummyData()
        {
            // TODO [SQL - SELECT – Yatış Listesi]:
            // SELECT y.yatis_id, k.tc_kimlik, (k.ad || ' ' || k.soyad) AS hasta_ad_soyad,
            //        o.oda_no, o.oda_tipi, o.kat,
            //        (dk.ad || ' ' || dk.soyad) AS sorumlu_doktor,
            //        y.yatis_tarihi, y.taburcu_tarihi, y.tani, y.durum, y.notlar
            // FROM yatis_kayitlari y
            // JOIN hastalar h ON y.hasta_id = h.hasta_id
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // JOIN odalar o ON y.oda_id = o.oda_id
            // JOIN doktorlar d ON y.doktor_id = d.doktor_id
            // JOIN kisiler dk ON d.doktor_id = dk.kisi_id
            // ORDER BY y.yatis_tarihi DESC;

            dtYatislar = new DataTable();
            dtYatislar.Columns.Add("yatis_id", typeof(int));
            dtYatislar.Columns.Add("Hasta TC", typeof(string));
            dtYatislar.Columns.Add("Hasta Ad Soyad", typeof(string));
            dtYatislar.Columns.Add("Oda No", typeof(string));
            dtYatislar.Columns.Add("Oda Tipi", typeof(string));
            dtYatislar.Columns.Add("Sorumlu Doktor", typeof(string));
            dtYatislar.Columns.Add("Yatış Tarihi", typeof(string));
            dtYatislar.Columns.Add("Taburcu Tarihi", typeof(string));
            dtYatislar.Columns.Add("Tanı / Durum", typeof(string));
            dtYatislar.Columns.Add("Durum", typeof(string));

            dtYatislar.Rows.Add(1, "12907520331", "Ahmet Yılmaz", "101", "Tek Kişilik",
                "Dr. Ali Arda Dilek", DateTime.Today.AddDays(-3).ToString("yyyy-MM-dd"),
                "", "Hipertansiyon", "Yatıyor");
            dtYatislar.Rows.Add(2, "35678901235", "Mehmet Demir", "205", "Çift Kişilik",
                "Dr. Oktay Sürmeli", DateTime.Today.AddDays(-7).ToString("yyyy-MM-dd"),
                DateTime.Today.ToString("yyyy-MM-dd"), "Diz protezi ameliyatı sonrası iyileşme", "Taburcu");

            // TODO [SQL - SELECT – Oda Listesi]:
            // SELECT oda_id, oda_no, kat, oda_tipi, kapasite,
            //        (SELECT COUNT(*) FROM yatis_kayitlari y WHERE y.oda_id = o.oda_id AND y.durum = 'Yatıyor') AS dolu_yatak,
            //        aktif_mi
            // FROM odalar o ORDER BY oda_no;

            dtOdalar = new DataTable();
            dtOdalar.Columns.Add("oda_id", typeof(int));
            dtOdalar.Columns.Add("Oda No", typeof(string));
            dtOdalar.Columns.Add("Kat", typeof(string));
            dtOdalar.Columns.Add("Oda Tipi", typeof(string));
            dtOdalar.Columns.Add("Kapasite", typeof(int));
            dtOdalar.Columns.Add("Doluluk", typeof(string));
            dtOdalar.Columns.Add("Durum", typeof(string));

            dtOdalar.Rows.Add(1, "101", "1. Kat", "Tek Kişilik", 1, "1/1", "Dolu");
            dtOdalar.Rows.Add(2, "102", "1. Kat", "Tek Kişilik", 1, "0/1", "Boş");
            dtOdalar.Rows.Add(3, "201", "2. Kat", "Çift Kişilik", 2, "0/2", "Boş");
            dtOdalar.Rows.Add(4, "205", "2. Kat", "Çift Kişilik", 2, "0/2", "Boş");
            dtOdalar.Rows.Add(5, "301", "3. Kat", "3 Kişilik", 3, "0/3", "Boş");
            dtOdalar.Rows.Add(6, "YB-1", "Zemin", "Yoğun Bakım", 1, "0/1", "Boş");
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            // ---- ÜST BAŞLIK ----
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label
            {
                Text = "YATAN HASTA & ODA YÖNETİMİ",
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

            // ---- ARAMA ----
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "Hasta TC / Oda No Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(165, 11), MaxLength = 20 };
            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(395, 10);
            btnSorgula.Click += BtnSorgula_Click;
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula });

            // ---- SAĞ FORM PANELİ ----
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, BackColor = ThemeColors.ContentBg, Padding = new Padding(0, 10, 15, 10), AutoScroll = true };

            int y = 10;
            // TC Kimlik
            pnlForm.Controls.Add(MakeLabel("Hasta TC Kimlik No (11 Hane)", 20, y)); y += 20;
            txtHastaTc = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), MaxLength = 11 };
            txtHastaTc.KeyPress += SadeceRakam_KeyPress;
            pnlForm.Controls.Add(txtHastaTc); y += 35;

            // Ad Soyad
            pnlForm.Controls.Add(MakeLabel("Hasta Ad Soyad", 20, y)); y += 20;
            txtHastaAdSoyad = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), MaxLength = 60 };
            txtHastaAdSoyad.KeyPress += SadeceHarf_KeyPress;
            pnlForm.Controls.Add(txtHastaAdSoyad); y += 35;

            // Oda Seçimi
            pnlForm.Controls.Add(MakeLabel("Oda No", 20, y)); y += 20;
            cmbOda = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbOda.Items.AddRange(new object[] { "101 – Tek Kişilik (1. Kat)", "102 – Tek Kişilik (1. Kat)", "201 – Çift Kişilik (2. Kat)", "205 – Çift Kişilik (2. Kat)", "301 – 3 Kişilik (3. Kat)", "YB-1 – Yoğun Bakım (Zemin)" });
            pnlForm.Controls.Add(cmbOda); y += 35;

            // Sorumlu Doktor
            pnlForm.Controls.Add(MakeLabel("Sorumlu Doktor", 20, y)); y += 20;
            cmbDoktor = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDoktor.Items.AddRange(new object[] { "Dr. Ali Arda Dilek", "Dr. Yusuf Sunav", "Dr. Oktay Sürmeli" });
            pnlForm.Controls.Add(cmbDoktor); y += 35;

            // Yatış Tarihi
            pnlForm.Controls.Add(MakeLabel("Yatış Tarihi", 20, y)); y += 20;
            dtpYatisTarihi = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlForm.Controls.Add(dtpYatisTarihi); y += 35;

            // Taburcu Tarihi
            pnlForm.Controls.Add(MakeLabel("Taburcu Tarihi (boş bırakılabilir)", 20, y)); y += 20;
            dtpTaburcuTarihi = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), Format = DateTimePickerFormat.Short, Value = DateTime.Today, Checked = false, ShowCheckBox = true };
            pnlForm.Controls.Add(dtpTaburcuTarihi); y += 35;

            // Tanı
            pnlForm.Controls.Add(MakeLabel("Tanı / Açıklama", 20, y)); y += 20;
            txtTani = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), Multiline = true, Height = 55, MaxLength = 200, ScrollBars = ScrollBars.Vertical };
            pnlForm.Controls.Add(txtTani); y += 65;

            // Durum
            pnlForm.Controls.Add(MakeLabel("Durum", 20, y)); y += 20;
            cmbDurum = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDurum.Items.AddRange(new object[] { "Yatıyor", "Taburcu", "Transfer" });
            cmbDurum.SelectedIndex = 0;
            pnlForm.Controls.Add(cmbDurum); y += 35;

            // Notlar
            pnlForm.Controls.Add(MakeLabel("Notlar (İsteğe Bağlı)", 20, y)); y += 20;
            txtNotlar = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), Multiline = true, Height = 55, MaxLength = 300, ScrollBars = ScrollBars.Vertical };
            pnlForm.Controls.Add(txtNotlar); y += 70;

            // Kaydet / Sil butonları
            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 38);
            btnKaydet.Location = new Point(20, y);
            btnKaydet.Click += BtnKaydet_Click;
            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 90, 38);
            btnSil.Location = new Point(190, y);
            btnSil.Click += BtnSil_Click;
            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // ---- ALT SEKME: Oda Listesi ----
            var tabAlt = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10f) };

            // Sekme 1 – Yatış Kayıtları
            var pageYatis = new TabPage("  Yatış Kayıtları  ");
            dgvYatislar = CreateDgv();
            dgvYatislar.DataSource = dtYatislar;
            dgvYatislar.CellClick += DgvYatislar_CellClick;
            pageYatis.Controls.Add(dgvYatislar);

            // Sekme 2 – Oda Durumu
            var pageOda = new TabPage("  Oda Durumu  ");
            dgvOdalar = CreateDgv();
            dgvOdalar.DataSource = dtOdalar;
            dgvOdalar.DataBindingComplete += (s, e) =>
            {
                if (dgvOdalar.Columns.Contains("oda_id")) dgvOdalar.Columns["oda_id"].Visible = false;
                dgvOdalar.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                if (dgvOdalar.Columns.Contains("Durum"))
                    dgvOdalar.Columns["Durum"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                // Boş odaları yeşil, dolu odaları kırmızı göster
                foreach (DataGridViewRow row in dgvOdalar.Rows)
                {
                    if (row.Cells["Durum"].Value?.ToString() == "Dolu")
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 230, 230);
                    else
                        row.DefaultCellStyle.BackColor = Color.FromArgb(230, 255, 230);
                }
            };
            pageOda.Controls.Add(dgvOdalar);

            tabAlt.TabPages.Add(pageYatis);
            tabAlt.TabPages.Add(pageOda);

            // ---- KONTROLLERI FORMA EKLE ----
            this.Controls.Add(tabAlt);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        // =========================================================================
        // 3. OLAYLAR
        // =========================================================================
        private void BtnSorgula_Click(object sender, EventArgs e)
        {
            // TODO [SQL - SELECT WHERE]: Arama veritabanında yapılacaksa:
            // SELECT ... FROM yatis_kayitlari y JOIN kisiler k ON ...
            // WHERE k.tc_kimlik ILIKE @filtre OR o.oda_no ILIKE @filtre;
            string f = txtAra.Text.Trim().Replace("'", "''");
            dtYatislar.DefaultView.RowFilter = string.IsNullOrEmpty(f) ? "" :
                $"[Hasta TC] LIKE '%{f}%' OR [Hasta Ad Soyad] LIKE '%{f}%' OR [Oda No] LIKE '%{f}%'";
        }

        private void DgvYatislar_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvYatislar.Rows[e.RowIndex];
            seciliYatisId = Convert.ToInt32(row.Cells["yatis_id"].Value);
            txtHastaTc.Text = row.Cells["Hasta TC"].Value?.ToString() ?? "";
            txtHastaAdSoyad.Text = row.Cells["Hasta Ad Soyad"].Value?.ToString() ?? "";
            // Oda seçimi
            string odaNo = row.Cells["Oda No"].Value?.ToString() ?? "";
            foreach (var item in cmbOda.Items)
                if (item.ToString().StartsWith(odaNo + " –")) { cmbOda.SelectedItem = item; break; }
            // Doktor seçimi
            string doktor = row.Cells["Sorumlu Doktor"].Value?.ToString() ?? "";
            cmbDoktor.SelectedItem = doktor.Contains("–") ? doktor : doktor;
            int dIdx = cmbDoktor.FindStringExact(doktor);
            if (dIdx >= 0) cmbDoktor.SelectedIndex = dIdx;
            // Tarihler
            if (DateTime.TryParse(row.Cells["Yatış Tarihi"].Value?.ToString(), out var yt))
                dtpYatisTarihi.Value = yt;
            string tabStr = row.Cells["Taburcu Tarihi"].Value?.ToString() ?? "";
            dtpTaburcuTarihi.Checked = DateTime.TryParse(tabStr, out var tt);
            if (dtpTaburcuTarihi.Checked) dtpTaburcuTarihi.Value = tt;
            // Tanı / Durum / Notlar
            txtTani.Text = row.Cells["Tanı / Durum"].Value?.ToString() ?? "";
            int durumIdx = cmbDurum.FindStringExact(row.Cells["Durum"].Value?.ToString() ?? "");
            if (durumIdx >= 0) cmbDurum.SelectedIndex = durumIdx;
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            string tc = txtHastaTc.Text.Trim();
            string adSoyad = txtHastaAdSoyad.Text.Trim();
            string tani = txtTani.Text.Trim();

            // ---- DOĞRULAMALAR ----
            // 1. TC Kimlik (11 hane, yalnız rakam)
            if (tc.Length != 11 || !tc.All(char.IsDigit))
            {
                MessageBox.Show("Hasta TC Kimlik Numarası tam 11 haneli ve yalnızca rakamlardan oluşmalıdır.",
                    "Geçersiz TC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaTc.Focus(); return;
            }

            // 2. Ad Soyad boş olamaz, yalnızca harf/boşluk
            if (string.IsNullOrWhiteSpace(adSoyad) || !adSoyad.All(c => char.IsLetter(c) || char.IsWhiteSpace(c)))
            {
                MessageBox.Show("Hasta Ad Soyad boş olamaz ve yalnızca harflerden oluşmalıdır.",
                    "Geçersiz Ad Soyad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaAdSoyad.Focus(); return;
            }

            // 3. Oda ve Doktor seçimi
            if (cmbOda.SelectedIndex == -1 || cmbDoktor.SelectedIndex == -1 || cmbDurum.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Oda, Sorumlu Doktor ve Durum seçimlerini eksiksiz yapınız.",
                    "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 4. Yatış tarihi geçmiş olamaz (yeni kayıt için)
            if (seciliYatisId == -1 && dtpYatisTarihi.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Yatış tarihi bugünden önceki bir tarih olamaz.",
                    "Geçersiz Tarih", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dtpYatisTarihi.Focus(); return;
            }

            // 5. Taburcu tarihi yatış tarihinden önce olamaz
            if (dtpTaburcuTarihi.Checked && dtpTaburcuTarihi.Value.Date < dtpYatisTarihi.Value.Date)
            {
                MessageBox.Show("Taburcu tarihi, yatış tarihinden önce olamaz.",
                    "Geçersiz Tarih", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dtpTaburcuTarihi.Focus(); return;
            }

            // 6. Tanı alanı boş olamaz
            if (string.IsNullOrWhiteSpace(tani))
            {
                MessageBox.Show("Tanı / Açıklama alanı boş bırakılamaz.",
                    "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTani.Focus(); return;
            }

            string odaNo = cmbOda.Text.Split('–')[0].Trim();
            string odaTipi = cmbOda.Text.Contains("Tek") ? "Tek Kişilik" :
                             cmbOda.Text.Contains("Çift") ? "Çift Kişilik" :
                             cmbOda.Text.Contains("3") ? "3 Kişilik" : "Yoğun Bakım";
            string yatisTarihi = dtpYatisTarihi.Value.ToString("yyyy-MM-dd");
            string taburcuTarihi = dtpTaburcuTarihi.Checked ? dtpTaburcuTarihi.Value.ToString("yyyy-MM-dd") : "";

            if (seciliYatisId == -1)
            {
                // --- YENİ YATIŞ EKLEME ---
                // TODO [SQL - INSERT]:
                // 1) SELECT hasta_id FROM hastalar h JOIN kisiler k ON h.hasta_id = k.kisi_id WHERE k.tc_kimlik = @tc;
                // 2) SELECT oda_id FROM odalar WHERE oda_no = @odaNo;
                // 3) SELECT doktor_id FROM doktorlar d JOIN kisiler k ON d.doktor_id = k.kisi_id WHERE (k.ad || ' ' || k.soyad) = @doktorAdi;
                // 4) INSERT INTO yatis_kayitlari (hasta_id, oda_id, doktor_id, yatis_tarihi, taburcu_tarihi, tani, durum, notlar)
                //    VALUES (@hastaId, @odaId, @doktorId, @yatisTarihi, @taburcuTarihi, @tani, @durum, @notlar);
                int yeniId = dtYatislar.Rows.Count > 0
                    ? Convert.ToInt32(dtYatislar.Compute("MAX(yatis_id)", "")) + 1 : 1;
                dtYatislar.Rows.Add(yeniId, tc, adSoyad, odaNo, odaTipi,
                    cmbDoktor.Text, yatisTarihi, taburcuTarihi, tani, cmbDurum.Text);
            }
            else
            {
                // --- MEVCUT YATIŞI GÜNCELLEME ---
                // TODO [SQL - UPDATE]:
                // UPDATE yatis_kayitlari
                // SET oda_id=@odaId, doktor_id=@doktorId, yatis_tarihi=@yatisTarihi,
                //     taburcu_tarihi=@taburcuTarihi, tani=@tani, durum=@durum, notlar=@notlar
                // WHERE yatis_id = @seciliYatisId;
                foreach (DataRow row in dtYatislar.Rows)
                {
                    if ((int)row["yatis_id"] == seciliYatisId)
                    {
                        row["Hasta TC"] = tc;
                        row["Hasta Ad Soyad"] = adSoyad;
                        row["Oda No"] = odaNo;
                        row["Oda Tipi"] = odaTipi;
                        row["Sorumlu Doktor"] = cmbDoktor.Text;
                        row["Yatış Tarihi"] = yatisTarihi;
                        row["Taburcu Tarihi"] = taburcuTarihi;
                        row["Tanı / Durum"] = tani;
                        row["Durum"] = cmbDurum.Text;
                        break;
                    }
                }
            }
            FormuTemizle();
        }

        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (seciliYatisId == -1) return;
            var onay = MessageBox.Show("Bu yatış kaydı silinecek. Onaylıyor musunuz?",
                "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes) return;

            // TODO [SQL - DELETE]:
            // DELETE FROM yatis_kayitlari WHERE yatis_id = @seciliYatisId;
            foreach (DataRow row in dtYatislar.Rows)
            {
                if ((int)row["yatis_id"] == seciliYatisId) { dtYatislar.Rows.Remove(row); break; }
            }
            FormuTemizle();
        }

        private void FormuTemizle()
        {
            seciliYatisId = -1;
            txtHastaTc.Clear();
            txtHastaAdSoyad.Clear();
            cmbOda.SelectedIndex = -1;
            cmbDoktor.SelectedIndex = -1;
            dtpYatisTarihi.Value = DateTime.Today;
            dtpTaburcuTarihi.Checked = false;
            dtpTaburcuTarihi.Value = DateTime.Today;
            txtTani.Clear();
            cmbDurum.SelectedIndex = 0;
            txtNotlar.Clear();
            dgvYatislar.ClearSelection();
        }

        // =========================================================================
        // 4. YARDIMCI METODLAR
        // =========================================================================
        private void SadeceRakam_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void SadeceHarf_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && e.KeyChar != ' ') e.Handled = true;
        }

        private static Label MakeLabel(string text, int x, int y) =>
            new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(x, y)
            };

        private static Button CreateActionButton(string text, Color bg, int width, int height)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(width, height),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static DataGridView CreateDgv()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = ThemeColors.ContentBg,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                GridColor = Color.FromArgb(220, 225, 230),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            };
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
            dgv.DefaultCellStyle.SelectionBackColor = ThemeColors.MenuActiveBg;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.TopBarBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 36;
            dgv.EnableHeadersVisualStyles = false;
            dgv.RowTemplate.Height = 32;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250);
            return dgv;
        }
    }
}
