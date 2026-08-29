using System;
using System.Collections.Generic;
using System.Diagnostics;
using OBSbbs.Yeda.Models;

namespace OBSbbs.Yeda.Services
{
    /// <summary>
    /// YEDA seans notlarini Notion blok nesnelerine cevirir.
    ///
    /// KAPSAM BILEREK DARDIR: burada genel amacli bir Markdown ayristiricisi
    /// YOKTUR. Yalnizca "katlanabilir baslik + iki seviyeli islem listesi"
    /// sabit yapisi uretilir. Yeni bir yapi gerekirse yeni bir metot yazilir,
    /// bu metot genellestirilmez.
    ///
    /// SOZLESME: <see cref="NotBlokuOlustur"/> ASLA exception firlatmaz ve
    /// ASLA null donmez; en kotu durumda yalnizca basligi tasiyan bir paragraf
    /// blogu doner. GEREKCE: Yarim not, hic not olmamasindan iyidir.
    ///
    /// Uretilen nesneler Newtonsoft ile serilestirilebilen anonim tiplerdir;
    /// dogrudan <see cref="NotionClient.BloklariEkleAsync"/> listesine konabilir.
    /// </summary>
    public static class MarkdownNotionCevirici
    {
        /// <summary>
        /// Notion'da tek bir rich_text elemaninin icerebilecegi en fazla karakter.
        /// Asilirsa istek 400 ile reddedilir; uzun metin ayni blok icinde birden
        /// fazla rich_text elemanina bolunur.
        /// </summary>
        private const int MaxMetinUzunlugu = 2000;

        /// <summary>
        /// Tek bir blogun rich_text dizisindeki en fazla eleman sayisi.
        /// GEREKCE: asiri uzun bir madde (100 x 2000 = 200.000 karakter ustu)
        /// tum notu 400 ile dusurmesin; kesilir ve isareti birakilir.
        /// </summary>
        private const int MaxParcaSayisi = 100;

        /// <summary>Baslik metni bos geldiginde kullanilan yedek baslik.</summary>
        private const string VarsayilanBaslik = "Adsız Not";

        /// <summary>Islem listesi bos geldiginde yazilan tek madde.</summary>
        private const string BosListeMetni = "(bu seansta not çıkaracak veri bulunamadı)";

        /// <summary>
        /// <see cref="IslemMaddesi.TeknikDetay"/> bos geldiginde yazilan yedek metin.
        /// GEREKCE: teknik detay alt maddesi ZORUNLUDUR; eksik veri yuzunden
        /// yapinin bozulmasindansa acikca "yok" demek daha dogrudur.
        /// </summary>
        private const string VarsayilanTeknikDetay = "(detay yok)";

        /// <summary>Bir madde <see cref="MaxParcaSayisi"/> parcayi asarsa eklenen isaret.</summary>
        private const string KesildiIsareti = " […]";

        /// <summary>
        /// Katlanabilir (toggleable) bir heading_3 blogu uretir. Islemler bu
        /// basligin altina IKI SEVIYELI yerlesir: her islem bir ana madde,
        /// teknik detayi ve (varsa) kaynak referansi onun alt maddeleridir.
        /// </summary>
        /// <param name="baslikMetni">
        /// Baslik. Bos/null ise <see cref="VarsayilanBaslik"/> kullanilir.
        /// </param>
        /// <param name="islemler">
        /// Islem maddeleri. null/bos ise tek bir aciklama maddesi yazilir.
        /// <see cref="IslemMaddesi.Aciklama"/> bos olan elemanlar ATLANIR;
        /// <see cref="IslemMaddesi.TeknikDetay"/> bos ise
        /// <see cref="VarsayilanTeknikDetay"/> yazilir.
        /// </param>
        /// <remarks>
        /// Cagiran taraf islem sayisini makul tutmalidir; Notion tek istekte
        /// tasinan blok sayisini ve govde boyutunu sinirlar.
        /// </remarks>
        /// <returns>Newtonsoft ile serilestirilebilir tek bir Notion blogu.</returns>
        public static object NotBlokuOlustur(string baslikMetni,
                                             List<IslemMaddesi> islemler)
        {
            // Yedek basligi try'dan ONCE hesapla: catch blogu da buna guvenir.
            string guvenliBaslik = string.IsNullOrWhiteSpace(baslikMetni)
                ? VarsayilanBaslik
                : baslikMetni.Trim();

            try
            {
                var altBloklar = new List<object>();

                // --- Islemler ---
                if (islemler != null)
                {
                    for (int i = 0; i < islemler.Count; i++)
                    {
                        IslemMaddesi islem = islemler[i];

                        // Aciklamasi olmayan madde okuyucuya hicbir sey anlatmaz;
                        // teknik detayi olsa bile listeye ALINMAZ.
                        if (islem == null || string.IsNullOrWhiteSpace(islem.Aciklama))
                        {
                            continue;
                        }

                        altBloklar.Add(IslemBlogu(islem));
                    }
                }

                if (altBloklar.Count == 0)
                {
                    altBloklar.Add(BosListeBlogu());
                }

                return new
                {
                    @object = "block",
                    type = "heading_3",
                    heading_3 = new
                    {
                        rich_text = new object[]
                        {
                            ZenginMetin(guvenliBaslik, true, false, false)
                        },
                        is_toggleable = true,
                        children = altBloklar.ToArray()
                    }
                };
            }
            catch (Exception ex)
            {
                // GEREKCE: Yarim not, hic not olmamasindan iyidir. Icerik
                // uretilemedi ama basligin kendisi yine de Notion'a gitsin.
                // DIKKAT: istisna METNI loga da nota da konmaz, yalnizca tipi.
                Trace.TraceWarning("[YEDA][NOTION] Not blogu uretilemedi, basliga dusuluyor: "
                    + ex.GetType().Name);

                return BaslikYedekBlogu(guvenliBaslik);
            }
        }

