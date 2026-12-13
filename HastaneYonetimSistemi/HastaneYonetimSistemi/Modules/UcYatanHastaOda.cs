using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;
using Npgsql;

namespace HastaneYonetimSistemi.Modules
{
    // =========================================================================
    // YATAN HASTA, ODA VE YATAK YÖNETİMİ
    // Kullanılan Tablolar (veritabani_kurulum.sql ile birebir uyumlu):
    //   1) odalar          (oda_id, oda_numarasi, kat, oda_tipi, gunluk_ucret)
    //   2) yataklar        (yatak_id, oda_id, yatak_numarasi, dolu_mu)
    //   3) yatis_kayitlari (yatis_id, hasta_id, yatak_id, sorumlu_doktor_id, giris_tarihi, cikis_tarihi)
    // =========================================================================
    public class UcYatanHastaOda : UserControl, ISekmeYenilenebilir
    {
        private DataTable dtOdalar = new DataTable();
        private DataTable dtYataklar = new DataTable();
        private DataTable dtYatislar = new DataTable();
        private DataTable dtDoktorlar = new DataTable();

        private DataGridView dgvYatislar, dgvYataklar, dgvOdalar;
        private TextBox txtAra, txtHastaTc, txtHastaAdSoyad;
        private ComboBox cmbOda, cmbYatak, cmbDoktor;
        private DateTimePicker dtpGirisTarihi, dtpCikisTarihi;

        private int seciliYatisId = -1;
        private int eskiYatakId = -1;

        public UcYatanHastaOda()
        {
            this.BackColor = ThemeColors.ContentBg;
            this.Padding = new Padding(12);
            BuildUI();
            VerileriYukle();
        }

        public void SekmeSecildi() => VerileriYukle();

        // =========================================================================
        // 1. VERİTABANINDAN VERİ YÜKLEME
        // =========================================================================
        private void VerileriYukle()
        {
            dtOdalar = DbHelper.SorguCalistir(
                @"SELECT oda_id, oda_numarasi AS ""Oda No"", kat AS ""Kat"",
                         oda_tipi AS ""Oda Tipi"", gunluk_ucret AS ""Günlük Ücret (₺)""
                  FROM odalar ORDER BY oda_numarasi;");

            dtYataklar = DbHelper.SorguCalistir(
                @"SELECT y.yatak_id, y.oda_id, o.oda_numarasi AS ""Oda No"", o.oda_tipi AS ""Oda Tipi"",
                         y.yatak_numarasi AS ""Yatak No"", y.dolu_mu,
                         CASE WHEN y.dolu_mu THEN 'Dolu' ELSE 'Boş' END AS ""Durum""
                  FROM yataklar y
                  JOIN odalar o ON y.oda_id = o.oda_id
                  ORDER BY o.oda_numarasi, y.yatak_numarasi;");

            dtYatislar = DbHelper.SorguCalistir(
                @"SELECT yk.yatis_id, yk.yatak_id, k.tc_kimlik AS ""Hasta TC"",
                         (k.ad || ' ' || k.soyad) AS ""Hasta Ad Soyad"",
                         o.oda_numarasi AS ""Oda No"", yt.yatak_numarasi AS ""Yatak No"",
                         o.oda_tipi AS ""Oda Tipi"",
                         (d.unvan || ' ' || dk.ad || ' ' || dk.soyad) AS ""Sorumlu Doktor"",
                         TO_CHAR(yk.giris_tarihi, 'YYYY-MM-DD') AS ""Giriş Tarihi"",
                         COALESCE(TO_CHAR(yk.cikis_tarihi, 'YYYY-MM-DD'), '') AS ""Çıkış Tarihi"",
                         fn_yatis_ucret_hesapla(yk.yatis_id) AS ""Yatış Ücreti (₺)""
                  FROM yatis_kayitlari yk
                  JOIN hastalar h  ON yk.hasta_id = h.hasta_id
                  JOIN kisiler k   ON h.hasta_id = k.kisi_id
                  JOIN yataklar yt ON yk.yatak_id = yt.yatak_id
                  JOIN odalar o    ON yt.oda_id = o.oda_id
                  JOIN doktorlar d ON yk.sorumlu_doktor_id = d.doktor_id
                  JOIN kisiler dk  ON d.doktor_id = dk.kisi_id
                  ORDER BY yk.giris_tarihi DESC, yk.yatis_id DESC;");

            dtDoktorlar = DbHelper.SorguCalistir(
                @"SELECT d.doktor_id, (d.unvan || ' ' || k.ad || ' ' || k.soyad) AS ad
                  FROM doktorlar d
                  JOIN kisiler k ON d.doktor_id = k.kisi_id
                  ORDER BY k.ad;");

            cmbOda.Items.Clear();
            foreach (DataRow r in dtOdalar.Rows)
                cmbOda.Items.Add($"{r["Oda No"]} - {r["Oda Tipi"]} ({r["Kat"]})");

            cmbDoktor.Items.Clear();
            foreach (DataRow r in dtDoktorlar.Rows)
                cmbDoktor.Items.Add(r["ad"].ToString()!);

            YenileGridler();
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 4, 0, 4) };
            var lblTitle = new Label
            {
                Text = "YATAN HASTA, ODA VE YATAK YÖNETİMİ",
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };
            var btnYeni = CreateActionButton("Yeni Yatış Kaydı", ThemeColors.DarkButton, 150, 36);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(Math.Max(0, pnlHeader.Width - 154), 8);
            btnYeni.Click += (s, e) => FormuTemizle();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 4) };
            var lblAra = new Label { Text = "Hasta TC / Oda Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 12) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 210, Location = new Point(185, 9), MaxLength = 20 };
            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 96, 30);
            btnSorgula.Location = new Point(405, 8);
            btnSorgula.Click += BtnSorgula_Click;
            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula });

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

