using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using HastaneYonetimSistemi.Helpers;

namespace HastaneYonetimSistemi.Modules
{
    // Formdaki bir alanın tarifi (etiket + türü)
    public class AlanTanimi
    {
        public string Ad = "";                 // Etiket ve tablo sütun adı
        public string[]? Secenekler;           // Doluysa ComboBox olur
        public bool Tarih;                     // true ise DateTimePicker olur
        public bool Zorunlu = true;            // Boş geçilemez mi?
        public bool SadeceRakam;               // Sadece rakam girilebilsin mi?
    }

    // Küçük "tanım / liste" ekranları için ortak şablon.
    // Aynı kodu 4 kez yazmamak için nöbet, poliklinik, doktor ve ilaç ekranları bunu kullanır.
    // Ekleme / Güncelleme / Silme / Arama hazır; SQL yerleri TODO yorumlarıyla işaretli.
    public class UcTanimEkrani : UserControl
    {
        private readonly string baslik;
        private readonly AlanTanimi[] alanlar;
        private readonly string sqlSelect, sqlInsert, sqlUpdate, sqlDelete;

        private DataTable dt = new DataTable();
        private DataGridView dgv = null!;
        private TextBox txtAra = null!;
        private readonly List<Control> girdiler = new List<Control>();
        private int seciliId = -1;

        public UcTanimEkrani(string baslik, AlanTanimi[] alanlar, object[][] ornekSatirlar,
            string sqlSelect, string sqlInsert, string sqlUpdate, string sqlDelete)
        {
            this.baslik = baslik; this.alanlar = alanlar;
            this.sqlSelect = sqlSelect; this.sqlInsert = sqlInsert;
            this.sqlUpdate = sqlUpdate; this.sqlDelete = sqlDelete;
            this.BackColor = ThemeColors.ContentBg;

            // TODO [SQL - SELECT]: Liste verisi veritabanından çekilecek:
            // (sqlSelect alanındaki sorgu burada çalıştırılıp dt'ye doldurulacak)
            dt.Columns.Add("ID", typeof(int));
            foreach (var a in alanlar) dt.Columns.Add(a.Ad, typeof(string));
            int id = 1;
            foreach (var s in ornekSatirlar)
            {
                var vals = new object[s.Length + 1];
                vals[0] = id++;
                Array.Copy(s, 0, vals, 1, s.Length);
                dt.Rows.Add(vals);
            }
            BuildUI();
            dgv.DataSource = dt;
        }

        private void BuildUI()
        {
            // Başlık
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 55 };
            pnlHeader.Controls.Add(new Label { Text = baslik, Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(0, 10) });

            // Arama (tüm sütunlarda metin arar)
            var pnlSearch = new Panel { Dock = DockStyle.Top, Height = 50 };
            pnlSearch.Controls.Add(new Label { Text = "Ara:", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(0, 14) });
            txtAra = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 220, Location = new Point(40, 11) };
            var btnAra = Btn("Sorgula", ThemeColors.DarkButton, 100, 30); btnAra.Location = new Point(270, 10);
            btnAra.Click += (s, e) => Ara();
            var btnYeni = Btn("Yeni", ThemeColors.MenuHoverBg, 70, 30); btnYeni.Location = new Point(380, 10);
            btnYeni.Click += (s, e) => { txtAra.Clear(); dt.DefaultView.RowFilter = ""; FormuTemizle(); };
            pnlSearch.Controls.AddRange(new Control[] { txtAra, btnAra, btnYeni });