        // ==================== Blok ureticileri ====================

        /// <summary>
        /// Bir islem maddesini ana madde + alt maddeleri olarak kurar.
        /// Alt listede 1 veya 2 eleman bulunur; ASLA bos placeholder eklenmez.
        /// </summary>
        private static object IslemBlogu(IslemMaddesi islem)
        {
            var altMaddeler = new List<object>();

            // (a) Teknik detay ZORUNLU alt maddedir; bos ise yedek metin yazilir.
            string teknik = string.IsNullOrWhiteSpace(islem.TeknikDetay)
                ? VarsayilanTeknikDetay
                : islem.TeknikDetay.Trim();

            altMaddeler.Add(AltMaddeBlogu(teknik, false, false, true));

            // (b) Kaynak referansi OPSIYONEL; bos ise ikinci alt madde HIC eklenmez.
            if (!string.IsNullOrWhiteSpace(islem.KaynakReferans))
            {
                altMaddeler.Add(AltMaddeBlogu(islem.KaynakReferans.Trim(), false, true, false));
            }

            return new
            {
                @object = "block",
                type = "bulleted_list_item",
                bulleted_list_item = new
                {
                    // Ana madde her zaman DUZ bicimdedir: bold/italic/code yok.
                    rich_text = ZenginMetinParcalari(islem.Aciklama.Trim(), false, false, false),
                    children = altMaddeler.ToArray()
                }
            };
        }

        /// <summary>
        /// Ic seviye madde blogu. Bicim cagirana birakilir:
        /// teknik detay code, kaynak referansi italic.
        /// </summary>
        private static object AltMaddeBlogu(string metin, bool kalin, bool egik, bool kod)
        {
            return new
            {
                type = "bulleted_list_item",
                bulleted_list_item = new
                {
                    rich_text = ZenginMetinParcalari(metin, kalin, egik, kod)
                }
            };
        }

        /// <summary>
        /// Yazacak islem olmadiginda konan tek madde. Alt maddesi yoktur.
        /// </summary>
        private static object BosListeBlogu()
        {
            return new
            {
                @object = "block",
                type = "bulleted_list_item",
                bulleted_list_item = new
                {
                    rich_text = ZenginMetinParcalari(BosListeMetni, false, false, false),
                    children = new object[0]
                }
            };
        }

        /// <summary>
        /// Hata halinde donen en sade blok: yalnizca kalin baslik, bos children.
        /// Bu metot kendi icinde hicbir sey yapamaz halde bile patlamamalidir.
        /// </summary>
        private static object BaslikYedekBlogu(string baslik)
        {
            return new
            {
                @object = "block",
                type = "paragraph",
                paragraph = new
                {
                    rich_text = new object[]
                    {
                        ZenginMetin(baslik, true, false, false)
                    },
                    children = new object[0]
                }
            };
        }

        // ==================== rich_text ureticileri ====================

        /// <summary>
        /// Metni Notion sinirina (<see cref="MaxMetinUzunlugu"/>) gore parcalara
        /// boler ve rich_text dizisi uretir. Tum parcalar ayni bicimi tasir.
        /// </summary>
        private static object[] ZenginMetinParcalari(string metin, bool kalin, bool egik, bool kod)
        {
            if (string.IsNullOrEmpty(metin))
            {
                return new object[] { ZenginMetin(string.Empty, kalin, egik, kod) };
            }

            var metinler = new List<string>();
            int konum = 0;

            while (konum < metin.Length && metinler.Count < MaxParcaSayisi)
            {
                int uzunluk = Math.Min(MaxMetinUzunlugu, metin.Length - konum);

                // Surrogate cifti (emoji vb.) ortadan bolunmesin; bolunurse
                // Notion'a bozuk karakter gider.
                if (konum + uzunluk < metin.Length &&
                    char.IsHighSurrogate(metin[konum + uzunluk - 1]))
                {
                    uzunluk--;
                }

                if (uzunluk <= 0)
                {
                    break;
                }

                metinler.Add(metin.Substring(konum, uzunluk));
                konum += uzunluk;
            }

            // Sinira takildiysa son parcanin sonuna kesildi isaretini SIGDIR
            // (yeni parca eklemek MaxParcaSayisi'ni asardi).
            if (konum < metin.Length && metinler.Count > 0)
            {
                string son = metinler[metinler.Count - 1];
                int kirp = Math.Max(0, Math.Min(son.Length, MaxMetinUzunlugu - KesildiIsareti.Length));

                if (kirp > 0 && char.IsHighSurrogate(son[kirp - 1]))
                {
                    kirp--;
                }

                metinler[metinler.Count - 1] = son.Substring(0, kirp) + KesildiIsareti;
            }

            var parcalar = new object[metinler.Count];

            for (int i = 0; i < metinler.Count; i++)
            {
                parcalar[i] = ZenginMetin(metinler[i], kalin, egik, kod);
            }

            return parcalar;
        }

        /// <summary>
        /// Tek bir rich_text elemani uretir.
        /// DESTEKLENEN BICIMLER: bold, italic, code. Link ve strikethrough
        /// BILINCLI OLARAK yoktur; kapsam dar tutulur.
        /// </summary>
        private static object ZenginMetin(string icerik, bool kalin, bool egik, bool kod)
        {
            return new
            {
                type = "text",
                text = new { content = icerik ?? string.Empty },
                annotations = new
                {
                    bold = kalin,
                    italic = egik,
                    code = kod
                }
            };
        }
    }
}
