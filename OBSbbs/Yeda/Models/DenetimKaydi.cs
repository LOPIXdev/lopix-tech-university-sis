using System;
using System.Globalization;
using System.Reflection;

namespace OBSbbs.Yeda.Models
{
    /// <summary>
    /// Services/AiLogDispatcher.cs kuyrugundaki ANONIM tipteki backend denetim
    /// kaydinin somut (strongly typed) karsiligi.
    ///
    /// GEREKCE: AiLogDispatcher salt-okunur bir ana cekirdek sinifidir; kuyruguna
    /// <c>new { Tarih, KullaniciID, IslemTipi, Aciklama, Context }</c> seklinde
    /// isimsiz bir tip koyar ve <c>List&lt;object&gt;</c> dondurur. O sinifa
    /// dokunamadigimiz icin okuma tamamen REFLECTION ile yapilir ve bu metot
    /// AiLogDispatcher'in ic yapisi ileride degisse bile PATLAMAMALIDIR:
    /// eksik property = null, cozulemeyen tarih = DateTime.MinValue,
    /// beklenmeyen tip = yok sayilir. Her durumda gecerli bir nesne doner.
    /// Tamamen RAM tabanlidir; veritabaniyla iliskisi yoktur.
    /// </summary>
    public class DenetimKaydi
    {
        /// <summary>Kaydin olusma zamani. Cozulemezse DateTime.MinValue.</summary>
        public DateTime Zaman { get; set; }

        /// <summary>Kaynak alan: KullaniciID. Yoksa/cozulemezse null.</summary>
        public int? KullaniciId { get; set; }

        /// <summary>Kaynak alan: IslemTipi (orn "DersSecimi"). Yoksa null.</summary>
        public string IslemTipi { get; set; }

        /// <summary>Kaynak alan: Aciklama. Yoksa null.</summary>
        public string Aciklama { get; set; }

        /// <summary>Kaynak alan: Context (JSON metni). Yoksa null.</summary>
        public string Context { get; set; }

        /// <summary>
        /// Reflection okumasi basarili miydi?
        /// true  = beklenen alanlardan en az biri bulundu VE zaman coozuldu.
        /// false = kayit taninamadi veya tarihi okunamadi. Bu kayitlar ATILMAZ;
        ///         modele "cozulemedi" olarak isaretli bildirilir.
        /// </summary>
        public bool Cozuldu { get; set; }

        /// <summary>AiLogDispatcher'in yazdigi birincil tarih bicimi + tolere edilen varyantlar.</summary>
        private static readonly string[] TarihBicimleri =
        {
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyy-MM-dd HH:mm:ss.fff",
            "dd.MM.yyyy HH:mm:ss"
        };

        private const BindingFlags AramaBayraklari =
            BindingFlags.Public | BindingFlags.Instance;

        /// <summary>
        /// Anonim tipteki bir denetim kaydini DenetimKaydi'na cevirir.
        /// ASLA exception firlatmaz; null girdide bile bos ama gecerli nesne doner.
        /// </summary>
        public static DenetimKaydi Cevir(object anonimKayit)
        {
            var kayit = new DenetimKaydi
            {
                Zaman = DateTime.MinValue,
                Cozuldu = false
            };

            if (anonimKayit == null)
            {
                return kayit;
            }

            try
            {
                Type tip = anonimKayit.GetType();

                bool tarihBulundu;
                object hamTarih = DegerAl(anonimKayit, tip, "Tarih", out tarihBulundu);

                bool kullaniciBulundu;
                object hamKullanici = DegerAl(anonimKayit, tip, "KullaniciID", out kullaniciBulundu);

                bool islemBulundu;
                object hamIslem = DegerAl(anonimKayit, tip, "IslemTipi", out islemBulundu);

                bool aciklamaBulundu;
                object hamAciklama = DegerAl(anonimKayit, tip, "Aciklama", out aciklamaBulundu);

                bool contextBulundu;
                object hamContext = DegerAl(anonimKayit, tip, "Context", out contextBulundu);

                kayit.KullaniciId = IntCoz(hamKullanici);
                kayit.IslemTipi = MetinCoz(hamIslem);
                kayit.Aciklama = MetinCoz(hamAciklama);
                kayit.Context = MetinCoz(hamContext);

                DateTime zaman;
                bool tarihCozuldu = TarihCoz(hamTarih, out zaman);
                kayit.Zaman = tarihCozuldu ? zaman : DateTime.MinValue;

                bool herhangiBiriBulundu =
                    tarihBulundu || kullaniciBulundu || islemBulundu ||
                    aciklamaBulundu || contextBulundu;

                kayit.Cozuldu = herhangiBiriBulundu && tarihCozuldu;
            }
            catch (Exception)
            {
                // Kural: cevirici asla patlamaz. Kayit "cozulemedi" olarak doner.
                kayit.Cozuldu = false;
            }

            return kayit;
        }

