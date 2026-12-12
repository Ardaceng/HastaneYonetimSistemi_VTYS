using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;
using Npgsql;

namespace HastaneYonetimSistemi.Modules
{
    // =========================================================================
    // VEZNE & FATURALANDIRMA
    // Kullanılan Tablo:
    //   faturalar (fatura_id, hasta_id, muayene_id [Nullable], yatis_id [Nullable],
    //              toplam_tutar, odeme_durumu, fatura_tarihi)
    // Fatura dökümü ve otomatik fiyat hesaplaması: muayeneler, poliklinikler,
    // tahlil_sonuclari, recete_ilaclari, ilaclar, yatis_kayitlari, odalar ve
    // hizmet_tarifeleri tablolarından JOIN ile canlı çekilir.
    // =========================================================================
    public class UcVezneFatura : UserControl, ISekmeYenilenebilir
    {
        private DataTable dtFaturalar = new DataTable();
        private DataTable dtDetay = new DataTable();
        private DataGridView dgvFaturalar, dgvDetay;

        private TextBox txtAra, txtHastaTc, txtHastaAdSoyad, txtMuayeneId, txtYatisId, txtToplamTutar;
        private ComboBox cmbOdemeDurumu;
        private DateTimePicker dtpFaturaTarihi;
        private Label lblOzet, lblDetayBaslik;

        private int seciliFaturaId = -1;

        public UcVezneFatura()
        {
            this.BackColor = ThemeColors.ContentBg;
            this.Padding = new Padding(12);

            dtDetay.Columns.Add("Hizmet Türü", typeof(string));
            dtDetay.Columns.Add("Kaynak Tablo", typeof(string));
            dtDetay.Columns.Add("Açıklama", typeof(string));
            dtDetay.Columns.Add("Tutar (₺)", typeof(decimal));

            BuildUI();
            FaturalariYukle();

            // Açılışta ilk faturanın dökümünü otomatik yükle
            this.HandleCreated += (s, e) =>
            {
                if (dgvFaturalar.Rows.Count > 0)
                    DgvFaturalar_CellClick(dgvFaturalar, new DataGridViewCellEventArgs(0, 0));
            };
        }

        public void SekmeSecildi()
        {
            FaturalariYukle();
            if (dgvFaturalar.Rows.Count > 0)
                DgvFaturalar_CellClick(dgvFaturalar, new DataGridViewCellEventArgs(0, 0));
        }

        // =========================================================================
        // 1. VERİTABANINDAN VERİ YÜKLEME + OTOMATİK FATURA SENKRONİZASYONU
        // =========================================================================
        private void FaturalariYukle()
        {
            // PostgreSQL Stored Procedure: Faturalanmamış muayene/yatışları otomatik faturala ve birleştir
            try
            {
                DbHelper.KomutCalistir("CALL sp_otomatik_faturalari_senkronize_et();");
            }
            catch
            {
                // veritabani_nesneleri.sql henüz çalıştırılmadıysa mevcut faturaları göstermeye devam et
            }

            dtFaturalar = DbHelper.SorguCalistir(@"
                SELECT f.fatura_id, k.tc_kimlik AS ""Hasta TC"",
                       (k.ad || ' ' || k.soyad) AS ""Hasta Ad Soyad"",
                       COALESCE(f.muayene_id::text, '') AS ""Muayene ID"",
                       COALESCE(f.yatis_id::text, '') AS ""Yatış ID"",
                       f.toplam_tutar AS ""Toplam Tutar (₺)"",
                       f.odeme_durumu AS ""Ödeme Durumu"",
                       TO_CHAR(f.fatura_tarihi, 'YYYY-MM-DD') AS ""Fatura Tarihi""
                FROM faturalar f
                JOIN hastalar h ON f.hasta_id = h.hasta_id
                JOIN kisiler k ON h.hasta_id = k.kisi_id
                ORDER BY f.fatura_tarihi DESC, f.fatura_id DESC;");
            YenileGrid();
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 4, 0, 4) };
            var lblTitle = new Label
            {
                Text = "VEZNE & FATURALANDIRMA",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };
            var btnSenkron = CreateActionButton("Faturaları Senkronize Et", ThemeColors.DarkButton, 190, 36);
            btnSenkron.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSenkron.Location = new Point(Math.Max(0, pnlHeader.Width - 194), 8);
            btnSenkron.Click += (s, e) =>
            {
                FaturalariYukle();
                if (dgvFaturalar.Rows.Count > 0)
                    DgvFaturalar_CellClick(dgvFaturalar, new DataGridViewCellEventArgs(0, 0));
                MessageBox.Show("Tüm muayene, tahlil, reçete ve yatış kayıtları otomatik olarak faturalarla senkronize edildi.",
                    "Senkronizasyon Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnSenkron });

            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 4) };
            var lblAra = new Label { Text = "Hasta TC / Ad Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 12) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 200, Location = new Point(145, 9), MaxLength = 25 };
            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 96, 30);
            btnSorgula.Location = new Point(355, 8);
            btnSorgula.Click += BtnSorgula_Click;

