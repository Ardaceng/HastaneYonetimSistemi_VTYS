using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    public class UcHastaKabul : UserControl
    {
        private DataTable dtHastalar;
        private DataGridView dgvHastalar;
        private TextBox txtAra, txtTc, txtAd, txtSoyad, txtTelefon;
        private ComboBox cmbCinsiyet, cmbKanGrubu, cmbSigorta;
        private DateTimePicker dtpDogumTarihi;
        private int seciliId = -1;

        public UcHastaKabul()
        {
            this.BackColor = ThemeColors.ContentBg;
            InitDummyData();
            BuildUI();
            dgvHastalar.DataSource = dtHastalar;

            // Sütunlar sıkışmasın: ID gizli, genişlikler içeriğe göre, son sütun kalan boşluğu doldurur
            dgvHastalar.Columns["ID"].Visible = false;
            dgvHastalar.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvHastalar.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgvHastalar.Columns["Cep Telefonu"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            foreach (DataGridViewColumn c in dgvHastalar.Columns)
                c.MinimumWidth = 70;
        }

        // =========================================================================
        // 1. GEÇİCİ VERİLER (İLERİDE SQL SELECT SORGUSU BURAYA YAZILACAK)
        // =========================================================================
        private void InitDummyData()
        {
            // TODO [SQL - SELECT]: Kalıtım (kisiler + hastalar) birleştirilerek hasta listesini çekmek için:
            // SELECT k.kisi_id, k.tc_kimlik, k.ad, k.soyad, k.dogum_tarihi, k.cinsiyet,
            //        h.kan_grubu, h.sigorta_turu, k.telefon
            // FROM hastalar h
            // JOIN kisiler k ON h.hasta_id = k.kisi_id
            // ORDER BY k.kisi_id;

            dtHastalar = new DataTable();
            dtHastalar.Columns.Add("ID", typeof(int));
            dtHastalar.Columns.Add("TC Kimlik", typeof(string));
            dtHastalar.Columns.Add("Ad", typeof(string));
            dtHastalar.Columns.Add("Soyad", typeof(string));
            dtHastalar.Columns.Add("Doğum Tarihi", typeof(string));
            dtHastalar.Columns.Add("Cinsiyet", typeof(string));
            dtHastalar.Columns.Add("Kan Grubu", typeof(string));
            dtHastalar.Columns.Add("Sigorta", typeof(string));
            dtHastalar.Columns.Add("Cep Telefonu", typeof(string));

            // Telefonlar başında 0 olmadan 10 hane olacak şekilde
            dtHastalar.Rows.Add(1, "12907520331", "Ahmet", "Yılmaz", "1990-05-14", "Erkek", "A Rh+", "SGK", "5321112233");
            dtHastalar.Rows.Add(2, "24567891234", "Zeynep", "Kaya", "1995-08-22", "Kadın", "0 Rh+", "Özel Sigorta", "5424445566");
            dtHastalar.Rows.Add(3, "35678901235", "Mehmet", "Demir", "1985-11-03", "Erkek", "B Rh-", "SGK", "5557778899");
            dtHastalar.Rows.Add(4, "41234567890", "Ayşe", "Çelik", "1992-03-19", "Kadın", "AB Rh+", "SGK", "5332223344");
            dtHastalar.Rows.Add(5, "52345678901", "Emre", "Arslan", "1988-07-08", "Erkek", "A Rh-", "Ücretli", "5443334455");
            dtHastalar.Rows.Add(6, "63456789012", "Fatma", "Yıldız", "1979-12-27", "Kadın", "0 Rh-", "SGK", "5056667788");
            dtHastalar.Rows.Add(7, "74567890123", "Caner", "Koç", "2000-01-15", "Erkek", "B Rh+", "Özel Sigorta", "5308889900");
            dtHastalar.Rows.Add(8, "85678901234", "Elif", "Aydın", "1998-09-30", "Kadın", "A Rh+", "SGK", "5419990011");
        }

        // =========================================================================
        // 2. EKRAN TASARIMI
        // =========================================================================
        private void BuildUI()
        {
            // ÜST BAŞLIK ALANI
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            var lblTitle = new Label
            {
                Text = "HASTA KABUL VE KAYIT İŞLEMLERİ",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            };

            var btnYeni = CreateActionButton("Yeni Hasta Ekle", ThemeColors.DarkButton, 150, 38);
            btnYeni.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnYeni.Location = new Point(pnlHeader.Width - 155, 8);
            btnYeni.Click += (s, e) => FormuTemizle();

            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnYeni });

            // ARAMA ÇUBUĞU
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            var lblAra = new Label { Text = "TC Kimlik No Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) };
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(125, 11), MaxLength = 11 };
            txtAra.KeyPress += SadeceRakam_KeyPress;

            var btnSorgula = CreateActionButton("Sorgula", ThemeColors.DarkButton, 100, 30);
            btnSorgula.Location = new Point(355, 10);
            btnSorgula.Click += BtnSorgula_Click;

            pnlSearch.Controls.AddRange(new Control[] { lblAra, txtAra, btnSorgula });

            // SAĞ FORM PANELİ
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, Padding = new Padding(20, 0, 0, 0) };
            int y = 0;

            txtTc = AddFormField(pnlForm, "TC Kimlik No (11 Hane)", ref y);
            txtTc.MaxLength = 11;
            txtTc.KeyPress += SadeceRakam_KeyPress;

            txtAd = AddFormField(pnlForm, "Ad", ref y);
            txtAd.KeyPress += SadeceHarf_KeyPress;

            txtSoyad = AddFormField(pnlForm, "Soyad", ref y);
            txtSoyad.KeyPress += SadeceHarf_KeyPress;

            // Doğum Tarihi (kisiler.dogum_tarihi)
            var lblDogum = new Label { Text = "Doğum Tarihi", Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) };
            dtpDogumTarihi = new DateTimePicker
            {
                Font = new Font("Segoe UI", 10.5f),
                Width = 280,
                Location = new Point(20, y + 20),
                Format = DateTimePickerFormat.Short,
                Value = new DateTime(1995, 1, 1)
            };
            pnlForm.Controls.AddRange(new Control[] { lblDogum, dtpDogumTarihi });
            y += 52;

            // Cinsiyet (kisiler.cinsiyet)
            cmbCinsiyet = AddComboField(pnlForm, "Cinsiyet", new[] { "Erkek", "Kadın" }, ref y);

            txtTelefon = AddFormField(pnlForm, "Cep Telefonu (Başında 0 olmadan, 10 hane)", ref y);
            txtTelefon.MaxLength = 10;
            txtTelefon.KeyPress += Telefon_KeyPress;

            cmbKanGrubu = AddComboField(pnlForm, "Kan Grubu", new[] { "A Rh+", "A Rh-", "B Rh+", "B Rh-", "AB Rh+", "AB Rh-", "0 Rh+", "0 Rh-" }, ref y);
            cmbSigorta = AddComboField(pnlForm, "Sigorta Türü", new[] { "SGK", "Özel Sigorta", "Ücretli" }, ref y);

            var btnKaydet = CreateActionButton("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 40);
            btnKaydet.Location = new Point(20, y + 8);
            btnKaydet.Click += BtnKaydet_Click;

            var btnSil = CreateActionButton("Sil", ThemeColors.DeleteRed, 110, 40);
            btnSil.Location = new Point(190, y + 8);
            btnSil.Click += BtnSil_Click;

            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // ORTA TABLO (DATAGRIDVIEW)
            dgvHastalar = new DataGridView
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
            dgvHastalar.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SidebarBg;
            dgvHastalar.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvHastalar.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgvHastalar.ColumnHeadersHeight = 36;
            dgvHastalar.CellClick += DgvHastalar_CellClick;

            this.Controls.Add(dgvHastalar);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

        // --- ANLIK KLAVYE KISITLAMALARI ---

        private void SadeceRakam_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        }

        private void SadeceHarf_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Sadece harf, boşluk (çift isimler için) ve silme/kontrol tuşlarına izin ver
            if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && !char.IsWhiteSpace(e.KeyChar))
                e.Handled = true;
        }

        private void Telefon_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Rakam değilse engelle
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                return;
            }

            // İlk karakter olarak 0 girilmesini engelle
            var txt = (TextBox)sender;
            if (txt.SelectionStart == 0 && e.KeyChar == '0')
                e.Handled = true;
        }

        // --- FORM YARDIMCI METOTLARI ---

        private TextBox AddFormField(Panel parent, string label, ref int y)
        {
            var lbl = new Label { Text = label, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) };
            var txt = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 280, Location = new Point(20, y + 20) };
            parent.Controls.AddRange(new Control[] { lbl, txt });
            y += 52;
            return txt;
        }

        private ComboBox AddComboField(Panel parent, string label, string[] items, ref int y)
        {
            var lbl = new Label { Text = label, Font = new Font("Segoe UI", 9.5f), ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) };
            var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 280, Location = new Point(20, y + 20), DropDownStyle = ComboBoxStyle.DropDownList };
            cmb.Items.AddRange(items);
            parent.Controls.AddRange(new Control[] { lbl, cmb });
            y += 52;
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

        // --- İŞLEM METOTLARI ---

        private void DgvHastalar_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvHastalar.Rows[e.RowIndex];
            seciliId = Convert.ToInt32(row.Cells["ID"].Value);
            txtTc.Text = row.Cells["TC Kimlik"].Value.ToString();
            txtAd.Text = row.Cells["Ad"].Value.ToString();
            txtSoyad.Text = row.Cells["Soyad"].Value.ToString();

            if (DateTime.TryParse(row.Cells["Doğum Tarihi"].Value.ToString(), out DateTime dt))
                dtpDogumTarihi.Value = dt;

            cmbCinsiyet.Text = row.Cells["Cinsiyet"].Value.ToString();
            cmbKanGrubu.Text = row.Cells["Kan Grubu"].Value.ToString();
            cmbSigorta.Text = row.Cells["Sigorta"].Value.ToString();
            txtTelefon.Text = row.Cells["Cep Telefonu"].Value.ToString();
        }

        private void BtnSorgula_Click(object sender, EventArgs e)
        {
            string filtre = txtAra.Text.Trim();

            // TODO [SQL - SELECT WHERE]: TC Kimlik numarasına göre hasta aramak için:
            // SELECT ... FROM hastalar h JOIN kisiler k ON h.hasta_id = k.kisi_id
            // WHERE k.tc_kimlik LIKE @filtre;

            dtHastalar.DefaultView.RowFilter = string.IsNullOrEmpty(filtre) ? "" : $"[TC Kimlik] LIKE '%{filtre}%'";
        }

        private void BtnKaydet_Click(object sender, EventArgs e)
        {
            string tc = txtTc.Text.Trim();
            string ad = txtAd.Text.Trim();
            string soyad = txtSoyad.Text.Trim();
            string dogumTarihi = dtpDogumTarihi.Value.ToString("yyyy-MM-dd");
            string cinsiyet = cmbCinsiyet.Text;
            string tel = txtTelefon.Text.Trim();

            // 1. TC Kimlik Kontrolü
            if (tc.Length != 11 || !tc.All(char.IsDigit))
            {
                MessageBox.Show("TC Kimlik Numarası tam olarak 11 haneli ve sadece rakamlardan oluşmalıdır.", "Geçersiz TC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTc.Focus();
                return;
            }

            // 2. Ad ve Soyad Kontrolü
            if (string.IsNullOrWhiteSpace(ad) || !ad.All(c => char.IsLetter(c) || char.IsWhiteSpace(c)))
            {
                MessageBox.Show("Ad alanı boş olamaz ve sadece harflerden oluşmalıdır.", "Geçersiz Ad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAd.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(soyad) || !soyad.All(c => char.IsLetter(c) || char.IsWhiteSpace(c)))
            {
                MessageBox.Show("Soyad alanı boş olamaz ve sadece harflerden oluşmalıdır.", "Geçersiz Soyad", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSoyad.Focus();
                return;
            }

            // 3. Cinsiyet, Kan Grubu ve Sigorta Seçim Kontrolü
            if (cmbCinsiyet.SelectedIndex == -1 || cmbKanGrubu.SelectedIndex == -1 || cmbSigorta.SelectedIndex == -1)
            {
                MessageBox.Show("Lütfen Cinsiyet, Kan Grubu ve Sigorta Türü seçimlerini yapınız.", "Eksik Seçim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 4. Telefon Kontrolü (Başında 0 olmadan 10 hane)/
            if (tel.Length != 10 || !tel.All(char.IsDigit) || tel.StartsWith("0"))
            {
                MessageBox.Show("Telefon numarası başında 0 olmadan tam olarak 10 hane olmalıdır (Örn: 5321112233).", "Geçersiz Telefon", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTelefon.Focus();
                return;
            }

            if (seciliId == -1)
            {
                // --- YENİ HASTA EKLEME (KALITIM: ÖNCE kisiler, SONRA hastalar) ---
                // TODO [SQL - INSERT]:
                // 1) INSERT INTO kisiler (tc_kimlik, ad, soyad, dogum_tarihi, cinsiyet, telefon)
                //    VALUES (@tc, @ad, @soyad, @dogumTarihi, @cinsiyet, @tel) RETURNING kisi_id;
                // 2) INSERT INTO hastalar (hasta_id, kan_grubu, sigorta_turu)
                //    VALUES (@yeniKisiId, @kanGrubu, @sigortaTuru);

                int yeniId = dtHastalar.Rows.Count > 0 ? Convert.ToInt32(dtHastalar.Compute("MAX(ID)", "")) + 1 : 1;
                dtHastalar.Rows.Add(yeniId, tc, ad, soyad, dogumTarihi, cinsiyet, cmbKanGrubu.Text, cmbSigorta.Text, tel);
            }
            else
            {
                // --- MEVCUT HASTAYI GÜNCELLEME ---
                // TODO [SQL - UPDATE]:
                // 1) UPDATE kisiler SET tc_kimlik=@tc, ad=@ad, soyad=@soyad, dogum_tarihi=@dogumTarihi, cinsiyet=@cinsiyet, telefon=@tel
                //    WHERE kisi_id = @seciliId;
                // 2) UPDATE hastalar SET kan_grubu=@kanGrubu, sigorta_turu=@sigortaTuru
                //    WHERE hasta_id = @seciliId;

                foreach (DataRow row in dtHastalar.Rows)
                {
                    if ((int)row["ID"] == seciliId)
                    {
                        row["TC Kimlik"] = tc;
                        row["Ad"] = ad;
                        row["Soyad"] = soyad;
                        row["Doğum Tarihi"] = dogumTarihi;
                        row["Cinsiyet"] = cinsiyet;
                        row["Kan Grubu"] = cmbKanGrubu.Text;
                        row["Sigorta"] = cmbSigorta.Text;
                        row["Cep Telefonu"] = tel;
                        break;
                    }
                }
            }
            FormuTemizle();
        }

        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (seciliId == -1) return;

            // TODO [SQL - DELETE]: Kalıtım ilişkisi nedeniyle önce alt tablodan (hastalar), sonra üst tablodan (kisiler) silinir:
            // DELETE FROM hastalar WHERE hasta_id = @seciliId;
            // DELETE FROM kisiler WHERE kisi_id = @seciliId;

            foreach (DataRow row in dtHastalar.Rows)
            {
                if ((int)row["ID"] == seciliId)
                {
                    dtHastalar.Rows.Remove(row);
                    break;
                }
            }
            FormuTemizle();
        }

        private void FormuTemizle()
        {
            seciliId = -1;
            txtTc.Clear(); txtAd.Clear(); txtSoyad.Clear(); txtTelefon.Clear();
            dtpDogumTarihi.Value = new DateTime(1995, 1, 1);
            cmbCinsiyet.SelectedIndex = -1;
            cmbKanGrubu.SelectedIndex = -1; cmbSigorta.SelectedIndex = -1;
            dgvHastalar.ClearSelection();
        }
    }
}
