using System;
using System.Data.Entity;
using OBSbbs.Models.Entity;
using OBSbbs.Models.ViewModels;
using OBSbbs.Ortak;

namespace OBSbbs.Helpers
{
    /// <summary>
    /// ADR 2.11 — Transaction + Retry sarmalayıcısı.
    /// Deadlock anında tüm transaction bloğunu baştan ve temiz bir context ile yineler.
    /// </summary>
    public static class IslemCalistirici
    {
        public static SonucModel TransactionIle(Func<DersSecimDBEntities, SonucModel> islem)
        {
            var strateji = new OBSbbsRetryStrategy();

            return strateji.Execute(() =>
            {
                OBSbbsDbConfiguration.RetryAskidaMi = true;
                try
                {
                    using (var db = new DersSecimDBEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            var sonuc = islem(db);

                            if (sonuc != null && sonuc.Basarili)
                                tx.Commit();
                            else
                                tx.Rollback();

                            return sonuc;
                        }
                        catch
                        {
                            tx.Rollback();
                            throw; // Retry stratejisinin yakalaması için yukarı fırlatılır
                        }
                    }
                }
                finally
                {
                    OBSbbsDbConfiguration.RetryAskidaMi = false;
                }
            });
        }

        public static SonucModel<T> TransactionIle<T>(Func<DersSecimDBEntities, SonucModel<T>> islem)
        {
            var strateji = new OBSbbsRetryStrategy();

            return strateji.Execute(() =>
            {
                OBSbbsDbConfiguration.RetryAskidaMi = true;
                try
                {
                    using (var db = new DersSecimDBEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            var sonuc = islem(db);

                            if (sonuc != null && sonuc.Basarili)
                                tx.Commit();
                            else
                                tx.Rollback();

                            return sonuc;
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
                finally
                {
                    OBSbbsDbConfiguration.RetryAskidaMi = false;
                }
            });
        }
    }
}