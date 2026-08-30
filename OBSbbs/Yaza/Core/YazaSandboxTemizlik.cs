using System;
using OBSbbs.Helpers;
using OBSbbs.Models.Entity;
using OBSbbs.Ortak;

namespace OBSbbs.Yaza.Core
{
    /// <summary>
    /// Bir sandbox (test) oturumu sirasinda ogrencinin test amacli olusturdugu
    /// ders secimlerini temizler.
    /// <para>
    /// Yalnizca <see cref="SecimDurumu.Bekliyor"/> durumundaki kayitlara dokunur;
    /// onaylanmis ya da reddedilmis hicbir kayda DOKUNULMAZ. Kolon adlari
    /// <c>Models/Entity/DersSecimleri.cs</c>'den birebir alinmistir:
    /// <c>SecimTarihi</c> (DateTime), <c>DurumID</c> (byte).
    /// </para>
    /// <para>
    /// Bu temizlik OTOMATIK degildir; <see cref="YazaSandboxDurum.Durdur"/> icinden
    /// cagrilmaz (kendiliginden veri silme tehlikelidir). Yalnizca
    /// <c>YazaAgentController.SandboxVeriTemizle</c> action'i uzerinden, kullanici
    /// acikca istedigi zaman calisir.
    /// </para>
    /// </summary>
    public static class YazaSandboxTemizlik
    {
        /// <summary>
        /// <paramref name="baslangic"/> zamanindan itibaren olusmus, hala
        /// "Bekliyor" durumundaki ders secim kayitlarini siler.
        /// </summary>
        /// <param name="baslangic">Sandbox oturumunun baslangic zamani.</param>
        /// <returns>Silinen satir sayisi; hata halinde 0.</returns>
        public static int Temizle(DateTime baslangic)
        {
            try
            {
                const string sql =
                    "DELETE FROM dbo.DersSecimleri " +
                    "WHERE SecimTarihi >= @p0 AND DurumID = @p1";

                int silinen;
                using (DersSecimDBEntities db = new DersSecimDBEntities())
                {
                    silinen = db.Database.ExecuteSqlCommand(sql,
                        baslangic, (byte)SecimDurumu.Bekliyor);
                }

                LogHelper.Bilgi("[YAZA] Sandbox test verisi temizlendi. Baslangic=" +
                                baslangic.ToString("yyyy-MM-dd HH:mm:ss") +
                                ", silinen kayit sayisi=" + silinen + ".");

                return silinen;
            }
            catch (Exception ex)
            {
                LogHelper.Hata("[YAZA] Sandbox test verisi temizlenirken hata olustu " +
                               "(baslangic=" + baslangic.ToString("yyyy-MM-dd HH:mm:ss") + ").", ex);
                return 0;
            }
        }
    }
}