            // Sağ form
            var pnlForm = new Panel { Dock = DockStyle.Right, Width = 310, AutoScroll = true };
            int y = 0;
            foreach (var a in alanlar)
            {
                pnlForm.Controls.Add(new Label { Text = a.Ad + (a.Zorunlu ? " *" : ""), Font = new Font("Segoe UI", 9.5f),
                    ForeColor = ThemeColors.TextDark, AutoSize = true, Location = new Point(20, y) });
                Control c;
                if (a.Secenekler != null)
                {
                    var cmb = new ComboBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), DropDownStyle = ComboBoxStyle.DropDownList };
                    cmb.Items.AddRange(a.Secenekler); c = cmb;
                }
                else if (a.Tarih)
                    c = new DateTimePicker { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20), Format = DateTimePickerFormat.Short };
                else
                {
                    var t = new TextBox { Font = new Font("Segoe UI", 10.5f), Width = 270, Location = new Point(20, y + 20) };
                    if (a.SadeceRakam) t.KeyPress += (s, e) => { if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar)) e.Handled = true; };
                    c = t;
                }
                pnlForm.Controls.Add(c); girdiler.Add(c);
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
                Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, ReadOnly = true,
                AllowUserToAddRows = false, RowHeadersVisible = false, EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f), RowTemplate = { Height = 32 }
            };
            dgv.ColumnHeadersDefaultCellStyle.BackColor = ThemeColors.SidebarBg;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.ColumnHeadersHeight = 36;
            dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgv.DataBindingComplete += (s, e) =>
            {
                if (dgv.Columns.Count > 0) dgv.Columns[dgv.Columns.Count - 1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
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
            var b = new Button { Text = text, BackColor = bg, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Size = new Size(w, h), Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        // Girdi kutusundan değeri metin olarak oku
        private string Oku(int i) => girdiler[i] switch
        {
            DateTimePicker d => d.Value.ToString("yyyy-MM-dd"),
            _ => girdiler[i].Text.Trim()
        };

        private void Yaz(int i, string deger)
        {
            if (girdiler[i] is DateTimePicker d) { if (DateTime.TryParse(deger, out var t)) d.Value = t; }
            else girdiler[i].Text = deger;
        }

        private void Dgv_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgv.Rows[e.RowIndex];
            seciliId = Convert.ToInt32(row.Cells["ID"].Value);
            for (int i = 0; i < alanlar.Length; i++) Yaz(i, row.Cells[alanlar[i].Ad].Value?.ToString() ?? "");
        }

        private void Ara()
        {
            string f = txtAra.Text.Trim().Replace("'", "''");
            // TODO [SQL - SELECT WHERE]: Aramayı veritabanında yapmak için sqlSelect sorgusuna WHERE ... ILIKE @filtre eklenecek.
            if (f == "") { dt.DefaultView.RowFilter = ""; return; }
            var parcalar = new List<string>();
            foreach (var a in alanlar) parcalar.Add($"[{a.Ad}] LIKE '%{f}%'");
            dt.DefaultView.RowFilter = string.Join(" OR ", parcalar);
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            var degerler = new string[alanlar.Length];
            for (int i = 0; i < alanlar.Length; i++)
            {
                degerler[i] = Oku(i);
                if (alanlar[i].Zorunlu && string.IsNullOrWhiteSpace(degerler[i]))
                {
                    MessageBox.Show($"'{alanlar[i].Ad}' alanı boş bırakılamaz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    girdiler[i].Focus();
                    return;
                }
            }

            if (seciliId == -1)
            {
                // TODO [SQL - INSERT]:
                // INSERT sorgusu → bkz. sqlInsert: 
                _ = sqlInsert;
                int yeniId = dt.Rows.Count > 0 ? Convert.ToInt32(dt.Compute("MAX(ID)", "")) + 1 : 1;
                var vals = new object[degerler.Length + 1];
                vals[0] = yeniId; Array.Copy(degerler, 0, vals, 1, degerler.Length);
                dt.Rows.Add(vals);
            }
            else
            {
                // TODO [SQL - UPDATE]:
                // UPDATE sorgusu → bkz. sqlUpdate
                _ = sqlUpdate;
                foreach (DataRow row in dt.Rows)
                    if ((int)row["ID"] == seciliId)
                    {
                        for (int i = 0; i < alanlar.Length; i++) row[alanlar[i].Ad] = degerler[i];
                        break;
                    }
            }
            FormuTemizle();
        }

        private void BtnSil_Click(object? sender, EventArgs e)
        {
            if (seciliId == -1) return;
            // TODO [SQL - DELETE]:
            // DELETE sorgusu → bkz. sqlDelete
            _ = sqlDelete; _ = sqlSelect;
            foreach (DataRow row in dt.Rows)
                if ((int)row["ID"] == seciliId) { dt.Rows.Remove(row); break; }
            FormuTemizle();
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
