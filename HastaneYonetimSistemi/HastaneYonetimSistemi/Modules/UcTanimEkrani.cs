using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;
using Npgsql;

namespace HastaneYonetimSistemi.Modules
{
    // Formdaki bir alanın tarifi (etiket + türü + doğrulama kuralları)
    public class AlanTanimi
    {
        public string Ad = "";                      // Etiket ve tablo sütun adı
        public string[]? Secenekler;                // Sabit ComboBox seçenekleri
        public Func<string[]>? SecenekYukleyici;    // Veritabanından canlı ComboBox seçenekleri çeken fonksiyon
        public bool Tarih;                          // true ise DateTimePicker olur
        public bool Zorunlu = true;                 // Boş geçilemez mi?
        public bool SadeceRakam;                    // Sadece tam sayı rakam girilebilsin mi?
        public bool SadeceOndalik;                  // Rakam ve nokta/virgül (fiyat alanı için)
        public bool SadeceHarf;                     // Sadece harf ve boşluk girilebilsin mi?
        public int MaxUzunluk;                      // Maksimum karakter sınırı (ör: TC için 11)
        public int TamUzunluk;                      // Tam karakter zorunluluğu (ör: TC tam 11 hane)
    }

    // Tanım ekranları için ortak şablon — doğrudan canlı PostgreSQL ile çalışır.
    public class UcTanimEkrani : UserControl, ISekmeYenilenebilir
    {
        private readonly string baslik;
        private readonly AlanTanimi[] alanlar;
        private readonly Func<DataTable> dbYukle;
        private readonly Action<string[]> dbEkle;
        private readonly Action<int, string[]> dbGuncelle;
        private readonly Action<int> dbSil;

        private DataTable dt = new DataTable();
        private DataGridView dgv = null!;
        private TextBox txtAra = null!;
        private readonly List<Control> girdiler = new List<Control>();
        private int seciliId = -1;

        public UcTanimEkrani(string baslik, AlanTanimi[] alanlar,
            Func<DataTable> dbYukle,
            Action<string[]> dbEkle,
            Action<int, string[]> dbGuncelle,
            Action<int> dbSil)
        {
            this.baslik = baslik;
            this.alanlar = alanlar;
            this.dbYukle = dbYukle;
            this.dbEkle = dbEkle;
            this.dbGuncelle = dbGuncelle;
            this.dbSil = dbSil;
            this.BackColor = ThemeColors.ContentBg;

            BuildUI();
            VerileriYenile();
        }

        // Kullanıcı bu sekmeye her geçtiğinde dinamik ComboBox listelerini ve tabloyu PostgreSQL'den tazeler
        public void SekmeSecildi()
        {
            ComboBoxSecenekleriniYenile();
            VerileriYenile();
        }

        private void ComboBoxSecenekleriniYenile()
        {
            for (int i = 0; i < alanlar.Length; i++)
            {
                if (alanlar[i].SecenekYukleyici != null && girdiler[i] is ComboBox cmb)
                {
                    string eskiSecim = cmb.Text;
                    cmb.Items.Clear();
                    cmb.Items.AddRange(alanlar[i].SecenekYukleyici!());
                    int idx = cmb.FindStringExact(eskiSecim);
                    if (idx >= 0) cmb.SelectedIndex = idx;
                }
            }
        }

        private void VerileriYenile()
        {
            dt = dbYukle();
            dgv.DataSource = dt;
            if (dgv.Columns.Contains("ID")) dgv.Columns["ID"].Visible = false;
        }