            txtHastaTc = AddFormField(pnlForm, "Hasta TC Kimlik No (11 Hane)", fieldWidth, ref y);
            txtHastaTc.MaxLength = 11;
            txtHastaTc.KeyPress += SadeceRakam_KeyPress;
            txtHastaTc.TextChanged += (s, e) =>
            {
                TemizleHarfGirdisi(txtHastaTc);
                if (txtHastaTc.Text.Length == 11)
                {
                    string? ad = DbHelper.HastaAdSoyadGetir(txtHastaTc.Text);
                    if (!string.IsNullOrEmpty(ad)) txtHastaAdSoyad.Text = ad;
                }
            };

            txtHastaAdSoyad = AddFormField(pnlForm, "Hasta Ad Soyad", fieldWidth, ref y);
            txtHastaAdSoyad.MaxLength = 80;
            txtHastaAdSoyad.KeyPress += SadeceHarf_KeyPress;

            cmbOda = AddComboField(pnlForm, "Oda Seçimi", Array.Empty<string>(), fieldWidth, ref y);
            cmbOda.SelectedIndexChanged += (s, e) => YataklariDoldur();

            cmbYatak = AddComboField(pnlForm, "Yatak Seçimi (yataklar)", Array.Empty<string>(), fieldWidth, ref y);

            cmbDoktor = AddComboField(pnlForm, "Sorumlu Doktor", Array.Empty<string>(), fieldWidth, ref y);

