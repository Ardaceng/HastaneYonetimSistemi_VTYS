using System;
using System.Data;
using System.Windows.Forms;
using Npgsql;

namespace HastaneYonetimSistemi.Helpers
{
    public static class DbHelper
    {
        private static readonly string ConnStr =
            "Host=localhost;Port=5432;Database=hastane_db;Username=postgres;Password=yusuf1354;";

        public static NpgsqlConnection BaglantiAl() => new NpgsqlConnection(ConnStr);

        // 1) SELECT sorguları için -> DataTable döndürür
        public static DataTable SorguCalistir(string sql, params NpgsqlParameter[] parametreler)
        {
            var dt = new DataTable();
            try
            {
                using var conn = BaglantiAl();
                using var cmd = new NpgsqlCommand(sql, conn);
                if (parametreler != null) cmd.Parameters.AddRange(parametreler);

                conn.Open();
                using var da = new NpgsqlDataAdapter(cmd);
                da.Fill(dt);
            }
            catch (PostgresException ex)
            {
                MessageBox.Show($"Kod: {ex.SqlState}\nMesaj: {ex.MessageText}\n\nSorgu:\n{sql}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}\n\nSorgu:\n{sql}");
            }
            return dt;
        }

        // 2) INSERT / UPDATE / DELETE sorguları için
        public static int KomutCalistir(string sql, params NpgsqlParameter[] parametreler)
        {
            using var conn = BaglantiAl();
            using var cmd = new NpgsqlCommand(sql, conn);
            if (parametreler != null) cmd.Parameters.AddRange(parametreler);

            conn.Open();
            return cmd.ExecuteNonQuery();
        }

        // 3) Tek değer döndüren sorgular için (INSERT ... RETURNING veya SELECT COUNT(*))
        public static object? TekDegerAl(string sql, params NpgsqlParameter[] parametreler)
        {
            using var conn = BaglantiAl();
            using var cmd = new NpgsqlCommand(sql, conn);
            if (parametreler != null) cmd.Parameters.AddRange(parametreler);

            conn.Open();
            return cmd.ExecuteScalar();
        }

        // 11 haneli TC girildiğinde kayıtlı hastanın Ad Soyad bilgisini otomatik getirir
        public static string? HastaAdSoyadGetir(string tc)
        {
            if (string.IsNullOrWhiteSpace(tc) || tc.Length != 11) return null;
            try
            {
                object? val = TekDegerAl(
                    "SELECT (k.ad || ' ' || k.soyad) FROM hastalar h JOIN kisiler k ON h.hasta_id = k.kisi_id WHERE k.tc_kimlik = @tc;",
                    new NpgsqlParameter("@tc", tc));
                return (val == null || val == DBNull.Value) ? null : val.ToString();
            }
            catch
            {
                return null;
            }
        }
    }
}
