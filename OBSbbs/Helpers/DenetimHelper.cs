using System;
using System.Data.Entity;
using System.Web;
using OBSbbs.Ortak;
using OBSbbs.Services;

namespace OBSbbs.Helpers
{
    public static class DenetimHelper
    {
        // -------------------------------------------------------------
        // 1. DÜZ YAZ METOTLARI (DbContext İle)
        // -------------------------------------------------------------

        public static void Yaz(DbContext db, int? kullaniciId, IslemTipi islemTipi, string tabloAdi, int? kayitId, string aciklama, string eskiDeger = null, string yeniDeger = null)
        {
            try
            {
                string ipAdresi = HttpContext.Current?.Request?.UserHostAddress ?? "127.0.0.1";

                byte? rolId = null;
                if (byte.TryParse(HttpContext.Current?.Session?["Rol"]?.ToString(), out byte r))
                    rolId = r;

                string cleanAciklama = aciklama != null ? aciklama.Replace("\"", "'") : "";
                string aiJsonContext = $@"{{ ""actor"": ""{kullaniciId}"", ""role"": ""{rolId}"", ""action"": ""{islemTipi}"", ""detail"": ""{cleanAciklama}"" }}";

                string sql = @"INSERT INTO dbo.IslemLoglari 
                               (KullaniciID, RolID, IslemTipi, TabloAdi, KayitID, Aciklama, EskiDeger, YeniDeger, IP, Tarih, AiAnalizDurumu, AiJsonContext) 
                               VALUES 
                               (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, GETDATE(), 0, @p9)";

                if (db != null)
                {
                    // C# null değerlerini SQL DBNull.Value formatına dönüştürüyoruz
                    db.Database.ExecuteSqlCommand(sql,
                        kullaniciId ?? (object)DBNull.Value,
                        rolId ?? (object)DBNull.Value,
                        islemTipi.ToString(),
                        tabloAdi ?? (object)DBNull.Value,
                        kayitId ?? (object)DBNull.Value,
                        aciklama ?? (object)DBNull.Value,
                        eskiDeger ?? (object)DBNull.Value,
                        yeniDeger ?? (object)DBNull.Value,
                        ipAdresi ?? (object)DBNull.Value,
                        aiJsonContext ?? (object)DBNull.Value);
                }
                else
                {
                    YazBagimsiz(kullaniciId, islemTipi, tabloAdi, kayitId, aciklama, eskiDeger, yeniDeger);
                    return;
                }

                AiLogDispatcher.EnqueueLog(kullaniciId, islemTipi.ToString(), aciklama, aiJsonContext);
            }
            catch (Exception ex)
            {
                LogHelper.Hata("Denetim logu yazılırken HATA oluştu: " + aciklama, ex);
            }
        }

        public static void Yaz(DbContext db, int? kullaniciId, IslemTipi islemTipi, string tabloAdi, string aciklama)
        {
            Yaz(db, kullaniciId, islemTipi, tabloAdi, null, aciklama);
        }

        public static void Yaz(DbContext db, int? kullaniciId, IslemTipi islemTipi, string aciklama)
        {
            Yaz(db, kullaniciId, islemTipi, null, null, aciklama);
        }

        // -------------------------------------------------------------
        // 2. YAZ BAGİMSİZ METOTLARI (DbContext Olmadan)
        // -------------------------------------------------------------

        public static void YazBagimsiz(int? kullaniciId, IslemTipi islemTipi, string tabloAdi, int? kayitId, string aciklama, string eskiDeger = null, string yeniDeger = null)
        {
            try
            {
                using (var db = new Models.Entity.DersSecimDBEntities())
                {
                    string ipAdresi = HttpContext.Current?.Request?.UserHostAddress ?? "127.0.0.1";

                    byte? rolId = null;
                    if (byte.TryParse(HttpContext.Current?.Session?["Rol"]?.ToString(), out byte r))
                        rolId = r;

                    string cleanAciklama = aciklama != null ? aciklama.Replace("\"", "'") : "";
                    string aiJsonContext = $@"{{ ""actor"": ""{kullaniciId}"", ""role"": ""{rolId}"", ""action"": ""{islemTipi}"", ""detail"": ""{cleanAciklama}"" }}";

                    string sql = @"INSERT INTO dbo.IslemLoglari 
                                   (KullaniciID, RolID, IslemTipi, TabloAdi, KayitID, Aciklama, EskiDeger, YeniDeger, IP, Tarih, AiAnalizDurumu, AiJsonContext) 
                                   VALUES 
                                   (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, GETDATE(), 0, @p9)";

                    // C# null değerlerini SQL DBNull.Value formatına dönüştürüyoruz
                    db.Database.ExecuteSqlCommand(sql,
                        kullaniciId ?? (object)DBNull.Value,
                        rolId ?? (object)DBNull.Value,
                        islemTipi.ToString(),
                        tabloAdi ?? (object)DBNull.Value,
                        kayitId ?? (object)DBNull.Value,
                        aciklama ?? (object)DBNull.Value,
                        eskiDeger ?? (object)DBNull.Value,
                        yeniDeger ?? (object)DBNull.Value,
                        ipAdresi ?? (object)DBNull.Value,
                        aiJsonContext ?? (object)DBNull.Value);

                    AiLogDispatcher.EnqueueLog(kullaniciId, islemTipi.ToString(), aciklama, aiJsonContext);
                }
            }
            catch (Exception ex)
            {
                LogHelper.Hata("Bağımsız denetim logu yazılırken HATA oluştu: " + aciklama, ex);
            }
        }

        public static void YazBagimsiz(int? kullaniciId, IslemTipi islemTipi, string tabloAdi, string aciklama, string eskiDeger = null, string yeniDeger = null)
        {
            YazBagimsiz(kullaniciId, islemTipi, tabloAdi, null, aciklama, eskiDeger, yeniDeger);
        }

        public static void YazBagimsiz(int? kullaniciId, IslemTipi islemTipi, string aciklama)
        {
            YazBagimsiz(kullaniciId, islemTipi, null, null, aciklama, null, null);
        }
    }
}