            pnlForm.Controls.Add(MakeLabel("Giriş Tarihi", 12, y));
            dtpGirisTarihi = new DateTimePicker
            {
                Font = new Font("Segoe UI", 10.5f),
                Width = fieldWidth,
                Location = new Point(12, y + 20),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            pnlForm.Controls.Add(dtpGirisTarihi);
            y += 56;

            pnlForm.Controls.Add(MakeLabel("Çıkış Tarihi (Taburcu olduysa işaretle)", 12, y));
            dtpCikisTarihi = new DateTimePicker
            {
                Font = new Font("Segoe UI", 10.5f),
                Width = fieldWidth,
                Location = new Point(12, y + 20),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today,
                ShowCheckBox = true,
                Checked = false
            };
            pnlForm.Controls.Add(dtpCikisTarihi);
            y += 62;

            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 162, 38);
            btnKaydet.Location = new Point(12, y);
            btnKaydet.Click += BtnKaydet_Click;

            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 103, 38);
            btnSil.Location = new Point(184, y);
            btnSil.Click += BtnSil_Click;

            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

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

            // Dock sırası kritik: Fill en önce, Top ve Right paneller sonra eklenir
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
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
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
                if (ThemeColors.KoyuMod)
                {
                    row.DefaultCellStyle.BackColor = dolu ? Color.FromArgb(78, 28, 34) : Color.FromArgb(20, 62, 48);
                    row.DefaultCellStyle.ForeColor = ThemeColors.TextLight;
                }
                else
                {
                    row.DefaultCellStyle.BackColor = dolu ? Color.FromArgb(255, 230, 230) : Color.FromArgb(230, 255, 230);
                    row.DefaultCellStyle.ForeColor = ThemeColors.TextDark;
                }
            }
        }

        private void YataklariDoldur()
        {
            cmbYatak.Items.Clear();
            if (cmbOda.SelectedIndex == -1) return;

            string odaNo = cmbOda.Text.Substring(0, cmbOda.Text.IndexOf(" - ", StringComparison.Ordinal)).Trim();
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
                txtHastaTc.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(adSoyad) || !adSoyad.All(c => char.IsLetter(c) || char.IsWhiteSpace(c)))
            {
                MessageBox.Show("Hasta Ad Soyad boş olamaz ve sadece harflerden oluşmalıdır.", "Geçersiz Ad Soyad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaAdSoyad.Focus();
                return;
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

            object? hastaObj = DbHelper.TekDegerAl(
                "SELECT h.hasta_id FROM hastalar h JOIN kisiler k ON h.hasta_id = k.kisi_id WHERE k.tc_kimlik = @tc;",
                new NpgsqlParameter("@tc", tc));
            if (hastaObj == null || hastaObj == DBNull.Value)
            {
                MessageBox.Show("Bu TC kimlik numarasına ait kayıtlı hasta bulunamadı! Önce Hasta Kabul Kayıt ekranından hasta kaydı oluşturun.", "Hasta Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int hastaId = Convert.ToInt32(hastaObj);

            // Aynı hastanın çıkış tarihi girilmemiş aktif başka bir yatışı varsa engelle
            string aktifKontrolSql = seciliYatisId == -1
                ? "SELECT COUNT(*) FROM yatis_kayitlari WHERE hasta_id = @hId AND cikis_tarihi IS NULL;"
                : "SELECT COUNT(*) FROM yatis_kayitlari WHERE hasta_id = @hId AND cikis_tarihi IS NULL AND yatis_id <> @yatisId;";

            var aktifParametreler = seciliYatisId == -1
                ? new[] { new NpgsqlParameter("@hId", hastaId) }
                : new[] { new NpgsqlParameter("@hId", hastaId), new NpgsqlParameter("@yatisId", seciliYatisId) };

            object? aktifSayiObj = DbHelper.TekDegerAl(aktifKontrolSql, aktifParametreler);
            int aktifSayi = (aktifSayiObj == null || aktifSayiObj == DBNull.Value) ? 0 : Convert.ToInt32(aktifSayiObj);
            if (aktifYatis && aktifSayi > 0)
            {
                MessageBox.Show("Bu hastanın zaten aktif (taburcu edilmemiş) bir yatış kaydı bulunuyor.", "Aktif Yatış Mevcut", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            object? doktorObj = DbHelper.TekDegerAl(
                "SELECT d.doktor_id FROM doktorlar d JOIN kisiler k ON d.doktor_id = k.kisi_id WHERE (d.unvan || ' ' || k.ad || ' ' || k.soyad) = @ad;",
                new NpgsqlParameter("@ad", cmbDoktor.Text));
            if (doktorObj == null || doktorObj == DBNull.Value)
            {
                MessageBox.Show("Seçilen sorumlu doktor veritabanında bulunamadı!", "Doktor Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int doktorId = Convert.ToInt32(doktorObj);

            object cikisVal = dtpCikisTarihi.Checked ? dtpCikisTarihi.Value.Date : (object)DBNull.Value;

            try
            {
                if (seciliYatisId == -1)
                {
                    DbHelper.KomutCalistir(
                        @"INSERT INTO yatis_kayitlari (hasta_id, yatak_id, sorumlu_doktor_id, giris_tarihi, cikis_tarihi)
                          VALUES (@hId, @yId, @dId, @giris, @cikis);",
                        new NpgsqlParameter("@hId", hastaId),
                        new NpgsqlParameter("@yId", secilenYatakId),
                        new NpgsqlParameter("@dId", doktorId),
                        new NpgsqlParameter("@giris", dtpGirisTarihi.Value.Date),
                        new NpgsqlParameter("@cikis", cikisVal));
                }
                else
                {
                    DbHelper.KomutCalistir(
                        @"UPDATE yatis_kayitlari
                          SET hasta_id = @hId, yatak_id = @yId, sorumlu_doktor_id = @dId,
                              giris_tarihi = @giris, cikis_tarihi = @cikis
                          WHERE yatis_id = @id;",
                        new NpgsqlParameter("@hId", hastaId),
                        new NpgsqlParameter("@yId", secilenYatakId),
                        new NpgsqlParameter("@dId", doktorId),
                        new NpgsqlParameter("@giris", dtpGirisTarihi.Value.Date),
                        new NpgsqlParameter("@cikis", cikisVal),
                        new NpgsqlParameter("@id", seciliYatisId));

                    if (eskiYatakId != -1 && eskiYatakId != secilenYatakId)
                        YatakDolulukSenkronizeEt(eskiYatakId);
                }

                YatakDolulukSenkronizeEt(secilenYatakId);

                VerileriYukle();
                FormuTemizle();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Veritabanı hatası: " + ex.MessageText, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            if (seciliYatisId == -1) return;
            if (MessageBox.Show("Seçili yatış kaydı silinecek. Onaylıyor musunuz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                DbHelper.KomutCalistir(
                    "DELETE FROM yatis_kayitlari WHERE yatis_id = @id;",
                    new NpgsqlParameter("@id", seciliYatisId));

                if (eskiYatakId != -1)
                    YatakDolulukSenkronizeEt(eskiYatakId);

                VerileriYukle();
                FormuTemizle();
            }
            catch (PostgresException ex) when (ex.SqlState == "23503")
            {
                MessageBox.Show("Bu yatış kaydına bağlı fatura veya işlem bulunduğu için silinemez!",
                    "İlişkili Kayıt Koruması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (PostgresException ex)
            {
                MessageBox.Show("Veritabanı hatası: " + ex.MessageText, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Yatağın gerçekten aktif (cikis_tarihi IS NULL) bir hastası olup olmadığını kontrol ederek dolu_mu değerini günceller
        private static void YatakDolulukSenkronizeEt(int yatakId)
        {
            DbHelper.KomutCalistir(@"
                UPDATE yataklar y
                SET dolu_mu = EXISTS (
                    SELECT 1 FROM yatis_kayitlari yk
                    WHERE yk.yatak_id = y.yatak_id AND yk.cikis_tarihi IS NULL
                )
                WHERE y.yatak_id = @yId;",
                new NpgsqlParameter("@yId", yatakId));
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
        private static void TemizleHarfGirdisi(TextBox txt)
        {
            string temiz = new string(txt.Text.Where(char.IsDigit).ToArray());
            if (txt.Text != temiz)
            {
                int pos = txt.SelectionStart;
                txt.Text = temiz;
                txt.SelectionStart = Math.Min(pos, txt.Text.Length);
            }
        }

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

        private TextBox AddFormField(Panel parent, string label, int width, ref int y)
        {
            parent.Controls.Add(MakeLabel(label, 12, y));
            var txt = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = width, Location = new Point(12, y + 20) };
            parent.Controls.Add(txt);
            y += 56;
            return txt;
        }

        private ComboBox AddComboField(Panel parent, string label, string[] items, int width, ref int y)
        {
            parent.Controls.Add(MakeLabel(label, 12, y));
            var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = width, Location = new Point(12, y + 20), DropDownStyle = ComboBoxStyle.DropDownList };
            cmb.Items.AddRange(items);
            parent.Controls.Add(cmb);
            y += 56;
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