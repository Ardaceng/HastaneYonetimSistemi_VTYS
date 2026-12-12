using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;
using Npgsql;

namespace HastaneYonetimSistemi.Modules
{
    public class UcRandevu : UserControl, ISekmeYenilenebilir
    {
        private DataTable dtRandevular;
        private DataGridView dgvRandevular;
        private TextBox txtAra, txtHastaTc, txtHastaAdSoyad;
        private ComboBox cmbPoliklinik, cmbDoktor, cmbSaat, cmbDurum;
        private DateTimePicker dtpTarih;
        private int seciliId = -1;
        private static readonly string[] TumSaatler = { "09:00", "09:30", "10:00", "10:30", "11:00", "11:30", "13:30", "14:00", "14:30", "15:00", "15:30", "16:00" };

        public UcRandevu()
        {
            this.BackColor = ThemeColors.ContentBg;
            BuildUI();
            ComboBoxlariYukle();
            RandevulariYukle();

            // Sütunlar sıkışmasın: ID gizli, genişlikler içeriğe göre, son sütun kalan boşluğu doldurur
            dgvRandevular.Columns["ID"].Visible = false;
            dgvRandevular.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvRandevular.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgvRandevular.Columns["Durum"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            foreach (DataGridViewColumn c in dgvRandevular.Columns)
                c.MinimumWidth = 70;
        }

        // Poliklinikler veya Doktorlar sekmesinden buraya geri dönüldüğünde yeni eklenenleri anında yükler
        public void SekmeSecildi()
        {
            ComboBoxlariYukle();
            RandevulariYukle();
        }

        private void ComboBoxlariYukle()
        {
            string eskiPol = cmbPoliklinik.Text;
            string eskiDok = cmbDoktor.Text;

            cmbPoliklinik.Items.Clear();
            cmbPoliklinik.Items.AddRange(Tanimlar.AktifPoliklinikleriGetir());
            int pIdx = cmbPoliklinik.FindStringExact(eskiPol);
            if (pIdx >= 0)
            {
                cmbPoliklinik.SelectedIndex = pIdx;
                int dIdx = cmbDoktor.FindStringExact(eskiDok);
                if (dIdx >= 0) cmbDoktor.SelectedIndex = dIdx;
            }
            else
            {
                cmbDoktor.Items.Clear();
            }
        }

        // PostgreSQL Fonksiyonu #1: fn_poliklinik_doktorlari_getir(@pol)
        // Seçilen polikliniğe ait doktorları veritabanı fonksiyonundan çekip cmbDoktor'u doldurur.
        private void PoliklinikDoktorlariniYukle(string poliklinikAdi)
        {
            cmbDoktor.Items.Clear();
            cmbSaat.Items.Clear();
            if (string.IsNullOrWhiteSpace(poliklinikAdi)) return;

            var dtDok = DbHelper.SorguCalistir(
                "SELECT doktor_adi FROM fn_poliklinik_doktorlari_getir(@pol);",
                new NpgsqlParameter("@pol", poliklinikAdi));

            foreach (DataRow r in dtDok.Rows)
                cmbDoktor.Items.Add(r["doktor_adi"].ToString()!);

            if (cmbDoktor.Items.Count > 0)
                cmbDoktor.SelectedIndex = 0;
        }

        // PostgreSQL Fonksiyonu #2: fn_doktor_bos_saatleri_getir(@dId, @tarih, @haricId)
        // Seçilen doktorun seçili tarihte yalnızca BOŞ olduğu randevu saatlerini listeler.
        private void BosSaatleriYukle()
        {
            string eskiSaat = cmbSaat.Text;
            cmbSaat.Items.Clear();
            if (cmbDoktor.SelectedIndex < 0) return;

            object? dObj = DbHelper.TekDegerAl(
                "SELECT d.doktor_id FROM doktorlar d JOIN kisiler k ON d.doktor_id = k.kisi_id WHERE (d.unvan || ' ' || k.ad || ' ' || k.soyad) = @ad;",
                new NpgsqlParameter("@ad", cmbDoktor.Text));
            if (dObj == null || dObj == DBNull.Value) return;
            int doktorId = Convert.ToInt32(dObj);

            try
            {
                var dtSaat = DbHelper.SorguCalistir(
                    "SELECT saat FROM fn_doktor_bos_saatleri_getir(@dId, @tarih::date, @haricId);",
                    new NpgsqlParameter("@dId", doktorId),
                    new NpgsqlParameter("@tarih", dtpTarih.Value.Date),
                    new NpgsqlParameter("@haricId", seciliId));
                foreach (DataRow r in dtSaat.Rows)
                    cmbSaat.Items.Add(r["saat"].ToString()!);
            }
            catch
            {
                // Fonksiyon henüz çalıştırılmadıysa doğrudan dolu saatleri çıkararak listele
                var dtDolu = DbHelper.SorguCalistir(
                    @"SELECT TO_CHAR(randevu_saati, 'HH24:MI') AS saat FROM randevular
                      WHERE doktor_id = @dId AND randevu_tarihi = @tarih::date
                        AND durum <> 'İptal' AND randevu_id <> @haricId;",
                    new NpgsqlParameter("@dId", doktorId),
                    new NpgsqlParameter("@tarih", dtpTarih.Value.Date),
                    new NpgsqlParameter("@haricId", seciliId));
                var doluSet = dtDolu.Rows.Cast<DataRow>().Select(r => r["saat"].ToString()!).ToHashSet();
                foreach (var s in TumSaatler)
                    if (!doluSet.Contains(s)) cmbSaat.Items.Add(s);
            }

            int idx = cmbSaat.FindStringExact(eskiSaat);
            if (idx >= 0) cmbSaat.SelectedIndex = idx;
        }

        // =========================================================================
        // 1. VERİTABANINDAN RANDEVU VERİLERİNİ YÜKLEME
        // =========================================================================
       private void RandevulariYukle()
        {
            string sql = @"SELECT r.randevu_id AS ""ID"", k.tc_kimlik AS ""Hasta TC"",(k.ad || ' ' || k.soyad) AS ""Hasta Ad Soyad"",
                p.poliklinik_adi AS ""Poliklinik"", (d.unvan || ' ' || dk.ad ||' ' || dk.soyad) as ""Doktor"",
                r.randevu_tarihi AS ""Tarih"", TO_CHAR(r.randevu_saati, 'HH24:MI') as ""Saat"", r.durum AS ""Durum""
                FROM randevular r
                JOIN hastalar h ON r.hasta_id = h.hasta_id
                JOIN kisiler k ON h.hasta_id = k.kisi_id
                JOIN doktorlar d ON r.doktor_id = d.doktor_id
                JOIN kisiler dk ON d.doktor_id = dk.kisi_id
                JOIN poliklinikler p ON d.poliklinik_id = p.poliklinik_id
                ORDER BY r.randevu_tarihi DESC, r.randevu_saati;";

            dtRandevular = DbHelper.SorguCalistir(sql);
            dgvRandevular.DataSource = dtRandevular;
            dgvRandevular.Columns["ID"].Visible = false;

        }

        // =========================================================================
        // 2. EKRAN TASARIMI (UcHastaKabul İLE AYNI ŞABLON)
        // =========================================================================
        private void BuildUI()
        {
            // --- ÜST BAŞLIK ALANI ---
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label
            {
                Text = "RANDEVU İŞLEMLERİ",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };

            var btnYeni = CreateActionButton("Yeni Randevu", ThemeColors.DarkButton, 150, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 155, 8);
            btnYeni.Click += (s, e) => FormuTemizle();

            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // --- ARAMA ÇUBUĞU ---
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "Hasta TC Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(135, 11), MaxLength = 11 };
            txtAra.KeyPress += SadeceRakam_KeyPress;

            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(365, 10);
            btnSorgula.Click += BtnSorgula_Click;

            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula });

            // --- SAĞ FORM PANELİ ---
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, Padding = new Padding(20, 0, 0, 0) };
            int y = 0;

            txtHastaTc = AddFormField(pnlForm, "Hasta TC Kimlik No (11 Hane)", ref y);
            txtHastaTc.MaxLength = 11;
            txtHastaTc.KeyPress += SadeceRakam_KeyPress;
            txtHastaTc.TextChanged += (s, e) =>
            {
                if (txtHastaTc.Text.Length == 11)
                {
                    string? ad = DbHelper.HastaAdSoyadGetir(txtHastaTc.Text);
                    if (!string.IsNullOrEmpty(ad)) txtHastaAdSoyad.Text = ad;
                }
            };

            txtHastaAdSoyad = AddFormField(pnlForm, "Hasta Ad Soyad", ref y);
            txtHastaAdSoyad.KeyPress += SadeceHarf_KeyPress;

            // Poliklinik seçildiğinde sadece o polikliniğin doktorları, doktor/tarih seçilince sadece boş saatleri listelenir
            cmbPoliklinik = AddComboField(pnlForm, "Poliklinik", Array.Empty<string>(), ref y);
            cmbPoliklinik.SelectedIndexChanged += (s, e) => PoliklinikDoktorlariniYukle(cmbPoliklinik.Text);