        // ------------------------------------------------------------------
        // Reflection yardimcilari
        // ------------------------------------------------------------------

        /// <summary>
        /// Once TAM ADLA, bulunamazsa BUYUK/KUCUK HARF DUYARSIZ olarak property arar;
        /// property de yoksa ayni sirayla public alan (field) dener.
        /// GEREKCE: kaynak sinifin alan adlandirmasi ileride degisebilir.
        /// </summary>
        private static object DegerAl(object kaynak, Type tip, string ad, out bool bulundu)
        {
            bulundu = false;

            try
            {
                PropertyInfo pi = tip.GetProperty(ad, AramaBayraklari);
                if (pi == null)
                {
                    pi = tip.GetProperty(ad, AramaBayraklari | BindingFlags.IgnoreCase);
                }

                if (pi != null && pi.CanRead && pi.GetIndexParameters().Length == 0)
                {
                    bulundu = true;
                    return pi.GetValue(kaynak, null);
                }

                FieldInfo fi = tip.GetField(ad, AramaBayraklari);
                if (fi == null)
                {
                    fi = tip.GetField(ad, AramaBayraklari | BindingFlags.IgnoreCase);
                }

                if (fi != null)
                {
                    bulundu = true;
                    return fi.GetValue(kaynak);
                }
            }
            catch (Exception)
            {
                // Erisim hatasi: alan yokmus gibi davran.
                bulundu = false;
            }

            return null;
        }

        private static string MetinCoz(object deger)
        {
            if (deger == null)
            {
                return null;
            }

            string metin = deger as string;
            if (metin != null)
            {
                return metin;
            }

            try
            {
                return Convert.ToString(deger, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static int? IntCoz(object deger)
        {
            if (deger == null)
            {
                return null;
            }

            if (deger is int)
            {
                return (int)deger;
            }

            string metin = deger as string;
            if (metin != null)
            {
                int sayi;
                if (int.TryParse(metin.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out sayi))
                {
                    return sayi;
                }

                return null;
            }

            try
            {
                return Convert.ToInt32(deger, CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Tarihi cozer. Sirasiyla: zaten DateTime ise dogrudan, string ise
        /// TryParseExact (bilinen bicimler) -> TryParse (Invariant) -> TryParse (yerel).
        /// Hicbiri olmazsa false doner.
        /// </summary>
        private static bool TarihCoz(object deger, out DateTime sonuc)
        {
            sonuc = DateTime.MinValue;

            if (deger == null)
            {
                return false;
            }

            // Kaynak sinif ileride ToString() yapmayi birakip DateTime kuyruklarsa.
            if (deger is DateTime)
            {
                sonuc = (DateTime)deger;
                return sonuc != DateTime.MinValue;
            }

            string metin = MetinCoz(deger);
            if (string.IsNullOrWhiteSpace(metin))
            {
                return false;
            }

            metin = metin.Trim();

            if (DateTime.TryParseExact(metin, TarihBicimleri, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out sonuc))
            {
                return true;
            }

            if (DateTime.TryParse(metin, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out sonuc))
            {
                return true;
            }

            if (DateTime.TryParse(metin, CultureInfo.CurrentCulture,
                    DateTimeStyles.None, out sonuc))
            {
                return true;
            }

            sonuc = DateTime.MinValue;
            return false;
        }
    }
}
