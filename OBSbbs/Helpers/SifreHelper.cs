using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Security.Cryptography; //yeni kütüphaneler eğitim kısmında sebepleriyle yazıyor.
using System.Text;

namespace OBSbbs.Helpers
{
    public static class SifreHelper
    {
        // Burada kaç kere şifre denendiğini sayabiliriz diye bir değişken atadım.
        static int kntDeneme = 0;

        public static string SaltUret(int byt = 32) // Her kullanıcıya özel rastgele, anlamsız bir metin üretici koyduk
        {
            byte[] sBytes = new byte[byt];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(sBytes);
            }
            return Convert.ToBase64String(sBytes);
        }

        //Kullanıcının girdiği düz şifreyle (örneğin "***REDACTED-K06***") o rastgele saltı yan yana yapıştırıyor (bMetin).
        //Sonra bunu alıp SHA-256 denen bir çeviriciye atıp geri dönüşü olmayan random bir metne çeviriyor.
        public static string Hashle(string sfr, string slt)   //tum teknik detaylar eğitimde.
        {
            if (string.IsNullOrEmpty(sfr) || string.IsNullOrEmpty(slt))
                return string.Empty;

            string bMetin = sfr + slt;
            byte[] mBytes = Encoding.UTF8.GetBytes(bMetin);

            using (SHA256 sha256 = SHA256.Create())
            {
                 byte[] hBytes = sha256.ComputeHash(mBytes);
                 return Convert.ToBase64String(hBytes);
            }
        }

        //Kullanıcı giriş yapmaya çalıştığında, girdiği şifreyi alıyoruz, veri tabanındaki kişinin kendi saltıyla
        //tekrar birleştirip aynı çeviriciye atıyoruz. Çıkan sonuç veri tabanındaki çeviriyle aynıysa şifre doğruluğunu teyit etmiş oluyoruz.
        public static bool Dogrula(string gSifre, string kHash, string kSalt)
        {
             if (string.IsNullOrEmpty(gSifre) || string.IsNullOrEmpty(kHash) || string.IsNullOrEmpty(kSalt))
                 return false;

             string yeniHash = Hashle(gSifre, kSalt);

             return string.Equals(yeniHash, kHash, StringComparison.Ordinal);
        }
    }
}