            cmbDoktor = AddComboField(pnlForm, "Doktor", Array.Empty<string>(), ref y);
            cmbDoktor.SelectedIndexChanged += (s, e) => BosSaatleriYukle();

            // Randevu Tarihi Seçici
            var lblTarih = new Label { Text = "Randevu Tarihi", Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) };
            dtpTarih = new DateTimePicker
            {
                Font = new Font("Segoe UI", 10.5f),
                Width = 280,
                Location = new Point(20, y + 22),
                Format = DateTimePickerFormat.Short
            };
            dtpTarih.ValueChanged += (s, e) => BosSaatleriYukle();
            pnlForm.Controls.AddRange(new Control[] { lblTarih, dtpTarih });
            y += 56;

            // Randevu Saatleri (Doktor ve tarih seçimine göre sadece boş saatler dolar)
            cmbSaat = AddComboField(pnlForm, "Randevu Saati", Array.Empty<string>(), ref y);

            // Randevu Durumu: 'Tamamlandı' sadece muayene kaydedilince otomatik olur; burada yalnızca Bekliyor / İptal seçilir
            string[] durumlar = { "Bekliyor", "İptal" };
            cmbDurum = AddComboField(pnlForm, "Randevu Durumu", durumlar, ref y);
            cmbDurum.SelectedIndex = 0; // Varsayılan: Bekliyor

            // Kaydet ve Sil Butonları
            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 40);
            btnKaydet.Location = new Point(20, y + 10);
            btnKaydet.Click += BtnKaydet_Click;

            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 110, 40);
            btnSil.Location = new Point(190, y + 10);
            btnSil.Click += BtnSil_Click;

            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // --- ORTA TABLO (DATAGRIDVIEW) ---
            dgvRandevular = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f),
                RowTemplate = { Height = 32 }
            };
            dgvRandevular.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SidebarBg;
            dgvRandevular.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvRandevular.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgvRandevular.ColumnHeadersHeight = 36;
            dgvRandevular.CellClick += DgvRandevular_CellClick;

            this.Controls.Add(dgvRandevular);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        // =========================================================================
        // 3. KLAVYE KISITLAMALARI VE FORM YARDIMCI METOTLARI
        // =========================================================================
        private void SadeceRakam_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        private void SadeceHarf_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && !char.IsWhiteSpace(e.KeyChar))
                e.Handled = true;
        }

        private TextBox AddFormField(Panel parent, string label, ref int y)
        {
            var lbl = new Label { Text = label, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) };
            var txt = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 280, Location = new Point(20, y + 22) };
            parent.Controls.AddRange(new Control[] { lbl, txt });
            y += 56;
            return txt;
        }

        private ComboBox AddComboField(Panel parent, string label, string[] items, ref int y)
        {
            var lbl = new Label { Text = label, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) };
            var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 280, Location = new Point(20, y + 22), DropDownStyle = ComboBoxStyle.DropDownList };
            cmb.Items.AddRange(items);
            parent.Controls.AddRange(new Control[] { lbl, cmb });
            y += 56;
            return cmb;
        }

        private Button CreateActionButton(string text, Color bg, int w, int h)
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

        // =========================================================================
        // 5. İŞLEM METOTLARI (EKLEME, GÜNCELLEME, SİLME, ARAMA)
        // =========================================================================

        // Tablodan bir satıra tıklandığında sağdaki kutuları doldurur
        private void DgvRandevular_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvRandevular.Rows[e.RowIndex];

            seciliId = Convert.ToInt32(row.Cells["ID"].Value);
            txtHastaTc.Text = row.Cells["Hasta TC"].Value.ToString();
            txtHastaAdSoyad.Text = row.Cells["Hasta Ad Soyad"].Value.ToString();
            cmbPoliklinik.Text = row.Cells["Poliklinik"].Value.ToString();
            PoliklinikDoktorlariniYukle(cmbPoliklinik.Text);
            cmbDoktor.Text = row.Cells["Doktor"].Value.ToString();

            if (DateTime.TryParse(row.Cells["Tarih"].Value.ToString(), out DateTime parsedDate))
                dtpTarih.Value = parsedDate;

            BosSaatleriYukle();
            cmbSaat.Text = row.Cells["Saat"].Value.ToString();
            string durumVal = row.Cells["Durum"].Value?.ToString() ?? "Bekliyor";
            int dIdx = cmbDurum.FindStringExact(durumVal);
            cmbDurum.SelectedIndex = dIdx >= 0 ? dIdx : -1;
        }

        // TC Kimlik numarasına veya hasta adına göre randevu arama
        private void BtnSorgula_Click(object sender, EventArgs e)
        {
            string filtre = txtAra.Text.Trim().Replace("'", "''");
            dtRandevular.DefaultView.RowFilter = string.IsNullOrEmpty(filtre) ? "" : $"[Hasta TC] LIKE '%{filtre}%' OR [Hasta Ad Soyad] LIKE '%{filtre}%'";
        }

        // Yeni randevu kaydetme veya seçili randevuyu güncelleme
        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            string tc = txtHastaTc.Text.Trim();
            string adSoyad = txtHastaAdSoyad.Text.Trim();
            string tarih = dtpTarih.Value.ToString("yyyy-MM-dd");
            string saat = cmbSaat.Text;

            // 1. TC Kimlik Kontrolü
            if (tc.Length != 11 || !tc.All(char.IsDigit))
            {
                MessageBox.Show("Hasta TC Kimlik Numarası 11 haneli olmalıdır.", "Geçersiz TC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaTc.Focus();
                return;
            }

            // 2. Ad Soyad Kontrolü
            if (string.IsNullOrWhiteSpace(adSoyad))
            {
                MessageBox.Show("Lütfen Hasta Ad Soyad bilgisini giriniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHastaAdSoyad.Focus();
                return;
            }

            // 3. Poliklinik, Doktor ve Saat Seçim Kontrolü
            if (cmbPoliklinik.SelectedIndex == -1 || cmbDoktor.SelectedIndex == -1 || cmbSaat.SelectedIndex == -1 || cmbDurum.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Poliklinik, Doktor, Saat ve Durum seçimlerini eksiksiz yapınız.", "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 1) TC'den hasta_id bul (Kayıtlı değilse uyar!)
            object? hastaObj = DbHelper.TekDegerAl(
                "SELECT h.hasta_id FROM hastalar h JOIN kisiler k ON h.hasta_id = k.kisi_id WHERE k.tc_kimlik = @tc;",
                new NpgsqlParameter("@tc", tc));
            if (hastaObj == null)
            {
                MessageBox.Show("Bu TC ile kayıtlı hasta bulunamadı! Önce Hasta Kabul'den kaydedin.", "Hasta Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int hastaId = Convert.ToInt32(hastaObj);

            // 2) Doktor adından doktor_id bul
            object? doktorObj = DbHelper.TekDegerAl(
                "SELECT d.doktor_id FROM doktorlar d JOIN kisiler k ON d.doktor_id = k.kisi_id WHERE (d.unvan || ' ' || k.ad || ' ' || k.soyad) = @ad;",
                new NpgsqlParameter("@ad", cmbDoktor.Text));
            if (doktorObj == null)
            {
                MessageBox.Show("Seçilen doktor veritabanında bulunamadı! Lütfen Doktorlar sekmesinden kontrol edin.", "Doktor Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int doktorId = Convert.ToInt32(doktorObj);

            DateTime tarihVal = dtpTarih.Value.Date;
            TimeSpan saatVal = TimeSpan.Parse(saat); // PostgreSQL TIME sütunu için TimeSpan gönderilir!

            // 3) Veritabanında randevu çakışma kontrolü
            int cakisma = Convert.ToInt32(DbHelper.TekDegerAl(
                @"SELECT COUNT(*) FROM randevular
      WHERE doktor_id = @dId AND randevu_tarihi = @tarih AND randevu_saati = @saat
        AND durum <> 'İptal' AND randevu_id <> @id;",
                new NpgsqlParameter("@dId", doktorId),
                new NpgsqlParameter("@tarih", tarihVal),
                new NpgsqlParameter("@saat", saatVal),
                new NpgsqlParameter("@id", seciliId)));

            if (cakisma > 0)
            {
                MessageBox.Show("Seçilen doktorun bu tarih ve saatte zaten aktif bir randevusu var!", "Randevu Çakışması", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 4) Ekle veya Güncelle
            try
            {
                if (seciliId == -1)
                {
                    DbHelper.KomutCalistir(
                        @"INSERT INTO randevular (hasta_id, doktor_id, randevu_tarihi, randevu_saati, durum)
              VALUES (@hId, @dId, @tarih, @saat, @durum);",
                        new NpgsqlParameter("@hId", hastaId),
                        new NpgsqlParameter("@dId", doktorId),
                        new NpgsqlParameter("@tarih", tarihVal),
                        new NpgsqlParameter("@saat", saatVal),
                        new NpgsqlParameter("@durum", cmbDurum.Text));
                }
                else
                {
                    DbHelper.KomutCalistir(
                        @"UPDATE randevular
              SET hasta_id=@hId, doktor_id=@dId, randevu_tarihi=@tarih, randevu_saati=@saat, durum=@durum
              WHERE randevu_id=@id;",
                        new NpgsqlParameter("@hId", hastaId),
                        new NpgsqlParameter("@dId", doktorId),
                        new NpgsqlParameter("@tarih", tarihVal),
                        new NpgsqlParameter("@saat", saatVal),
                        new NpgsqlParameter("@durum", cmbDurum.Text),
                        new NpgsqlParameter("@id", seciliId));
                }

                RandevulariYukle();
                FormuTemizle();
            }
            catch (PostgresException ex)
            {
                MessageBox.Show($"Veritabanı hatası: {ex.MessageText}", "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Seçili randevuyu silme
        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (seciliId == -1)
            {
                MessageBox.Show("Lütfen silinecek randevuyu tablodan seçiniz.", "Seçim Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Seçili randevuyu silmek istediğinize emin misiniz?", "Randevu Sil",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                DbHelper.KomutCalistir("DELETE FROM randevular WHERE randevu_id = @id;",
                    new NpgsqlParameter("@id", seciliId));
                RandevulariYukle();
                FormuTemizle();
            }
            catch (PostgresException ex) when (ex.SqlState == "23503")
            {
                MessageBox.Show("Bu randevuya bağlı korunmalı kayıtlar bulunduğu için silinemez!",
                    "İlişkili Kayıt Koruması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Sağdaki formu sıfırlama
        private void FormuTemizle()
        {
            seciliId = -1;
            txtHastaTc.Clear();
            txtHastaAdSoyad.Clear();
            cmbPoliklinik.SelectedIndex = -1;
            cmbDoktor.SelectedIndex = -1;
            dtpTarih.Value = DateTime.Today;
            cmbSaat.SelectedIndex = -1;
            cmbDurum.SelectedIndex = 0; // "Bekliyor"
            dgvRandevular.ClearSelection();
        }
    }
}
