using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace OBSbbs.Yora.Services
{
    /// <summary>
    /// FFB 6.3 — Markdown metnini Notion API (v1) blok nesnelerine cevirir.
    /// <para>
    /// <b>Neden YEDA'nin <c>MarkdownNotionCevirici</c>'si kullanilmiyor:</b> o
    /// sinif YEDA seans ozetinin sabit yapisina (heading_2 kokleri) ve YEDA'nin
    /// sayfa/blok hiyerarsisine gomuludur; disaridan yapilandirma almaz.
    /// CLAUDE_YORA.md Bolum 3/8 uyarinca YEDA dosyalarina tek satir eklenmez,
    /// bu yuzden YORA'nin kapanis raporu bicimine uygun bagimsiz bir cevirici
    /// burada tekrar edilir (paylasilan sey yalnizca kavram, kod degil).
    /// </para>
    /// <para>
    /// <b>Notion API sinirlari (bu sinif uygular):</b>
    /// <list type="bullet">
    /// <item>rich_text elemani basina en fazla 2000 karakter — uzun metin
    /// guvenli sekilde bolunur (<see cref="RichTextTavan"/>).</item>
    /// <item>Istek basina en fazla 100 blok — <see cref="YuzlukParcala"/> ile
    /// 100'luk gruplara ayrilir.</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>SOZLESME:</b> hicbir metot exception firlatmaz, hicbir metot null
    /// donmez. En kotu durumda (ayristirma coker) markdown, duz paragraf
    /// bloklarina indirgenir (<see cref="DuzMetneDus"/>).
    /// </para>
    /// </summary>
    public static class YoraMarkdownCevirici
    {
        /// <summary>rich_text elemani basina Notion tavani 2000; guvenli marj ile 1900.</summary>
        private const int RichTextTavan = 1900;

        /// <summary>Istek basina Notion blok tavani.</summary>
        private const int BlokTavan = 100;

        /// <summary>Tek blokta izin verilen en fazla rich_text elemani (Notion sinir 100).</summary>
        private const int SpanTavan = 90;

        /// <summary>Kod blogu icin Notion "language" degeri (guvenli, her zaman gecerli).</summary>
        private const string KodDili = "plain text";

        private static readonly Regex SatirBol = new Regex("\r\n|\r|\n", RegexOptions.Compiled);

        // **kalin** | `kod` — ilk yakalanan kazanir; iki grup da tek satir (Singleline) icinde.
        private static readonly Regex ZenginRe =
            new Regex(@"\*\*(?<b>.+?)\*\*|`(?<c>[^`]+)`", RegexOptions.Compiled | RegexOptions.Singleline);

        // [metin](url) -> "metin (url)"
        private static readonly Regex LinkRe =
            new Regex(@"\[(?<t>[^\]]+)\]\((?<u>[^)\s]+)\)", RegexOptions.Compiled);

        private static readonly Regex HtmlYorumSatiri =
            new Regex(@"^\s*<!--.*-->\s*$", RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex BaslikRe = new Regex(@"^(?<h>#{1,6})\s+(?<t>.+?)\s*#*\s*$", RegexOptions.Compiled);
        private static readonly Regex MaddeRe = new Regex(@"^\s{0,3}[-*+]\s+(?<t>.+)$", RegexOptions.Compiled);
        private static readonly Regex NumaraRe = new Regex(@"^\s{0,3}\d+[.)]\s+(?<t>.+)$", RegexOptions.Compiled);
        private static readonly Regex CizgiRe = new Regex(@"^\s{0,3}([-*_])\1{2,}\s*$", RegexOptions.Compiled);
        private static readonly Regex TabloAyracRe = new Regex(@"^\s*\|?[\s:|-]+\|?\s*$", RegexOptions.Compiled);

        // =====================================================================
        // Genel API
        // =====================================================================

        /// <summary>
        /// Markdown metnini Notion blok listesine cevirir. Blok sayisi
        /// sinirsizdir; 100'luk istek parcalari icin <see cref="YuzlukParcala"/>
        /// kullanilir. ASLA null donmez, exception firlatmaz.
        /// </summary>
        public static List<object> Cevir(string markdown)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(markdown))
                {
                    return new List<object> { ParagrafBlok(string.Empty) };
                }

                var bloklar = new List<object>();
                string[] satirlar = SatirBol.Split(markdown);
                var paragrafTampon = new List<string>();

                for (int i = 0; i < satirlar.Length; i++)
                {
                    string ham = satirlar[i] ?? string.Empty;
                    string satir = ham.TrimEnd();

                    // --- HTML yorum satiri (rapor kunye isaretcisi) atlanir ---
                    if (HtmlYorumSatiri.IsMatch(satir))
                    {
                        continue;
                    }

                    // --- Fenced kod blogu ```...``` ---
                    if (satir.TrimStart().StartsWith("```", StringComparison.Ordinal))
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);

                        var kod = new StringBuilder();
                        i++;
                        while (i < satirlar.Length)
                        {
                            string ic = satirlar[i] ?? string.Empty;
                            if (ic.TrimStart().StartsWith("```", StringComparison.Ordinal))
                            {
                                break;
                            }
                            if (kod.Length > 0) { kod.Append('\n'); }
                            kod.Append(ic);
                            i++;
                        }
                        bloklar.Add(KodBlok(kod.ToString()));
                        continue;
                    }

                    // --- Tablo satirlari -> kod blogu (Notion tablosuna cevrilmez, indirgenir) ---
                    if (satir.TrimStart().StartsWith("|", StringComparison.Ordinal))
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);

                        var tablo = new StringBuilder();
                        while (i < satirlar.Length)
                        {
                            string ic = (satirlar[i] ?? string.Empty).TrimEnd();
                            if (!ic.TrimStart().StartsWith("|", StringComparison.Ordinal))
                            {
                                break;
                            }
                            if (!TabloAyracRe.IsMatch(ic))
                            {
                                if (tablo.Length > 0) { tablo.Append('\n'); }
                                tablo.Append(ic);
                            }
                            i++;
                        }
                        i--; // dis dongu i++ yapacak
                        if (tablo.Length > 0)
                        {
                            bloklar.Add(KodBlok(tablo.ToString()));
                        }
                        continue;
                    }

                    // --- Bos satir: paragrafi bitirir ---
                    if (satir.Trim().Length == 0)
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);
                        continue;
                    }

                    // --- Yatay cizgi ---
                    if (CizgiRe.IsMatch(satir))
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);
                        bloklar.Add(AyracBlok());
                        continue;
                    }

                    // --- Baslik ---
                    Match bh = BaslikRe.Match(satir);
                    if (bh.Success)
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);
                        int seviye = bh.Groups["h"].Value.Length;
                        string tip = seviye <= 2 ? "heading_2" : "heading_3";
                        bloklar.Add(MetinBlok(tip, bh.Groups["t"].Value));
                        continue;
                    }

                    // --- Madde isareti ---
                    Match mm = MaddeRe.Match(satir);
                    if (mm.Success)
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);
                        bloklar.Add(MetinBlok("bulleted_list_item", mm.Groups["t"].Value));
                        continue;
                    }

                    // --- Numarali madde ---
                    Match nm = NumaraRe.Match(satir);
                    if (nm.Success)
                    {
                        ParagrafiBosalt(bloklar, paragrafTampon);
                        bloklar.Add(MetinBlok("numbered_list_item", nm.Groups["t"].Value));
                        continue;
                    }

                    // --- Blockquote -> paragraf ---
                    if (satir.TrimStart().StartsWith(">", StringComparison.Ordinal))
                    {
                        paragrafTampon.Add(satir.TrimStart().TrimStart('>').Trim());
                        continue;
                    }

                    // --- Duz paragraf satiri (bitisik satirlar birlestirilir) ---
                    paragrafTampon.Add(satir.Trim());
                }

                ParagrafiBosalt(bloklar, paragrafTampon);

                if (bloklar.Count == 0)
                {
                    bloklar.Add(ParagrafBlok(string.Empty));
                }

                return bloklar;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " YoraMarkdownCevirici.Cevir hatasi, duz metne dusuluyor: " + ex.Message);
                return DuzMetneDus(markdown);
            }
        }

        /// <summary>
        /// Blok listesini Notion "istek basina 100 blok" sinirina uyacak
        /// sekilde 100'luk parcalara ayirir. ASLA null donmez.
        /// </summary>
        public static List<List<object>> YuzlukParcala(List<object> bloklar)
        {
            var sonuc = new List<List<object>>();

            try
            {
                if (bloklar == null || bloklar.Count == 0)
                {
                    return sonuc;
                }

                for (int i = 0; i < bloklar.Count; i += BlokTavan)
                {
                    int adet = Math.Min(BlokTavan, bloklar.Count - i);
                    sonuc.Add(bloklar.GetRange(i, adet));
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " YuzlukParcala hatasi: " + ex.Message);
                sonuc.Clear();
                if (bloklar != null && bloklar.Count > 0)
                {
                    sonuc.Add(bloklar);
                }
            }

            return sonuc;
        }

        // =====================================================================
        // Yeniden kullanilabilir blok kuruculari (YoraNotionServisi kunye/dipnot icin)
        // =====================================================================

        /// <summary>Duz paragraf blogu (kalin/inline kod isaretleri ayristirilir).</summary>
        public static object ParagrafBlok(string metin)
        {
            return MetinBlok("paragraph", metin ?? string.Empty);
        }

        /// <summary>heading_2 blogu.</summary>
        public static object Heading2Blok(string metin)
        {
            return MetinBlok("heading_2", metin ?? string.Empty);
        }

        /// <summary>heading_3 blogu.</summary>
        public static object Heading3Blok(string metin)
        {
            return MetinBlok("heading_3", metin ?? string.Empty);
        }

        /// <summary>Madde isaretli liste ogesi blogu.</summary>
        public static object MaddeBlok(string metin)
        {
            return MetinBlok("bulleted_list_item", metin ?? string.Empty);
        }

        /// <summary>Yatay ayrac blogu.</summary>
        public static object AyracBlok()
        {
            return new Dictionary<string, object>
            {
                { "object", "block" },
                { "type", "divider" },
                { "divider", new Dictionary<string, object>() }
            };
        }

        // =====================================================================
        // Ic kurucular
        // =====================================================================

        private static void ParagrafiBosalt(List<object> bloklar, List<string> tampon)
        {
            if (tampon.Count == 0)
            {
                return;
            }

            string metin = string.Join(" ", tampon).Trim();
            tampon.Clear();

            if (metin.Length > 0)
            {
                bloklar.Add(MetinBlok("paragraph", metin));
            }
        }

        private static object MetinBlok(string tip, string metin)
        {
            var govde = new Dictionary<string, object>
            {
                { "rich_text", ZenginMetin(metin) }
            };

            return new Dictionary<string, object>
            {
                { "object", "block" },
                { "type", tip },
                { tip, govde }
            };
        }

        private static object KodBlok(string metin)
        {
            var govde = new Dictionary<string, object>
            {
                { "rich_text", DuzSpanlar(metin ?? string.Empty) },
                { "language", KodDili }
            };

            return new Dictionary<string, object>
            {
                { "object", "block" },
                { "type", "code" },
                { "code", govde }
            };
        }

        /// <summary>
        /// Bir satir metni rich_text span dizisine cevirir: <c>**kalin**</c> ve
        /// <c>`inline kod`</c> annotation'lari uretilir, geri kalan duz metindir.
        /// Her span <see cref="RichTextTavan"/> karakterle sinirlidir.
        /// </summary>
        private static List<object> ZenginMetin(string ham)
        {
            var spanlar = new List<object>();

            try
            {
                string metin = LinkRe.Replace(ham ?? string.Empty, "${t} (${u})");

                int imlec = 0;
                foreach (Match m in ZenginRe.Matches(metin))
                {
                    if (m.Index > imlec)
                    {
                        SpanEkle(spanlar, metin.Substring(imlec, m.Index - imlec), false, false);
                    }

                    if (m.Groups["b"].Success)
                    {
                        SpanEkle(spanlar, m.Groups["b"].Value, true, false);
                    }
                    else
                    {
                        SpanEkle(spanlar, m.Groups["c"].Value, false, true);
                    }

                    imlec = m.Index + m.Length;
                }

                if (imlec < metin.Length)
                {
                    SpanEkle(spanlar, metin.Substring(imlec), false, false);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning(YoraSabitler.LOG_ONEKI_AI + " ZenginMetin hatasi: " + ex.Message);
                spanlar.Clear();
                SpanEkle(spanlar, ham ?? string.Empty, false, false);
            }

            if (spanlar.Count == 0)
            {
                spanlar.Add(Span(string.Empty, false, false));
            }

            return spanlar;
        }

        /// <summary>Annotation'siz, sadece 2000-karakter bolmesi uygulanan span dizisi (kod blogu icin).</summary>
        private static List<object> DuzSpanlar(string metin)
        {
            var spanlar = new List<object>();
            SpanEkle(spanlar, metin, false, false);
            if (spanlar.Count == 0)
            {
                spanlar.Add(Span(string.Empty, false, false));
            }
            return spanlar;
        }

        private static void SpanEkle(List<object> hedef, string metin, bool kalin, bool kod)
        {
            if (string.IsNullOrEmpty(metin))
            {
                return;
            }

            for (int i = 0; i < metin.Length; i += RichTextTavan)
            {
                if (hedef.Count >= SpanTavan)
                {
                    return;
                }

                int adet = Math.Min(RichTextTavan, metin.Length - i);
                hedef.Add(Span(metin.Substring(i, adet), kalin, kod));
            }
        }

        private static Dictionary<string, object> Span(string metin, bool kalin, bool kod)
        {
            var span = new Dictionary<string, object>
            {
                { "type", "text" },
                { "text", new Dictionary<string, object> { { "content", metin ?? string.Empty } } }
            };

            if (kalin || kod)
            {
                span["annotations"] = new Dictionary<string, object>
                {
                    { "bold", kalin },
                    { "code", kod }
                };
            }

            return span;
        }

        /// <summary>
        /// Son care: markdown'i hicbir bicimleme yapmadan, 1900-karakterlik duz
        /// paragraf bloklarina boler. Exception firlatmaz.
        /// </summary>
        private static List<object> DuzMetneDus(string markdown)
        {
            var bloklar = new List<object>();

            try
            {
                string metin = markdown ?? string.Empty;
                if (metin.Length == 0)
                {
                    bloklar.Add(ParagrafBlok(string.Empty));
                    return bloklar;
                }

                for (int i = 0; i < metin.Length; i += RichTextTavan)
                {
                    int adet = Math.Min(RichTextTavan, metin.Length - i);
                    var govde = new Dictionary<string, object>
                    {
                        { "rich_text", new List<object> { Span(metin.Substring(i, adet), false, false) } }
                    };
                    bloklar.Add(new Dictionary<string, object>
                    {
                        { "object", "block" },
                        { "type", "paragraph" },
                        { "paragraph", govde }
                    });
                }
            }
            catch
            {
                bloklar.Clear();
                bloklar.Add(ParagrafBlok("(Kapanis raporu metni Notion bloklarina cevrilemedi.)"));
            }

            return bloklar;
        }
    }
}