            lblOzet = new Label
            {
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemeColors.DarkButton,
                AutoSize = true,
                Location = new Point(465, 13)
            };
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula, lblOzet });

            var pnlForm = new Panel
            {
                Dock = DockStyle.Right,
                Width = 315,
                BackColor = ThemeColors.ContentBg,
                AutoScroll = true,
                Padding = new Padding(12, 6, 12, 12)
            };
            int y = 6;
            const int fieldWidth = 275;

            txtHastaTc = AddFormField(pnlForm, "Hasta TC Kimlik No", fieldWidth, ref y);
            txtHastaTc.ReadOnly = true;
            txtHastaTc.BackColor = Color.FromArgb(245, 247, 250);

            txtHastaAdSoyad = AddFormField(pnlForm, "Hasta Ad Soyad", fieldWidth, ref y);
            txtHastaAdSoyad.ReadOnly = true;
            txtHastaAdSoyad.BackColor = Color.FromArgb(245, 247, 250);

            txtMuayeneId = AddFormField(pnlForm, "Muayene ID", fieldWidth, ref y);
            txtMuayeneId.ReadOnly = true;
            txtMuayeneId.BackColor = Color.FromArgb(245, 247, 250);

            txtYatisId = AddFormField(pnlForm, "Yatış ID", fieldWidth, ref y);
            txtYatisId.ReadOnly = true;
            txtYatisId.BackColor = Color.FromArgb(245, 247, 250);

            var btnHesapla = CreateActionButton("Tutarı Tarifeden Yenile", ThemeColors.DarkButton, fieldWidth, 30);
            btnHesapla.Location = new Point(12, y);
            btnHesapla.Click += BtnOtomatikHesapla_Click;
            pnlForm.Controls.Add(btnHesapla);
            y += 38;

            txtToplamTutar = AddFormField(pnlForm, "Toplam Tutar (₺)", fieldWidth, ref y);
            txtToplamTutar.ReadOnly = true;
            txtToplamTutar.BackColor = Color.FromArgb(245, 247, 250);

            cmbOdemeDurumu = AddComboField(pnlForm, "Ödeme Durumu", new[] { "Ödenmedi", "Ödendi" }, fieldWidth, ref y);
            cmbOdemeDurumu.SelectedIndex = 0;

            pnlForm.Controls.Add(MakeLabel("Fatura Tarihi", 12, y));
            dtpFaturaTarihi = new DateTimePicker
            {
                Font = new Font("Segoe UI", 10.5f),
                Width = fieldWidth,
                Location = new Point(12, y + 20),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            pnlForm.Controls.Add(dtpFaturaTarihi);
            y += 56;

            var btnKaydet = CreateActionButton("Ödemeyi Güncelle", ThemeColors.SaveGreen, 162, 38);
            btnKaydet.Location = new Point(12, y);
            btnKaydet.Click += BtnKaydet_Click;

            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 103, 38);
            btnSil.Location = new Point(184, y);
            btnSil.Click += BtnSil_Click;

            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            var pnlOrta = new Panel { Dock = DockStyle.Fill };

            var pnlDetay = new Panel { Dock = DockStyle.Bottom, Height = 215, Padding = new Padding(0, 8, 0, 0) };
            lblDetayBaslik = new Label
            {
                Text = "FATURA DÖKÜMÜ (İçeriğini görmek için yukarıdan bir faturaya tıklayın)",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                Dock = DockStyle.Top,
                Height = 26
            };
            dgvDetay = CreateDgv();
            dgvDetay.DataSource = dtDetay;
            dgvDetay.DataBindingComplete += (s, e) =>
            {
                dgvDetay.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgvDetay.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
                if (dgvDetay.Columns.Contains("Açıklama"))
                    dgvDetay.Columns["Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            };
            pnlDetay.Controls.Add(dgvDetay);
            pnlDetay.Controls.Add(lblDetayBaslik);

            dgvFaturalar = CreateDgv();
            dgvFaturalar.ColumnAdded += (s, e) =>
            {
                if (e.Column.Name == "fatura_id") e.Column.Visible = false;
            };
            dgvFaturalar.CellClick += DgvFaturalar_CellClick;
            dgvFaturalar.DataBindingComplete += (s, e) =>
            {
                dgvFaturalar.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgvFaturalar.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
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
                if (ThemeColors.KoyuMod)
                {
                    row.DefaultCellStyle.BackColor = durum == "Ödendi"
                        ? Color.FromArgb(20, 62, 48)
                        : Color.FromArgb(68, 53, 24);
                    row.DefaultCellStyle.ForeColor = ThemeColors.TextLight;
                }
                else
                {
                    row.DefaultCellStyle.BackColor = durum == "Ödendi"
                        ? Color.FromArgb(230, 255, 230)
                        : Color.FromArgb(255, 248, 220);
                    row.DefaultCellStyle.ForeColor = ThemeColors.TextDark;
                }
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

        // Muayene ID ve/veya Yatış ID'den kalemleri ve gerçek birim fiyatlarını (hizmet_tarifeleri + odalar JOIN) çeker.
        // Teşhis mahremiyeti korunduğu için teshis_aciklamasi gösterilmez; yalnızca poliklinik muayene adı gösterilir.
        private decimal KalemleriDoldurVeTopla(string muayeneId, string yatisId, string hastaAd)
        {
            dtDetay.Rows.Clear();
            decimal hesaplananToplam = 0m;

            if (int.TryParse(muayeneId, out int mId))
            {
                // 1) Poliklinik Muayene Ücreti (poliklinikler -> hizmet_tarifeleri)
                var dtM = DbHelper.SorguCalistir(@"
                    SELECT COALESCE(p.poliklinik_adi, 'Genel Poliklinik') AS poliklinik,
                           (d.unvan || ' ' || dk.ad || ' ' || dk.soyad) AS doktor,
                           COALESCE(ht.birim_fiyat, 500.00) AS ucret
                    FROM muayeneler m
                    JOIN randevular r ON m.randevu_id = r.randevu_id
                    JOIN doktorlar d ON r.doktor_id = d.doktor_id
                    JOIN kisiler dk ON d.doktor_id = dk.kisi_id
                    LEFT JOIN poliklinikler p ON d.poliklinik_id = p.poliklinik_id
                    LEFT JOIN hizmet_tarifeleri ht ON p.tarife_id = ht.tarife_id
                    WHERE m.muayene_id = @id;",
                    new NpgsqlParameter("@id", mId));
                foreach (DataRow r in dtM.Rows)
                {
                    decimal ucret = Convert.ToDecimal(r["ucret"]);
                    hesaplananToplam += ucret;
                    dtDetay.Rows.Add("Muayene", $"muayeneler (#{mId})", $"{r["poliklinik"]} Muayenesi — {r["doktor"]}", ucret);
                }

                // 2) Tahlil / Görüntüleme Ücretleri (tahlil_sonuclari -> hizmet_tarifeleri)
                var dtT = DbHelper.SorguCalistir(@"
                    SELECT t.tahlil_turu, COALESCE(ht.birim_fiyat, 250.00) AS ucret
                    FROM tahlil_sonuclari t
                    LEFT JOIN hizmet_tarifeleri ht ON t.tarife_id = ht.tarife_id
                    WHERE t.muayene_id = @id;",
                    new NpgsqlParameter("@id", mId));
                foreach (DataRow r in dtT.Rows)
                {
                    decimal ucret = Convert.ToDecimal(r["ucret"]);
                    hesaplananToplam += ucret;
                    dtDetay.Rows.Add("Tahlil", "tahlil_sonuclari", r["tahlil_turu"].ToString(), ucret);
                }

                // 3) Reçete İlaç Ücretleri (recete_ilaclari -> ilaclar -> hizmet_tarifeleri)
                var dtI = DbHelper.SorguCalistir(@"
                    SELECT i.ilac_adi, ri.kutu_adedi,
                           (ri.kutu_adedi * COALESCE(ht.birim_fiyat, 75.00)) AS ucret
                    FROM recete_ilaclari ri
                    JOIN receteler rec ON ri.recete_id = rec.recete_id
                    JOIN ilaclar i ON ri.ilac_id = i.ilac_id
                    LEFT JOIN hizmet_tarifeleri ht ON i.tarife_id = ht.tarife_id
                    WHERE rec.muayene_id = @id;",
                    new NpgsqlParameter("@id", mId));
                foreach (DataRow r in dtI.Rows)
                {
                    decimal ucret = Convert.ToDecimal(r["ucret"]);
                    hesaplananToplam += ucret;
                    dtDetay.Rows.Add("Reçete / İlaç", "recete_ilaclari", $"{r["ilac_adi"]} — {r["kutu_adedi"]} Kutu", ucret);
                }
            }

            if (int.TryParse(yatisId, out int yId))
            {
                // 4) Yatış / Oda Ücreti (yatis_kayitlari -> yataklar -> odalar)
                var dtY = DbHelper.SorguCalistir(@"
                    SELECT o.oda_numarasi, o.oda_tipi, yt.yatak_numarasi, o.gunluk_ucret,
                           GREATEST(1, COALESCE(yk.cikis_tarihi, CURRENT_DATE) - yk.giris_tarihi) AS gun_sayisi
                    FROM yatis_kayitlari yk
                    JOIN yataklar yt ON yk.yatak_id = yt.yatak_id
                    JOIN odalar o ON yt.oda_id = o.oda_id
                    WHERE yk.yatis_id = @id;",
                    new NpgsqlParameter("@id", yId));
                foreach (DataRow r in dtY.Rows)
                {
                    int gun = Convert.ToInt32(r["gun_sayisi"]);
                    decimal ucret = Convert.ToDecimal(r["gunluk_ucret"]);
                    decimal araToplam = gun * ucret;
                    hesaplananToplam += araToplam;
                    dtDetay.Rows.Add("Yatış / Oda", $"yatis_kayitlari (#{yId}) + odalar",
                        $"Oda {r["oda_numarasi"]} / Yatak {r["yatak_numarasi"]} ({r["oda_tipi"]}) — {gun} Gün x ₺{ucret:N2}",
                        araToplam);
                }
            }

            return hesaplananToplam;
        }

        private void YukleFaturaDokumu(int faturaId, string muayeneId, string yatisId, string hastaAd, decimal toplamTutar)
        {
            lblDetayBaslik.Text = $"FATURA DÖKÜMÜ — {hastaAd} (Fatura #{faturaId} | Toplam: ₺{toplamTutar:N2})";
            KalemleriDoldurVeTopla(muayeneId, yatisId, hastaAd);

            if (dtDetay.Rows.Count == 0)
                dtDetay.Rows.Add("Genel Hastane Hizmeti", "faturalar", $"{hastaAd} — Hastane hizmet bedeli", toplamTutar);
        }

        // PostgreSQL Fonksiyonu: fn_fatura_tutar_hesapla(@mId, @yId) üzerinden seçili faturanın güncel tutarını hesaplar
        private void BtnOtomatikHesapla_Click(object? sender, EventArgs e)
        {
            if (seciliFaturaId == -1)
            {
                MessageBox.Show("Lütfen önce tablodan bir fatura seçiniz.", "Fatura Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string muayeneId = txtMuayeneId.Text.Trim();
            string yatisId = txtYatisId.Text.Trim();

            object? hesapObj = DbHelper.TekDegerAl(
                "SELECT fn_fatura_tutar_hesapla(@mId, @yId);",
                NullableInt("@mId", muayeneId),
                NullableInt("@yId", yatisId));

            decimal toplam = (hesapObj != null && hesapObj != DBNull.Value)
                ? Convert.ToDecimal(hesapObj)
                : KalemleriDoldurVeTopla(muayeneId, yatisId, txtHastaAdSoyad.Text.Trim());

            KalemleriDoldurVeTopla(muayeneId, yatisId, txtHastaAdSoyad.Text.Trim());
            txtToplamTutar.Text = toplam.ToString("0.00");
            lblDetayBaslik.Text = $"FATURA DÖKÜMÜ — {txtHastaAdSoyad.Text} (Fatura #{seciliFaturaId} | Güncel Toplam: ₺{toplam:N2})";
        }

        // =========================================================================
        // 3. İŞLEM METOTLARI (EKLE / GÜNCELLE / SİL / ARA)
        // =========================================================================
        private void BtnSorgula_Click(object? sender, EventArgs e)
        {
            string f = txtAra.Text.Trim().Replace("'", "''");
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
            if (seciliFaturaId == -1)
            {
                MessageBox.Show("Faturalar hastaların muayene ve yatış kayıtlarına göre otomatik oluşturulur.\nLütfen ödeme durumunu güncellemek için listeden bir fatura seçiniz.",
                    "Fatura Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string tutarText = txtToplamTutar.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(tutarText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal tutar) || tutar < 0)
            {
                MessageBox.Show("Geçerli bir tutar bulunamadı.", "Geçersiz Tutar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbOdemeDurumu.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Ödeme Durumu seçiniz.", "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DbHelper.KomutCalistir(
                    @"UPDATE faturalar
                      SET toplam_tutar = @tutar, odeme_durumu = @durum, fatura_tarihi = @tarih
                      WHERE fatura_id = @id;",
                    new NpgsqlParameter("@tutar", tutar),
                    new NpgsqlParameter("@durum", cmbOdemeDurumu.Text),
                    new NpgsqlParameter("@tarih", dtpFaturaTarihi.Value.Date),
                    new NpgsqlParameter("@id", seciliFaturaId));
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Veritabanı hatası: " + ex.MessageText, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            FaturalariYukle();
            FormuTemizle();
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            if (seciliFaturaId == -1) return;
            if (MessageBox.Show("Seçili fatura kaydı silinecek. Onaylıyor musunuz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                DbHelper.KomutCalistir("DELETE FROM faturalar WHERE fatura_id = @id;",
                    new NpgsqlParameter("@id", seciliFaturaId));
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Veritabanı hatası: " + ex.MessageText, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            dtDetay.Rows.Clear();
            lblDetayBaslik.Text = "FATURA DÖKÜMÜ (İçeriğini görmek için yukarıdan bir faturaya tıklayın)";
            FaturalariYukle();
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
        private static NpgsqlParameter NullableInt(string ad, string metin)
        {
            var p = new NpgsqlParameter(ad, NpgsqlTypes.NpgsqlDbType.Integer);
            p.Value = int.TryParse(metin, out int v) ? (object)v : DBNull.Value;
            return p;
        }

        private TextBox AddFormField(Panel parent, string label, int width, ref int y)
        {
            parent.Controls.Add(MakeLabel(label, 12, y));
            var txt = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = width, Location = new Point(12, y + 20) };
            parent.Controls.Add(txt);
            y += 52;
            return txt;
        }

        private ComboBox AddComboField(Panel parent, string label, string[] items, int width, ref int y)
        {
            parent.Controls.Add(MakeLabel(label, 12, y));
            var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = width, Location = new Point(12, y + 20), DropDownStyle = ComboBoxStyle.DropDownList };
            cmb.Items.AddRange(items);
            parent.Controls.Add(cmb);
            y += 52;
            return cmb;
        }

        private static Label MakeLabel(string text, int x, int y) =>
            new Label { Text = text, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(x, y) };

        private static Button CreateActionButton(string text, Color bg, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(w, h),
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
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f),
                RowTemplate = { Height = 32 }
            };
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SidebarBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 36;
            return dgv;
        }
    }
}
