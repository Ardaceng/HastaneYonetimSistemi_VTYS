using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    // =========================================================================
    // VEZNE & FATURALANDIRMA
    // Kullanılan Tablo (veritabani_kurulum.sql ile birebir uyumlu):
    //   faturalar (fatura_id, hasta_id, muayene_id [Nullable], yatis_id [Nullable],
    //              toplam_tutar, odeme_durumu, fatura_tarihi)
    //   * Fatura Dökümü alanı ekstra tablo eklemeden mevcut muayeneler, tahlil_sonuclari,
    //     recete_ilaclari, yatis_kayitlari ve odalar tablolarından JOIN ile gösterilir.
    // =========================================================================
    public class UcVezneFatura : UserControl
    {
        private DataTable dtFaturalar;
        private DataTable dtDetay;
        private DataGridView dgvFaturalar, dgvDetay;

        private TextBox txtAra, txtHastaTc, txtHastaAdSoyad, txtMuayeneId, txtYatisId, txtToplamTutar;
        private ComboBox cmbOdemeDurumu;
        private DateTimePicker dtpFaturaTarihi;
        private Label lblOzet, lblDetayBaslik;

        private int seciliFaturaId = -1;

        public UcVezneFatura()
        {
            this.BackColor = ThemeColors.ContentBg;
            InitDummyData();
            BuildUI();
            YenileGrid();

            // Açılışta ilk faturanın dökümünü otomatik göster
            if (dtFaturalar.Rows.Count > 0)
                YukleFaturaDokumu(1, "1", "", "Zeynep Kaya", 850.00m);
        }

        // =========================================================================
        // 1. GEÇİCİ VERİLER (İLERİDE SQL SELECT SORGUSU BURAYA YAZILACAK)
        // =========================================================================
        private void InitDummyData()
        {
            // TODO [SQL - SELECT]:
            // SELECT f.fatura_id, k.tc_kimlik, (k.ad || ' ' || k.soyad) AS hasta_ad_soyad,
            //        f.muayene_id, f.yatis_id, f.toplam_tutar, f.odeme_durumu, f.fatura_tarihi
            // FROM faturalar f
            // JOIN hastalar h ON f.hasta_id = h.hasta_id
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // ORDER BY f.fatura_tarihi DESC;

            dtFaturalar = new DataTable();
            dtFaturalar.Columns.Add("fatura_id", typeof(int));
            dtFaturalar.Columns.Add("Hasta TC", typeof(string));
            dtFaturalar.Columns.Add("Hasta Ad Soyad", typeof(string));
            dtFaturalar.Columns.Add("Muayene ID", typeof(string)); // Nullable (boş olabilir)
            dtFaturalar.Columns.Add("Yatış ID", typeof(string));   // Nullable (boş olabilir)
            dtFaturalar.Columns.Add("Toplam Tutar (₺)", typeof(decimal));
            dtFaturalar.Columns.Add("Ödeme Durumu", typeof(string));
            dtFaturalar.Columns.Add("Fatura Tarihi", typeof(string));

            // Örnek faturalar (Fiyat Tarifesi ile birebir tutarlı)
            dtFaturalar.Rows.Add(1, "24567891234", "Zeynep Kaya", "1", "", 850.00m, "Ödendi", DateTime.Today.ToString("yyyy-MM-dd"));
            dtFaturalar.Rows.Add(2, "12907520331", "Ahmet Yılmaz", "", "1", 2250.00m, "Ödenmedi", DateTime.Today.ToString("yyyy-MM-dd"));
            dtFaturalar.Rows.Add(3, "35678901235", "Mehmet Demir", "", "2", 9000.00m, "Ödendi", DateTime.Today.ToString("yyyy-MM-dd"));
            dtFaturalar.Rows.Add(4, "41234567890", "Ayşe Çelik", "2", "", 1395.00m, "Ödendi", DateTime.Today.ToString("yyyy-MM-dd"));
            dtFaturalar.Rows.Add(5, "63456789012", "Fatma Yıldız", "3", "4", 8475.00m, "Ödenmedi", DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"));
            dtFaturalar.Rows.Add(6, "74567890123", "Caner Koç", "4", "", 1005.00m, "Ödendi", DateTime.Today.ToString("yyyy-MM-dd"));

            // Seçili faturanın döküm tablosu (mevcut 16 tablodan JOIN ile çekilir)
            dtDetay = new DataTable();
            dtDetay.Columns.Add("Hizmet Türü", typeof(string));
            dtDetay.Columns.Add("Kaynak Tablo", typeof(string));
            dtDetay.Columns.Add("Açıklama", typeof(string));
            dtDetay.Columns.Add("Tutar (₺)", typeof(decimal));
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            // ÜST BAŞLIK (& karakterinin kaybolmaması için UseMnemonic = false)
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label
            {
                Text = "VEZNE & FATURALANDIRMA",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };
            var btnYeni = CreateActionButton("Yeni Fatura", ThemeColors.DarkButton, 140, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 145, 8);
            btnYeni.Click += (s, e) => FormuTemizle();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // ARAMA ÇUBUĞU + KASA ÖZETİ
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "Hasta TC / Ad Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 200, Location = new Point(145, 11), MaxLength = 25 };
            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(355, 10);
            btnSorgula.Click += BtnSorgula_Click;

            lblOzet = new Label
            {
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemeColors.DarkButton,
                AutoSize = true,
                Location = new Point(470, 15)
            };
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula, lblOzet });

            // SAĞ FORM PANELİ
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, BackColor = ThemeColors.ContentBg, AutoScroll = true };
            int y = 5;

            txtHastaTc = AddFormField(pnlForm, "Hasta TC Kimlik No (11 Hane)", ref y);
            txtHastaTc.MaxLength = 11;
            txtHastaTc.KeyPress += SadeceRakam_KeyPress;

            txtHastaAdSoyad = AddFormField(pnlForm, "Hasta Ad Soyad", ref y);
            txtHastaAdSoyad.KeyPress += SadeceHarf_KeyPress;

            txtMuayeneId = AddFormField(pnlForm, "Muayene ID (Opsiyonel)", ref y);
            txtMuayeneId.KeyPress += SadeceRakam_KeyPress;

            txtYatisId = AddFormField(pnlForm, "Yatış ID (Opsiyonel)", ref y);
            txtYatisId.KeyPress += SadeceRakam_KeyPress;

            txtToplamTutar = AddFormField(pnlForm, "Toplam Tutar (₺)", ref y);
            txtToplamTutar.KeyPress += SadeceTutar_KeyPress;

            cmbOdemeDurumu = AddComboField(pnlForm, "Ödeme Durumu", new[] { "Ödenmedi", "Ödendi" }, ref y);
            cmbOdemeDurumu.SelectedIndex = 0;

            pnlForm.Controls.Add(MakeLabel("Fatura Tarihi", 20, y));
            dtpFaturaTarihi = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            pnlForm.Controls.Add(dtpFaturaTarihi);
            y += 60;

            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 40);
            btnKaydet.Location = new Point(20, y);
            btnKaydet.Click += BtnKaydet_Click;

            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 100, 40);
            btnSil.Location = new Point(190, y);
            btnSil.Click += BtnSil_Click;

            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // ORTA ALAN: ÜSTTE FATURALAR TABLOSU, ALTTA SEÇİLİ FATURANIN DÖKÜMÜ
            var pnlOrta = new Panel { Dock = DockStyle.Fill };

            // Alt: Fatura Dökümü Paneli
            var pnlDetay = new Panel { Dock = DockStyle.Bottom, Height = 220, Padding = new Padding(0, 10, 0, 0) };
            lblDetayBaslik = new Label
            {
                Text = "FATURA DÖKÜMÜ (İçeriğini görmek için yukarıdan bir faturaya tıklayın)",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                Dock = DockStyle.Top,
                Height = 28
            };
            dgvDetay = CreateDgv();
            dgvDetay.DataSource = dtDetay;
            dgvDetay.DataBindingComplete += (s, e) =>
            {
                dgvDetay.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgvDetay.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                if (dgvDetay.Columns.Contains("Açıklama"))
                    dgvDetay.Columns["Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            };
            pnlDetay.Controls.Add(dgvDetay);
            pnlDetay.Controls.Add(lblDetayBaslik);

            // Üst: Faturalar Tablosu
            dgvFaturalar = CreateDgv();
            dgvFaturalar.ColumnAdded += (s, e) =>
            {
                if (e.Column.Name == "fatura_id") e.Column.Visible = false;
            };
            dgvFaturalar.CellClick += DgvFaturalar_CellClick;
            dgvFaturalar.DataBindingComplete += (s, e) =>
            {
                dgvFaturalar.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgvFaturalar.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                if (dgvFaturalar.Columns.Contains("fatura_id"))
                    dgvFaturalar.Columns["fatura_id"].Visible = false;
                if (dgvFaturalar.Columns.Contains("Fatura Tarihi"))
                    dgvFaturalar.Columns["Fatura Tarihi"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                Renklendir();
            };

            pnlOrta.Controls.Add(dgvFaturalar);
            pnlOrta.Controls.Add(pnlDetay);

            this.Controls.Add(pnlOrta);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        private void YenileGrid()
        {
            dgvFaturalar.DataSource = null;
            dgvFaturalar.DataSource = dtFaturalar;
            GuncelleOzet();
        }

        private void Renklendir()
        {
            foreach (DataGridViewRow row in dgvFaturalar.Rows)
            {
                string durum = row.Cells["Ödeme Durumu"].Value?.ToString() ?? "";
                row.DefaultCellStyle.BackColor = durum == "Ödendi"
                    ? Color.FromArgb(230, 255, 230)
                    : Color.FromArgb(255, 248, 220);
            }
        }

        private void GuncelleOzet()
        {
            decimal odenen = 0, bekleyen = 0;
            foreach (DataRow r in dtFaturalar.Rows)
            {
                decimal t = Convert.ToDecimal(r["Toplam Tutar (₺)"]);
                if (r["Ödeme Durumu"].ToString() == "Ödendi") odenen += t;
                else bekleyen += t;
            }
            lblOzet.Text = $"Ödenen: ₺{odenen:N2}  |  Bekleyen: ₺{bekleyen:N2}";
        }

        // Seçili faturanın hangi muayene / tahlil / reçete / yatış kalemlerinden oluştuğunu gösterir
        private void YukleFaturaDokumu(int faturaId, string muayeneId, string yatisId, string hastaAd, decimal toplamTutar)
        {
            // TODO [SQL - SELECT JOIN (Fatura Dökümü - Mevcut 16 Tablodan)]:
            // 1) Muayene varsa:
            //    SELECT m.teshis_aciklamasi, t.tahlil_turu, i.ilac_adi, ri.kutu_adedi
            //    FROM muayeneler m
            //    LEFT JOIN tahlil_sonuclari t ON m.muayene_id = t.muayene_id
            //    LEFT JOIN receteler r ON m.muayene_id = r.muayene_id
            //    LEFT JOIN recete_ilaclari ri ON r.recete_id = ri.recete_id
            //    LEFT JOIN ilaclar i ON ri.ilac_id = i.ilac_id
            //    WHERE m.muayene_id = @muayeneId;
            // 2) Yatış varsa:
            //    SELECT o.oda_numarasi, o.oda_tipi, o.gunluk_ucret,
            //           GREATEST(1, COALESCE(yk.cikis_tarihi, CURRENT_DATE) - yk.giris_tarihi) AS gun_sayisi
            //    FROM yatis_kayitlari yk
            //    JOIN yataklar yt ON yk.yatak_id = yt.yatak_id
            //    JOIN odalar o ON yt.oda_id = o.oda_id
            //    WHERE yk.yatis_id = @yatisId;

            dtDetay.Rows.Clear();
            lblDetayBaslik.Text = $"FATURA DÖKÜMÜ — {hastaAd} (Fatura #{faturaId} | Toplam: ₺{toplamTutar:N2})";

            if (muayeneId == "1")
            {
                dtDetay.Rows.Add("Muayene", "muayeneler (#1)", "Dahiliye Muayenesi — Dr. Yusuf Sunav", 450.00m);
                dtDetay.Rows.Add("Tahlil", "tahlil_sonuclari", "Tam Kan Sayımı", 250.00m);
                dtDetay.Rows.Add("Reçete / İlaç", "recete_ilaclari", "Parol 500mg — 2 Kutu", 150.00m);
            }
            else if (muayeneId == "2")
            {
                dtDetay.Rows.Add("Muayene", "muayeneler (#2)", "Kardiyoloji Muayenesi — Dr. Ali Arda Dilek", 600.00m);
                dtDetay.Rows.Add("Tahlil", "tahlil_sonuclari", "EKG", 200.00m);
                dtDetay.Rows.Add("Tahlil", "tahlil_sonuclari", "Biyokimya Paneli", 300.00m);
                dtDetay.Rows.Add("Reçete / İlaç", "recete_ilaclari", "Beloc Zok 50mg (1 Kutu) + Coraspin 100mg (1 Kutu)", 295.00m);
            }
            else if (muayeneId == "3" && yatisId == "4")
            {
                dtDetay.Rows.Add("Muayene", "muayeneler (#3)", "Ortopedi Muayenesi — Dr. Oktay Sürmeli", 550.00m);
                dtDetay.Rows.Add("Tahlil", "tahlil_sonuclari", "MR Görüntüleme + Röntgen", 1850.00m);
                dtDetay.Rows.Add("Reçete / İlaç", "recete_ilaclari", "Dikloron 50mg — 1 Kutu", 75.00m);
                dtDetay.Rows.Add("Yatış / Oda", "yatis_kayitlari (#4) + odalar", "Oda YB-1 / Yatak Y-1 (Yoğun Bakım) — 2 Gün x ₺3.000,00", 6000.00m);
            }
            else if (muayeneId == "4")
            {
                dtDetay.Rows.Add("Muayene", "muayeneler (#4)", "Kulak Burun Boğaz Muayenesi — Dr. Yusuf Sunav", 500.00m);
                dtDetay.Rows.Add("Tahlil", "tahlil_sonuclari", "Tam Kan Sayımı", 250.00m);
                dtDetay.Rows.Add("Reçete / İlaç", "recete_ilaclari", "Augmentin 1g (1 Kutu) + Majezik 100mg (1 Kutu)", 255.00m);
            }
            else if (yatisId == "1")
            {
                dtDetay.Rows.Add("Yatış / Oda", "yatis_kayitlari (#1) + odalar", "Oda 101 / Yatak Y-1 (Standart) — 3 Gün x ₺750,00", 2250.00m);
            }
            else if (yatisId == "2")
            {
                dtDetay.Rows.Add("Yatış / Oda", "yatis_kayitlari (#2) + odalar", "Oda 201 / Yatak Y-1 (VIP) — 5 Gün x ₺1.800,00", 9000.00m);
            }
            else
            {
                // Yeni eklenen faturalar için otomatik döküm satırı
                string kaynak = !string.IsNullOrEmpty(muayeneId) ? $"muayeneler (#{muayeneId})" :
                                !string.IsNullOrEmpty(yatisId) ? $"yatis_kayitlari (#{yatisId})" : "faturalar";
                string tur = !string.IsNullOrEmpty(muayeneId) ? "Muayene Hizmeti" :
                             !string.IsNullOrEmpty(yatisId) ? "Yatış / Oda Ücreti" : "Genel Hastane Hizmeti";
                dtDetay.Rows.Add(tur, kaynak, $"{hastaAd} — {tur} bedeli", toplamTutar);
            }
        }

        // =========================================================================
        // 3. İŞLEM METOTLARI (EKLE / GÜNCELLE / SİL / ARA)
        // =========================================================================
        private void BtnSorgula_Click(object? sender, EventArgs e)
        {
            string f = txtAra.Text.Trim().Replace("'", "''");
            // TODO [SQL - SELECT WHERE]:
            // WHERE k.tc_kimlik LIKE @filtre OR (k.ad || ' ' || k.soyad) ILIKE @filtre;
            dtFaturalar.DefaultView.RowFilter = string.IsNullOrEmpty(f) ? "" :
                $"[Hasta TC] LIKE '%{f}%' OR [Hasta Ad Soyad] LIKE '%{f}%'";
        }

        private void DgvFaturalar_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvFaturalar.Rows[e.RowIndex];

            seciliFaturaId = Convert.ToInt32(row.Cells["fatura_id"].Value);
            string tc = row.Cells["Hasta TC"].Value?.ToString() ?? "";
            string adSoyad = row.Cells["Hasta Ad Soyad"].Value?.ToString() ?? "";
            string muayeneId = row.Cells["Muayene ID"].Value?.ToString() ?? "";
            string yatisId = row.Cells["Yatış ID"].Value?.ToString() ?? "";
            decimal toplam = Convert.ToDecimal(row.Cells["Toplam Tutar (₺)"].Value);

            txtHastaTc.Text = tc;
            txtHastaAdSoyad.Text = adSoyad;
            txtMuayeneId.Text = muayeneId;
            txtYatisId.Text = yatisId;
            txtToplamTutar.Text = toplam.ToString("0.00");
            cmbOdemeDurumu.Text = row.Cells["Ödeme Durumu"].Value?.ToString() ?? "Ödenmedi";

            if (DateTime.TryParse(row.Cells["Fatura Tarihi"].Value?.ToString(), out var dt))
                dtpFaturaTarihi.Value = dt;

            YukleFaturaDokumu(seciliFaturaId, muayeneId, yatisId, adSoyad, toplam);
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            string tc = txtHastaTc.Text.Trim();
            string adSoyad = txtHastaAdSoyad.Text.Trim();
            string muayeneId = txtMuayeneId.Text.Trim();
            string yatisId = txtYatisId.Text.Trim();
            string tutarText = txtToplamTutar.Text.Trim().Replace(',', '.');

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
            if (!decimal.TryParse(tutarText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tutar) || tutar <= 0)
            {
                MessageBox.Show("Lütfen 0'dan büyük geçerli bir Toplam Tutar giriniz.", "Geçersiz Tutar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtToplamTutar.Focus(); return;
            }
            if (cmbOdemeDurumu.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Ödeme Durumu seçiniz.", "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string tarih = dtpFaturaTarihi.Value.ToString("yyyy-MM-dd");

            if (seciliFaturaId == -1)
            {
                // TODO [SQL - INSERT]:
                // INSERT INTO faturalar (hasta_id, muayene_id, yatis_id, toplam_tutar, odeme_durumu, fatura_tarihi)
                // VALUES (@hastaId, @muayeneId, @yatisId, @toplamTutar, @odemeDurumu, @faturaTarihi);
                int yeniId = dtFaturalar.Rows.Count > 0 ? Convert.ToInt32(dtFaturalar.Compute("MAX(fatura_id)", "")) + 1 : 1;
                dtFaturalar.Rows.Add(yeniId, tc, adSoyad, muayeneId, yatisId, tutar, cmbOdemeDurumu.Text, tarih);
                YukleFaturaDokumu(yeniId, muayeneId, yatisId, adSoyad, tutar);
            }
            else
            {
                // TODO [SQL - UPDATE]:
                // UPDATE faturalar
                // SET muayene_id = @muayeneId, yatis_id = @yatisId, toplam_tutar = @toplamTutar,
                //     odeme_durumu = @odemeDurumu, fatura_tarihi = @faturaTarihi
                // WHERE fatura_id = @seciliFaturaId;
                foreach (DataRow row in dtFaturalar.Rows)
                {
                    if ((int)row["fatura_id"] == seciliFaturaId)
                    {
                        row["Hasta TC"] = tc;
                        row["Hasta Ad Soyad"] = adSoyad;
                        row["Muayene ID"] = muayeneId;
                        row["Yatış ID"] = yatisId;
                        row["Toplam Tutar (₺)"] = tutar;
                        row["Ödeme Durumu"] = cmbOdemeDurumu.Text;
                        row["Fatura Tarihi"] = tarih;
                        break;
                    }
                }
                YukleFaturaDokumu(seciliFaturaId, muayeneId, yatisId, adSoyad, tutar);
            }

            YenileGrid();
            FormuTemizle();
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            if (seciliFaturaId == -1) return;
            if (MessageBox.Show("Seçili fatura kaydı silinecek. Onaylıyor musunuz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            // TODO [SQL - DELETE]:
            // DELETE FROM faturalar WHERE fatura_id = @seciliFaturaId;
            foreach (DataRow row in dtFaturalar.Rows)
            {
                if ((int)row["fatura_id"] == seciliFaturaId) { dtFaturalar.Rows.Remove(row); break; }
            }
            dtDetay.Rows.Clear();
            lblDetayBaslik.Text = "FATURA DÖKÜMÜ (İçeriğini görmek için yukarıdan bir faturaya tıklayın)";
            YenileGrid();
            FormuTemizle();
        }

        private void FormuTemizle()
        {
            seciliFaturaId = -1;
            txtHastaTc.Clear();
            txtHastaAdSoyad.Clear();
            txtMuayeneId.Clear();
            txtYatisId.Clear();
            txtToplamTutar.Clear();
            cmbOdemeDurumu.SelectedIndex = 0;
            dtpFaturaTarihi.Value = DateTime.Today;
            dgvFaturalar.ClearSelection();
        }

        // =========================================================================
        // 4. YARDIMCI METOTLAR
        // =========================================================================
        private void SadeceRakam_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true;
        }

        private void SadeceHarf_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && !char.IsWhiteSpace(e.KeyChar)) e.Handled = true;
        }

        private void SadeceTutar_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ',' && e.KeyChar != '.') e.Handled = true;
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