        private void BuildUI()
        {
            // Başlık
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            pnlHeader.Controls.Add(new Label
            {
                Text = baslik,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark,
                AutoSize = true,
                Location = new Point(0, 10)
            });

            // Arama
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            pnlSearch.Controls.Add(new Label { Text = "Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) });
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(40, 11) };
            var btnAra = Btn("Sorgula", ThemeColors.DarkButton, 100, 30); btnAra.Location = new Point(270, 10);
            btnAra.Click += (s, e) => Ara();
            var btnYeni = Btn("Yeni / Temizle", ThemeColors.MenuHoverBg, 135, 30); btnYeni.Location = new Point(380, 10);
            btnYeni.Click += (s, e) => { txtAra.Clear(); dt.DefaultView.RowFilter = ""; FormuTemizle(); };
            pnlSearch.Controls.AddRange(new Control[] { txtAra, btnAra, btnYeni });

            // Sağ form
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, AutoScroll = true };
            int y = 0;
            foreach (var a in alanlar)
            {
                pnlForm.Controls.Add(new Label
                {
                    Text = a.Ad + (a.Zorunlu ? " *" : ""),
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = ThemeColors.TextDark,
                    AutoSize = true,
                    Location = new Point(20, y)
                });
                Control c;
                if (a.Secenekler != null || a.SecenekYukleyici != null)
                {
                    var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), DropDownStyle = ComboBoxStyle.DropDownList };
                    cmb.Items.AddRange(a.SecenekYukleyici != null ? a.SecenekYukleyici() : a.Secenekler!);
                    c = cmb;
                }
                else if (a.Tarih)
                {
                    c = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), Format = DateTimePickerFormat.Short };
                }
                else
                {
                    var t = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20) };
                    if (a.MaxUzunluk > 0) t.MaxLength = a.MaxUzunluk;
                    if (a.SadeceRakam)
                        t.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
                    if (a.SadeceOndalik)
                        t.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != '.' && e.KeyChar != ',') e.Handled = true; };
                    if (a.SadeceHarf)
                        t.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && !char.IsWhiteSpace(e.KeyChar)) e.Handled = true; };
                    c = t;
                }
                pnlForm.Controls.Add(c);
                girdiler.Add(c);
                y += 52;
            }
            var btnKaydet = Btn("Kaydet / Güncelle", ThemeColors.SaveGreen, 160, 40); btnKaydet.Location = new Point(20, y + 8);
            btnKaydet.Click += BtnKaydet_Click;
            var btnSil = Btn("Sil", ThemeColors.DeleteRed, 100, 40); btnSil.Location = new Point(190, y + 8);
            btnSil.Click += BtnSil_Click;
            pnlForm.Controls.AddRange(new Control[] { btnKaydet, btnSil });

            // Tablo
            dgv = new DataGridView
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
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgv.DataBindingComplete += (s, e) =>
            {
                if (dgv.Columns.Contains("ID")) dgv.Columns["ID"].Visible = false;
                for (int i = dgv.Columns.Count - 1; i >= 0; i--)
                    if (dgv.Columns[i].Visible) { dgv.Columns[i].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; break; }
            };
            dgv.ColumnAdded += (s, e) => { if (e.Column.Name == "ID") e.Column.Visible = false; };
            dgv.CellClick += Dgv_CellClick;

            this.Controls.Add(dgv);
            this.Controls.Add(pnlForm);
            this.Controls.Add(pnlSearch);
            this.Controls.Add(pnlHeader);
        }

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

        private string Oku(int i) => girdiler[i] switch
        {
            DateTimePicker d => d.Value.ToString("yyyy-MM-dd"),
            _ => girdiler[i].Text.Trim()
        };

        private void Yaz(int i, string deger)
        {
            if (girdiler[i] is DateTimePicker d)
            {
                if (DateTime.TryParse(deger, out var t)) d.Value = t;
            }
            else if (girdiler[i] is ComboBox cmb)
            {
                int idx = cmb.FindStringExact(deger);
                cmb.SelectedIndex = idx;
            }
            else
            {
                girdiler[i].Text = deger;
            }
        }

        private void Dgv_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgv.Rows[e.RowIndex];
            seciliId = Convert.ToInt32(row.Cells["ID"].Value);
            for (int i = 0; i < alanlar.Length; i++)
                Yaz(i, row.Cells[alanlar[i].Ad].Value?.ToString() ?? "");
        }

        private void Ara()
        {
            string f = txtAra.Text.Trim().Replace("'", "''");
            if (f == "") { dt.DefaultView.RowFilter = ""; return; }
            var parcalar = new List<string>();
            foreach (var a in alanlar)
                parcalar.Add($"CONVERT([{a.Ad}], 'System.String') LIKE '%{f}%'");
            dt.DefaultView.RowFilter = string.Join(" OR ", parcalar);
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            var degerler = new string[alanlar.Length];
            for (int i = 0; i < alanlar.Length; i++)
            {
                degerler[i] = Oku(i);
                var a = alanlar[i];

                if (a.Zorunlu && string.IsNullOrWhiteSpace(degerler[i]))
                {
                    MessageBox.Show($"'{a.Ad}' alanı boş bırakılamaz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    girdiler[i].Focus(); return;
                }
                if (a.TamUzunluk > 0 && degerler[i].Length != a.TamUzunluk)
                {
                    MessageBox.Show($"'{a.Ad}' alanı tam olarak {a.TamUzunluk} haneli olmalıdır.", "Geçersiz Uzunluk", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    girdiler[i].Focus(); return;
                }
                if (a.SadeceRakam && !string.IsNullOrEmpty(degerler[i]) && !degerler[i].All(char.IsDigit))
                {
                    MessageBox.Show($"'{a.Ad}' alanı sadece rakamlardan oluşmalıdır.", "Geçersiz Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    girdiler[i].Focus(); return;
                }
                if (a.SadeceHarf && !string.IsNullOrEmpty(degerler[i]) && !degerler[i].All(ch => char.IsLetter(ch) || char.IsWhiteSpace(ch)))
                {
                    MessageBox.Show($"'{a.Ad}' alanı sadece harflerden oluşmalıdır.", "Geçersiz Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    girdiler[i].Focus(); return;
                }
            }

            try
            {
                if (seciliId == -1) dbEkle(degerler);
                else dbGuncelle(seciliId, degerler);

                VerileriYenile();
                FormuTemizle();
            }
            catch (PostgresException ex) when (ex.SqlState == "23505")
            {
                string hangiAlan = ex.ConstraintName switch
                {
                    "kisiler_tc_kimlik_key" => "TC Kimlik Numarası",
                    "personeller_sicil_no_key" => "Sicil Numarası",
                    "doktorlar_diploma_no_key" => "Diploma Numarası",
                    "poliklinikler_poliklinik_adi_key" => "Poliklinik Adı",
                    "ilaclar_barkod_key" => "İlaç Barkodu",
                    "odalar_oda_numarasi_key" => "Oda Numarası",
                    _ => "kayıt bilgisi (TC Kimlik, Sicil No, Diploma No, Barkod veya Ad)"
                };
                MessageBox.Show($"Girilen {hangiAlan} sistemde zaten mevcut! Lütfen kontrol ediniz.",
                    "Mükerrer Kayıt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında hata oluştu:\n" + ex.Message,
                    "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            if (seciliId == -1)
            {
                MessageBox.Show("Lütfen silinecek kaydı tablodan seçiniz.", "Seçim Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Seçili kaydı silmek istediğinize emin misiniz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            try
            {
                dbSil(seciliId);
                VerileriYenile();
                FormuTemizle();
            }
            catch (PostgresException ex) when (ex.SqlState == "23503")
            {
                MessageBox.Show("Bu kayıt başka bir tabloda (reçete, randevu, muayene vb.) kullanıldığı için silinemez!",
                    "İlişkili Kayıt Koruması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme sırasında hata oluştu:\n" + ex.Message,
                    "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormuTemizle()
        {
            seciliId = -1;
            foreach (var c in girdiler)
            {
                if (c is ComboBox cmb) cmb.SelectedIndex = -1;
                else if (c is DateTimePicker d) d.Value = DateTime.Today;
                else c.Text = "";
            }
            dgv.ClearSelection();
        }
    }
}
