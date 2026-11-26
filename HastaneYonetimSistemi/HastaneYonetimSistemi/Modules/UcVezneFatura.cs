using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    // =========================================================================
    // VEZNE & FATURALANDIRMA
    // İş Kuralları:
    //   - Hasta TC kimlik numarası tam 11 haneli ve yalnızca rakamlardan oluşmalıdır.
    //   - Ad Soyad alanı yalnızca harf içermelidir (boşluk dahil).
    //   - Toplam tutar otomatik hesaplanır (muayene + ilaç + tahlil ücretleri toplanır).
    //   - Toplam tutar sıfır veya negatif olamaz.
    //   - Ödeme durumu: Ödendi / Bekliyor / Kısmi Ödeme / İptal.
    //   - Ödeme yöntemi: Nakit / Kredi Kartı / SGK / Özel Sigorta.
    //   - Fatura No sistem tarafından otomatik üretilir (FAT-YYYYMMDD-XXXX formatı).
    //   - İptal edilen fatura tekrar düzenlenemez (düzenleme koruması).
    //   - Sigorta türü: SGK / Özel Sigorta / Yok. SGK & Özel Sigorta seçildiğinde
    //     hasta payı otomatik %20 olarak hesaplanır (düzenlenebilir).
    // =========================================================================
    public class UcVezneFatura : UserControl
    {
        // ---- Veri tabloları ----
        private DataTable dtFaturalar;    // faturalar tablosu
        private DataTable dtFaturaDetay;  // fatura_kalemleri (seçili faturanın detayları)

        // ---- Üst grid ----
        private DataGridView dgvFaturalar;
        private TextBox txtAra;

        // ---- Sağ form – Fatura ----
        private TextBox txtHastaTc, txtHastaAdSoyad, txtFaturaNo;
        private ComboBox cmbSigorta, cmbOdemeTuru, cmbDurum;
        private DateTimePicker dtpFaturaTarihi;
        private Label lblToplamTutar, lblHastaPayi;

        // ---- Alt sekme – Fatura kalemleri ----
        private DataGridView dgvDetay;
        private ComboBox cmbKalemTip;
        private TextBox txtKalemAciklama, txtKalemTutar;

        private int seciliFaturaId = -1;
        private int seciliKalemId = -1;

        public UcVezneFatura()
        {
            this.BackColor = ThemeColors.ContentBg;
            InitDummyData();
            BuildUI();

            // Grid sütun ayarları
            if (dgvFaturalar.Columns["fatura_id"] != null)
                dgvFaturalar.Columns["fatura_id"].Visible = false;

            dgvFaturalar.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

            if (dgvFaturalar.Columns["Hasta Ad Soyad"] != null)
                dgvFaturalar.Columns["Hasta Ad Soyad"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            foreach (DataGridViewColumn c in dgvFaturalar.Columns)
            {
                c.MinimumWidth = 70;
            }
        }

        // =========================================================================
        // 1. GEÇİCİ VERİLER
        // =========================================================================
        private void InitDummyData()
        {
            // TODO [SQL - SELECT – Fatura Listesi]:
            // SELECT f.fatura_id, f.fatura_no, k.tc_kimlik,
            //        (k.ad || ' ' || k.soyad) AS hasta_ad_soyad,
            //        f.fatura_tarihi, f.toplam_tutar, f.hasta_payi,
            //        f.sigorta_turu, f.odeme_turu, f.odeme_durumu
            // FROM faturalar f
            // JOIN hastalar h ON f.hasta_id = h.hasta_id
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // ORDER BY f.fatura_tarihi DESC;

            dtFaturalar = new DataTable();
            dtFaturalar.Columns.Add("fatura_id", typeof(int));
            dtFaturalar.Columns.Add("Fatura No", typeof(string));
            dtFaturalar.Columns.Add("Hasta TC", typeof(string));
            dtFaturalar.Columns.Add("Hasta Ad Soyad", typeof(string));
            dtFaturalar.Columns.Add("Tarih", typeof(string));
            dtFaturalar.Columns.Add("Toplam (₺)", typeof(decimal));
            dtFaturalar.Columns.Add("Hasta Payı (₺)", typeof(decimal));
            dtFaturalar.Columns.Add("Sigorta", typeof(string));
            dtFaturalar.Columns.Add("Ödeme Türü", typeof(string));
            dtFaturalar.Columns.Add("Durum", typeof(string));

            dtFaturalar.Rows.Add(1, "FAT-20261126-0001", "24567891234", "Zeynep Kaya",
                DateTime.Today.ToString("yyyy-MM-dd"), 850.00m, 170.00m, "SGK", "SGK", "Ödendi");
            dtFaturalar.Rows.Add(2, "FAT-20261126-0002", "12907520331", "Ahmet Yılmaz",
                DateTime.Today.ToString("yyyy-MM-dd"), 1200.00m, 1200.00m, "Yok", "Nakit", "Bekliyor");

            // TODO [SQL - SELECT – Fatura Kalemleri]:
            // SELECT kalem_id, kalem_tipi, aciklama, tutar
            // FROM fatura_kalemleri WHERE fatura_id = @faturaId ORDER BY kalem_id;

            dtFaturaDetay = new DataTable();
            dtFaturaDetay.Columns.Add("kalem_id", typeof(int));
            dtFaturaDetay.Columns.Add("Kalem Tipi", typeof(string));
            dtFaturaDetay.Columns.Add("Açıklama", typeof(string));
            dtFaturaDetay.Columns.Add("Tutar (₺)", typeof(decimal));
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
                Text = "VEZNE & FATURALANDIRMA",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };
            var btnYeni = CreateActionButton("Yeni Fatura", ThemeColors.DarkButton, 130, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 135, 8);
            btnYeni.Click += (s, e) => FormuTemizle();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // ---- ARAMA ----
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "Hasta TC / Fatura No Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(225, 11), MaxLength = 25 };
            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(455, 10);
            btnSorgula.Click += BtnSorgula_Click;
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula });

            // ---- SAĞ FORM PANELİ ----
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, BackColor = ThemeColors.ContentBg, Padding = new Padding(0, 10, 15, 10), AutoScroll = true };

            int y = 10;

            // Fatura No (salt okunur – otomatik)
            pnlForm.Controls.Add(MakeLabel("Fatura No (Otomatik)", 20, y)); y += 20;
            txtFaturaNo = new TextBox
            {
                Font = new Font("Segoe UI", 10.5f),
                Width = 270,
                Location = new Point(20, y),
                ReadOnly = true,
                BackColor = Color.FromArgb(236, 240, 241),
                Text = UretFaturaNo()
            };
            pnlForm.Controls.Add(txtFaturaNo); y += 35;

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

            // Fatura Tarihi
            pnlForm.Controls.Add(MakeLabel("Fatura Tarihi", 20, y)); y += 20;
            dtpFaturaTarihi = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlForm.Controls.Add(dtpFaturaTarihi); y += 35;

            // Sigorta Türü
            pnlForm.Controls.Add(MakeLabel("Sigorta Türü", 20, y)); y += 20;
            cmbSigorta = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSigorta.Items.AddRange(new object[] { "SGK", "Özel Sigorta", "Yok" });
            cmbSigorta.SelectedIndex = 2;
            cmbSigorta.SelectedIndexChanged += CmbSigorta_Changed;
            pnlForm.Controls.Add(cmbSigorta); y += 35;

            // Ödeme Türü
            pnlForm.Controls.Add(MakeLabel("Ödeme Türü", 20, y)); y += 20;
            cmbOdemeTuru = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbOdemeTuru.Items.AddRange(new object[] { "Nakit", "Kredi Kartı", "SGK", "Özel Sigorta" });
            cmbOdemeTuru.SelectedIndex = 0;
            pnlForm.Controls.Add(cmbOdemeTuru); y += 35;

            // Durum
            pnlForm.Controls.Add(MakeLabel("Ödeme Durumu", 20, y)); y += 20;
            cmbDurum = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDurum.Items.AddRange(new object[] { "Bekliyor", "Ödendi", "Kısmi Ödeme", "İptal" });
            cmbDurum.SelectedIndex = 0;
            pnlForm.Controls.Add(cmbDurum); y += 35;

            // Toplam Tutar (otomatik)
            var pnlToplam = new Panel { Location = new Point(20, y), Width = 270, Height = 50, BackColor = Color.FromArgb(29, 53, 73), BorderStyle = BorderStyle.None };
            lblToplamTutar = new Label
            {
                Text = "TOPLAM: ₺0,00",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 30
            };
            lblHastaPayi = new Label
            {
                Text = "Hasta Payı: ₺0,00",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.LightGray,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlToplam.Controls.Add(lblHastaPayi);
            pnlToplam.Controls.Add(lblToplamTutar);
            pnlForm.Controls.Add(pnlToplam); y += 60;

            // Kaydet / Sil butonları
            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 38);
            btnKaydet.Location = new Point(20, y);
            btnKaydet.Click += BtnKaydet_Click;
            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 90, 38);
            btnSil.Location = new Point(190, y);
            btnSil.Click += BtnSil_Click;
            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // ---- ALT BÖLÜM: Sekmeli (Faturalar + Fatura Kalemleri) ----
            var tabAlt = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10f) };

            // Sekme 1 – Fatura Listesi
            var pageFatura = new TabPage("  Fatura Listesi  ");
            dgvFaturalar = CreateDgv();
            dgvFaturalar.DataSource = dtFaturalar;
            dgvFaturalar.CellClick += DgvFaturalar_CellClick;
            dgvFaturalar.DataBindingComplete += (s, e) => Renklendir();
            pageFatura.Controls.Add(dgvFaturalar);

            // Sekme 2 – Fatura Kalemleri
            var pageDetay = new TabPage("  Fatura Kalemleri  ");
            pageDetay.Controls.Add(BuildKalemPanel());
            tabAlt.TabPages.Add(pageFatura);
            tabAlt.TabPages.Add(pageDetay);

            // ---- KONTROLLERI FORMA EKLE ----
            this.Controls.Add(tabAlt);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        // Fatura kalemleri paneli
        private Panel BuildKalemPanel()
        {
            var pnl = new Panel { Dock = DockStyle.Fill };

            // Kalem ekleme formu (üstte yatay şerit)
            var pnlKalemForm = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(5) };
            var lblTip = new Label { Text = "Kalem Tipi:", Font = new Font("Segoe UI", 9.5f), AutoSize = true, Location = new Point(5, 15) };
            cmbKalemTip = new ComboBox { Font = new Font("Segoe UI", 10f), Width = 140, Location = new Point(80, 12), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKalemTip.Items.AddRange(new object[] { "Muayene", "İlaç", "Tahlil", "Görüntüleme", "Ameliyat", "Oda Ücreti", "Diğer" });
            var lblAcik = new Label { Text = "Açıklama:", Font = new Font("Segoe UI", 9.5f), AutoSize = true, Location = new Point(230, 15) };
            txtKalemAciklama = new TextBox { Font = new Font("Segoe UI", 10f), Width = 180, Location = new Point(300, 12), MaxLength = 100 };
            var lblTutar = new Label { Text = "Tutar (₺):", Font = new Font("Segoe UI", 9.5f), AutoSize = true, Location = new Point(492, 15) };
            txtKalemTutar = new TextBox { Font = new Font("Segoe UI", 10f), Width = 85, Location = new Point(560, 12), MaxLength = 10 };
            txtKalemTutar.KeyPress += SadeceRakamVeNokta_KeyPress;
            var btnKalemEkle = CreateActionButton("Ekle", ThemeColors.SaveGreen, 65, 30);
            btnKalemEkle.Location = new Point(656, 11);
            btnKalemEkle.Click += BtnKalemEkle_Click;
            var btnKalemSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 55, 30);
            btnKalemSil.Location = new Point(728, 11);
            btnKalemSil.Click += BtnKalemSil_Click;

            pnlKalemForm.Controls.AddRange(new Control[] { lblTip, cmbKalemTip, lblAcik, txtKalemAciklama, lblTutar, txtKalemTutar, btnKalemEkle, btnKalemSil });

            // Kalem grid
            dgvDetay = CreateDgv();
            dgvDetay.DataSource = dtFaturaDetay;
            dgvDetay.Dock = DockStyle.Fill;
            dgvDetay.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                seciliKalemId = Convert.ToInt32(dgvDetay.Rows[e.RowIndex].Cells["kalem_id"].Value);
            };
            dgvDetay.DataBindingComplete += (s, e) =>
            {
                if (dgvDetay.Columns.Contains("kalem_id")) dgvDetay.Columns["kalem_id"].Visible = false;
                dgvDetay.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                if (dgvDetay.Columns.Contains("Açıklama"))
                    dgvDetay.Columns["Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            };

            pnl.Controls.Add(dgvDetay);
            pnl.Controls.Add(pnlKalemForm);
            return pnl;
        }

        // =========================================================================
        // 3. OLAYLAR
        // =========================================================================
        private void BtnSorgula_Click(object sender, EventArgs e)
        {
            // TODO [SQL - SELECT WHERE]:
            // SELECT ... FROM faturalar f JOIN kisiler k ON ...
            // WHERE k.tc_kimlik ILIKE @filtre OR f.fatura_no ILIKE @filtre;
            string f = txtAra.Text.Trim().Replace("'", "''");
            dtFaturalar.DefaultView.RowFilter = string.IsNullOrEmpty(f) ? "" :
                $"[Hasta TC] LIKE '%{f}%' OR [Fatura No] LIKE '%{f}%' OR [Hasta Ad Soyad] LIKE '%{f}%'";
        }

        private void DgvFaturalar_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvFaturalar.Rows[e.RowIndex];
            seciliFaturaId = Convert.ToInt32(row.Cells["fatura_id"].Value);
            txtFaturaNo.Text = row.Cells["Fatura No"].Value?.ToString() ?? "";
            txtHastaTc.Text = row.Cells["Hasta TC"].Value?.ToString() ?? "";
            txtHastaAdSoyad.Text = row.Cells["Hasta Ad Soyad"].Value?.ToString() ?? "";
            if (DateTime.TryParse(row.Cells["Tarih"].Value?.ToString(), out var t)) dtpFaturaTarihi.Value = t;
            int sIdx = cmbSigorta.FindStringExact(row.Cells["Sigorta"].Value?.ToString() ?? "");
            if (sIdx >= 0) cmbSigorta.SelectedIndex = sIdx;
            int oIdx = cmbOdemeTuru.FindStringExact(row.Cells["Ödeme Türü"].Value?.ToString() ?? "");
            if (oIdx >= 0) cmbOdemeTuru.SelectedIndex = oIdx;
            int dIdx = cmbDurum.FindStringExact(row.Cells["Durum"].Value?.ToString() ?? "");
            if (dIdx >= 0) cmbDurum.SelectedIndex = dIdx;

            // Fatura kalemlerini yükle (dummy – DB'de yatis_id'ye göre çekilecek)
            // TODO [SQL - SELECT]:
            // SELECT kalem_id, kalem_tipi, aciklama, tutar FROM fatura_kalemleri WHERE fatura_id = @seciliFaturaId;
            dtFaturaDetay.Rows.Clear();
            if (seciliFaturaId == 1)
            {
                dtFaturaDetay.Rows.Add(1, "Muayene", "Dahiliye muayenesi", 300.00m);
                dtFaturaDetay.Rows.Add(2, "Tahlil", "Tam kan sayımı", 150.00m);
                dtFaturaDetay.Rows.Add(3, "İlaç", "Augmentin 1g x10 kutu", 400.00m);
            }
            else if (seciliFaturaId == 2)
            {
                dtFaturaDetay.Rows.Add(1, "Muayene", "Kardiyoloji muayenesi", 400.00m);
                dtFaturaDetay.Rows.Add(2, "Görüntüleme", "EKG çekimi", 200.00m);
                dtFaturaDetay.Rows.Add(3, "Tahlil", "Troponin testi", 600.00m);
            }
            HesaplaToplam();
        }

        private void CmbSigorta_Changed(object sender, EventArgs e) => HesaplaToplam();

        private void BtnKalemEkle_Click(object sender, EventArgs e)
        {
            if (seciliFaturaId == -1)
            {
                MessageBox.Show("Önce sol listeden bir fatura seçin veya yeni fatura kaydedin.",
                    "Fatura Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbKalemTip.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Kalem Tipi seçiniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbKalemTip.Focus(); return;
            }
            if (string.IsNullOrWhiteSpace(txtKalemAciklama.Text))
            {
                MessageBox.Show("Lütfen Açıklama giriniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtKalemAciklama.Focus(); return;
            }
            if (!decimal.TryParse(txtKalemTutar.Text.Trim(), out decimal tutar) || tutar <= 0)
            {
                MessageBox.Show("Tutar geçerli ve sıfırdan büyük bir sayı olmalıdır.", "Geçersiz Tutar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtKalemTutar.Focus(); return;
            }

            // TODO [SQL - INSERT]:
            // INSERT INTO fatura_kalemleri (fatura_id, kalem_tipi, aciklama, tutar)
            // VALUES (@faturaId, @tip, @aciklama, @tutar);
            int yeniId = dtFaturaDetay.Rows.Count > 0
                ? Convert.ToInt32(dtFaturaDetay.Compute("MAX(kalem_id)", "")) + 1 : 1;
            dtFaturaDetay.Rows.Add(yeniId, cmbKalemTip.Text, txtKalemAciklama.Text.Trim(), tutar);
            cmbKalemTip.SelectedIndex = -1;
            txtKalemAciklama.Clear();
            txtKalemTutar.Clear();
            seciliKalemId = -1;
            HesaplaToplam();
        }

        private void BtnKalemSil_Click(object sender, EventArgs e)
        {
            if (seciliKalemId == -1) return;
            // TODO [SQL - DELETE]: DELETE FROM fatura_kalemleri WHERE kalem_id = @seciliKalemId;
            foreach (DataRow row in dtFaturaDetay.Rows)
            {
                if ((int)row["kalem_id"] == seciliKalemId) { dtFaturaDetay.Rows.Remove(row); break; }
            }
            seciliKalemId = -1;
            HesaplaToplam();
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            // İptal edilmiş fatura düzenlenemez
            if (seciliFaturaId != -1 && cmbDurum.Text == "İptal")
            {
                MessageBox.Show("İptal edilmiş bir fatura düzenlenemez.", "İzin Verilmez", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string tc = txtHastaTc.Text.Trim();
            string adSoyad = txtHastaAdSoyad.Text.Trim();

            // ---- DOĞRULAMALAR ----
            // 1. TC Kimlik (11 hane, yalnız rakam)
            if (tc.Length != 11 || !tc.All(char.IsDigit))
            {
                MessageBox.Show("Hasta TC Kimlik Numarası tam 11 haneli ve yalnızca rakamlardan oluşmalıdır.",
                    "Geçersiz TC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaTc.Focus(); return;
            }

            // 2. Ad Soyad
            if (string.IsNullOrWhiteSpace(adSoyad) || !adSoyad.All(c => char.IsLetter(c) || char.IsWhiteSpace(c)))
            {
                MessageBox.Show("Hasta Ad Soyad boş olamaz ve yalnızca harflerden oluşmalıdır.",
                    "Geçersiz Ad Soyad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaAdSoyad.Focus(); return;
            }

            // 3. Sigorta, Ödeme Türü, Durum seçimi
            if (cmbSigorta.SelectedIndex == -1 || cmbOdemeTuru.SelectedIndex == -1 || cmbDurum.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Sigorta Türü, Ödeme Türü ve Durum seçimlerini yapınız.",
                    "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 4. Toplam tutar > 0
            decimal toplam = HesaplaToplam();
            if (toplam <= 0)
            {
                MessageBox.Show("Faturaya en az bir kalem eklenmelidir ve toplam tutar sıfırdan büyük olmalıdır.",
                    "Geçersiz Tutar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal hastaPayi = HesaplaHastaPayi(toplam);
            string tarih = dtpFaturaTarihi.Value.ToString("yyyy-MM-dd");

            if (seciliFaturaId == -1)
            {
                // --- YENİ FATURA EKLEME ---
                // TODO [SQL - INSERT]:
                // 1) SELECT hasta_id FROM hastalar h JOIN kisiler k ON h.hasta_id = k.kisi_id WHERE k.tc_kimlik = @tc;
                // 2) INSERT INTO faturalar (fatura_no, hasta_id, fatura_tarihi, toplam_tutar, hasta_payi, sigorta_turu, odeme_turu, odeme_durumu)
                //    VALUES (@faturaNo, @hastaId, @tarih, @toplam, @hastaPayi, @sigorta, @odemeTuru, @durum)
                //    RETURNING fatura_id;
                // 3) INSERT INTO fatura_kalemleri (fatura_id, kalem_tipi, aciklama, tutar) VALUES (...) -- kalemler için
                int yeniId = dtFaturalar.Rows.Count > 0
                    ? Convert.ToInt32(dtFaturalar.Compute("MAX(fatura_id)", "")) + 1 : 1;
                dtFaturalar.Rows.Add(yeniId, txtFaturaNo.Text, tc, adSoyad,
                    tarih, toplam, hastaPayi, cmbSigorta.Text, cmbOdemeTuru.Text, cmbDurum.Text);
                seciliFaturaId = yeniId;
            }
            else
            {
                // --- MEVCUT FATURAY GÜNCELLEME ---
                // TODO [SQL - UPDATE]:
                // UPDATE faturalar
                // SET fatura_tarihi=@tarih, toplam_tutar=@toplam, hasta_payi=@hastaPayi,
                //     sigorta_turu=@sigorta, odeme_turu=@odemeTuru, odeme_durumu=@durum
                // WHERE fatura_id = @seciliFaturaId;
                foreach (DataRow row in dtFaturalar.Rows)
                {
                    if ((int)row["fatura_id"] == seciliFaturaId)
                    {
                        row["Hasta TC"] = tc;
                        row["Hasta Ad Soyad"] = adSoyad;
                        row["Tarih"] = tarih;
                        row["Toplam (₺)"] = toplam;
                        row["Hasta Payı (₺)"] = hastaPayi;
                        row["Sigorta"] = cmbSigorta.Text;
                        row["Ödeme Türü"] = cmbOdemeTuru.Text;
                        row["Durum"] = cmbDurum.Text;
                        break;
                    }
                }
            }
            Renklendir();
            MessageBox.Show($"Fatura başarıyla kaydedildi.\nFatura No: {txtFaturaNo.Text}\nToplam: ₺{toplam:N2}  |  Hasta Payı: ₺{hastaPayi:N2}",
                "Kayıt Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            FormuTemizle();
        }

        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (seciliFaturaId == -1) return;
            var onay = MessageBox.Show("Bu fatura kaydı silinecek. Onaylıyor musunuz?",
                "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes) return;

            // TODO [SQL - DELETE]:
            // DELETE FROM fatura_kalemleri WHERE fatura_id = @seciliFaturaId;
            // DELETE FROM faturalar WHERE fatura_id = @seciliFaturaId;
            foreach (DataRow row in dtFaturalar.Rows)
            {
                if ((int)row["fatura_id"] == seciliFaturaId) { dtFaturalar.Rows.Remove(row); break; }
            }
            dtFaturaDetay.Rows.Clear();
            FormuTemizle();
        }

        // =========================================================================
        // 4. YARDIMCI METODLAR
        // =========================================================================
        private decimal HesaplaToplam()
        {
            decimal toplam = 0;
            foreach (DataRow row in dtFaturaDetay.Rows)
                toplam += Convert.ToDecimal(row["Tutar (₺)"]);

            decimal hastaPayi = HesaplaHastaPayi(toplam);
            lblToplamTutar.Text = $"TOPLAM: ₺{toplam:N2}";
            lblHastaPayi.Text = $"Hasta Payı: ₺{hastaPayi:N2}";
            return toplam;
        }

        private decimal HesaplaHastaPayi(decimal toplam)
        {
            // SGK veya Özel Sigorta → hasta payı %20; aksi hâlde %100
            string sigorta = cmbSigorta?.Text ?? "Yok";
            return (sigorta == "SGK" || sigorta == "Özel Sigorta") ? Math.Round(toplam * 0.20m, 2) : toplam;
        }

        private void Renklendir()
        {
            foreach (DataGridViewRow row in dgvFaturalar.Rows)
            {
                string durum = row.Cells["Durum"].Value?.ToString() ?? "";
                row.DefaultCellStyle.BackColor = durum switch
                {
                    "Ödendi" => Color.FromArgb(230, 255, 230),
                    "Bekliyor" => Color.FromArgb(255, 250, 220),
                    "İptal" => Color.FromArgb(255, 230, 230),
                    "Kısmi Ödeme" => Color.FromArgb(230, 240, 255),
                    _ => Color.White
                };
            }
        }

        private static string UretFaturaNo()
        {
            string tarih = DateTime.Today.ToString("yyyyMMdd");
            string rastgele = new Random().Next(1000, 9999).ToString();
            return $"FAT-{tarih}-{rastgele}";
        }

        private void FormuTemizle()
        {
            seciliFaturaId = -1;
            seciliKalemId = -1;
            txtFaturaNo.Text = UretFaturaNo();
            txtHastaTc.Clear();
            txtHastaAdSoyad.Clear();
            dtpFaturaTarihi.Value = DateTime.Today;
            cmbSigorta.SelectedIndex = 2;  // "Yok"
            cmbOdemeTuru.SelectedIndex = 0; // "Nakit"
            cmbDurum.SelectedIndex = 0;    // "Bekliyor"
            dtFaturaDetay.Rows.Clear();
            lblToplamTutar.Text = "TOPLAM: ₺0,00";
            lblHastaPayi.Text = "Hasta Payı: ₺0,00";
            dgvFaturalar.ClearSelection();
        }

        private void SadeceRakam_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void SadeceHarf_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && e.KeyChar != ' ') e.Handled = true;
        }

        private void SadeceRakamVeNokta_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Sadece rakam, virgül veya nokta (ondalık ayırıcı)
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ',' && e.KeyChar != '.')
                e.Handled = true;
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
