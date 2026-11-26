using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using OBSbbs.Yora.Models;
using OBSbbs.Yora.Services;

namespace OBSbbs.Yora.Llm
{
    /// <summary>
    /// Kapanis raporunun KATMAN 2'si: LLM olmadan, YALNIZCA
    /// <see cref="YoraRaporPaketi"/>'ndeki olculmus degerlerden yapilandirilmis
    /// bir rapor uretir. <see cref="YoraYerelSpiker"/> ile ayni doktrin —
    /// LLM erisilemedigi, zaman asimina ugradigi veya kota verdigi durumda YORA
    /// SUSMAZ; sunumun kapanisi bos kalamaz (CLAUDE_YORA.md Bolum 10).
    ///
    /// <para>
    /// <b>Bu rapor "yorumsuz ama eksiksiz"tir.</b> Personadaki 9 baslik da
    /// doldurulur, ancak serbest yorum yerine (a) OLCUM TABLOLARI ve (b) kural
    /// tabanli kisa degerlendirme cumleleri konur ("P95 gecikme {x} ms; islem
    /// kapisi {y}% doluluga ulasti"). Kural tabanli cumleler bir modelin
    /// cikarimi degildir; esikleri KODDA yazili, tekrarlanabilir ifadelerdir.
    /// </para>
    ///
    /// <para>
    /// <b>Bolum 6 sozlesmesi:</b> paketteki her <c>null</c> "olculemedi"
    /// demektir ve ekrana <see cref="Olculmemis"/> ("—") olarak yazilir. Hicbir
    /// alan varsayilan/uydurma degerle doldurulmaz, bir degerin yoklugundan
    /// olumlu ya da olumsuz sonuc CIKARILMAZ.
    /// </para>
    ///
    /// <para>
    /// <b>Bolum 9 (determinizm):</b> faz etiketleri ve [BR-XX] kodlari paketten
    /// (dolayisiyla <c>YoraFazKatalogu</c>'ndan ve gercek zincirden) gelir;
    /// burada UYDURULMAZ.
    /// </para>
    ///
    /// Hicbir metot exception firlatmaz; en kotu durumda kismi ama gecerli bir
    /// markdown doner.
    /// </summary>
    public sealed class YoraYerelAnalist
    {
        /// <summary>Olculmemis degerin rapor karsiligi (Bolum 6).</summary>
        private const string Olculmemis = "—";

        /// <summary>Kural tabanli degerlendirmelerde "islem kapisi doygun" sayilan esik (%).</summary>
        private const decimal KapiDoygunlukEsigiYuzde = 85m;

        /// <summary>Kural tabanli degerlendirmelerde "gecikme dikkat cekici" sayilan esik (ms).</summary>
        private const int GecikmeDikkatEsigiMs = 500;

        /// <summary>Basari oraninda "dusuk" sayilan esik (0..1).</summary>
        private const double BasariOraniDusukEsigi = 0.50d;

        private readonly string _language;
        private readonly CultureInfo Kultur;

        private YoraYerelAnalist(string language)
        {
            _language = language;
            Kultur = CultureInfo.GetCultureInfo(language == "tr" ? "tr-TR" : "en-US");
        }

        private string Text(string key)
        {
            return Ui.Text(key, _language);
        }

        private string Format(string key, params object[] values)
        {
            return string.Format(Kultur, Text(key), values);
        }

        // =====================================================================
        // Ana giris
        // =====================================================================

        /// <summary>
        /// Paketten 9 baslikli, eksiksiz bir markdown raporu uretir.
        /// <paramref name="paket"/> null ise dahi ASLA null donmez: bu durumda
        /// "olcum yok" diyen ama yine 9 baslik tasiyan bir iskelet doner
        /// (Katman 3 YOKTUR).
        /// </summary>
        public static string Uret(YoraRaporPaketi paket, string language)
        {
            return new YoraYerelAnalist(language).Render(paket);
        }

        private string Render(YoraRaporPaketi paket)
        {
            var sb = new StringBuilder();

            try
            {
                if (paket == null)
                {
                    return OlcumsuzIskelet();
                }

                Bolum1(sb, paket);
                Bolum2(sb, paket);
                Bolum3(sb, paket);
                Bolum4(sb, paket);
                Bolum5(sb, paket);
                Bolum6(sb, paket);
                Bolum7(sb, paket);
                Bolum8(sb, paket);
                Bolum9(sb, paket);
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " YoraYerelAnalist.Uret hatasi: " + ex.Message);

                sb.AppendLine();
                sb.AppendLine(Text("YoraReport.NoteAnErrorMayHave"));
            }

            string metin = sb.ToString().Trim();
            return metin.Length > 0 ? metin : OlcumsuzIskelet();
        }

        // =====================================================================
        // 1. Yönetici Özeti
        // =====================================================================

        private void Bolum1(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.1ExecutiveSummary"));
            sb.AppendLine();

            sb.AppendLine(Format("YoraReport.RunSummary", p.KosuID, Sn(p.ToplamSureSn), Say(p.MaksEszamanli),
                SayUzun(p.ToplamIslem), SayUzun(p.BasariliIslem), SayUzun(p.HataliIslem), Oran(p.BasariOrani)));

            sb.AppendLine();
            sb.AppendLine(Format("YoraReport.PeakSummary", Ondalik(p.MaksTps), Ms(p.OrtalamaGecikmeMs),
                Ms(p.P95GecikmeMs), Say(p.ToplamDeadlock)));

            sb.AppendLine();
            sb.AppendLine(ButunlukCumlesi(p));

            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.MeasurementsUseShadowTablesSeeSection8ForValidity"));
            sb.AppendLine();
        }

        // =====================================================================
        // 2. Yük Profili ve Doygunluk Analizi
        // =====================================================================

        private void Bolum2(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.2LoadProfileAndSaturationAnalysis"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.MetricValue"));
            sb.AppendLine("|---|---|");
            sb.AppendLine(Text("YoraReport.PeakConcurrentVirtualUsers") + Say(p.MaksEszamanli) + " |");
            sb.AppendLine(Text("YoraReport.AverageConcurrentVirtualUsers") + Ondalik2(p.OrtalamaEszamanli) + " |");
            sb.AppendLine(Text("YoraReport.PeakThroughput2") + Ondalik(p.MaksTps) + Text("YoraReport.RateCellEnd"));
            sb.AppendLine(Text("YoraReport.AverageThroughput") + Ondalik(p.OrtalamaTps) + Text("YoraReport.RateCellEnd"));
            sb.AppendLine(Text("YoraReport.TotalSuccessfulRejectedOperations") + SayUzun(p.ToplamIslem) + " / " +
                          SayUzun(p.BasariliIslem) + " / " + SayUzun(p.HataliIslem) + " |");
            sb.AppendLine(Text("YoraReport.SuccessRate") + Oran(p.BasariOrani) + " |");

            if (p.Ortam != null)
            {
                sb.AppendLine(Text("YoraReport.ConfiguredConcurrencyCeiling") + Say(p.Ortam.MaksimumEszamanli) + " |");
                sb.AppendLine(Text("YoraReport.DatabaseGateCapacity") + Say(p.Ortam.MaksimumDbEszamanli) + " |");
                sb.AppendLine(Text("YoraReport.RemoteControlCeiling") + Say(p.Ortam.KumandaTavani) + " |");
                sb.AppendLine("| connectionString Max Pool Size | " + Say(p.Ortam.MaxPoolSize) + " |");
            }

            sb.AppendLine();
            sb.AppendLine(DoygunlukCumlesi(p));

            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.TimeSeriesTrend"));
            sb.AppendLine();

            if (p.ZamanSerisiOzeti == null || p.ZamanSerisiOzeti.Count == 0)
            {
                sb.AppendLine(Text("YoraReport.NoTimeSeriesSummaryWasMeasuredForThisRun"));
            }
            else
            {
                sb.AppendLine(Text("YoraReport.TheRunWasDividedInto") + p.ZamanSerisiOzeti.Count +
                              Text("YoraReport.EqualWindowsValuesAreWindowAverages"));
                sb.AppendLine();
                sb.AppendLine(Text("YoraReport.AvgConcurrencyAvgTPSAvgLatencyMsSamples"));
                sb.AppendLine("|---|---|---|---|---|");

                foreach (YoraZamanDilimi d in p.ZamanSerisiOzeti)
                {
                    sb.AppendLine("| " + d.Sira + " | " + Ondalik2(d.OrtalamaEszamanli) + " | " +
                                  Ondalik(d.OrtalamaTps) + " | " + Ondalik2(d.OrtalamaGecikmeMs) + " | " +
                                  d.OrnekSayisi + " |");
                }
            }

            sb.AppendLine();
        }

        // =====================================================================
        // 3. Gecikme ve Kuyruk Davranışı
        // =====================================================================

        private void Bolum3(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.3LatencyAndQueueBehavior"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.MetricValue"));
            sb.AppendLine("|---|---|");
            sb.AppendLine(Text("YoraReport.LowestPerSecondAverageLatency") + Ms(p.MinGecikmeMs) + " |");
            sb.AppendLine(Text("YoraReport.AverageLatency") + Ms(p.OrtalamaGecikmeMs) + " |");
            sb.AppendLine(Text("YoraReport.P95Row") + Ms(p.P95GecikmeMs) + " |");
            sb.AppendLine(Text("YoraReport.P99Row") + Ms(p.P99GecikmeMs) + " |");
            sb.AppendLine(Text("YoraReport.HighestMeasuredLatency") + Ms(p.MaksGecikmeMs) + " |");
            sb.AppendLine(Text("YoraReport.MaximumQueueDepth") + Say(p.MaksKuyrukDerinligi) + " |");
            sb.AppendLine(Text("YoraReport.PeakCPU") + Yuzde(p.MaksCpuYuzde) + " |");

            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.LatencyStatisticsAreCalculatedFrom"));

            sb.AppendLine();

            if (!p.MaksKuyrukDerinligi.HasValue)
            {
                sb.AppendLine(Text("YoraReport.QueueDepthWasNotMeasured"));
            }

            sb.AppendLine();
            sb.AppendLine(GecikmeCumlesi(p));
            sb.AppendLine();
        }

        // =====================================================================
        // 4. Eşzamanlılık ve Kilitleme Bulguları
        // =====================================================================

        private void Bolum4(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.4ConcurrencyAndLockingFindings"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.TotalMeasuredDeadlocksOrTimeouts") + Say(p.ToplamDeadlock) + "**. " +
                          Text("YoraReport.ThisCumulativeCountIncludesOperationsThatExhaustedTheirRetries"));

            sb.AppendLine();

            int br08 = BrSayisi(p, "BR-08");
            int br04 = BrSayisi(p, "BR-04");

            sb.AppendLine(Text("YoraReport.RequestsRejectedByTheAtomic") + br08 + Text("YoraReport.DuplicateSelectionsRejectedUnderBR04") +
                          br04 + "**.");

            sb.AppendLine();

            if (p.HataBrDagilimi != null && p.HataBrDagilimi.Count > 0)
            {
                sb.AppendLine(Text("YoraReport.BusinessRuleRejections"));
                sb.AppendLine();
                sb.AppendLine(Text("YoraReport.RuleCount"));
                sb.AppendLine("|---|---|");

                foreach (KeyValuePair<string, int> kv in p.HataBrDagilimi.OrderByDescending(x => x.Value))
                {
                    sb.AppendLine("| " + kv.Key + " | " + kv.Value + " |");
                }
            }
            else
            {
                sb.AppendLine(Text("YoraReport.NoBusinessRuleRejectionsWithABRCodeWere"));
            }

            sb.AppendLine();
            sb.AppendLine(KilitlemeCumlesi(p, br08));
            sb.AppendLine();
        }

        // =====================================================================
        // 5. İş Kuralı Doğrulama Sonuçları
        // =====================================================================

        private void Bolum5(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.5BusinessRuleVerificationResults"));
            sb.AppendLine();

            if (p.SenaryoSonuclari == null || p.SenaryoSonuclari.Count == 0)
            {
                sb.AppendLine(Text("YoraReport.NoScenarioRunsWereRecorded"));
                sb.AppendLine();
                return;
            }

            foreach (YoraSenaryoSonucu s in p.SenaryoSonuclari)
            {
                if (s == null)
                {
                    continue;
                }

                string baslik = (s.Ad ?? s.Kod ?? Text("YoraReport.UnnamedScenario"));
                if (!string.IsNullOrWhiteSpace(s.FazKodu))
                {
                    baslik += " — " + s.FazKodu.Trim();
                }

                sb.AppendLine("### " + baslik);
                sb.AppendLine();
                sb.AppendLine(Text("YoraReport.Code") + (s.Kod ?? Olculmemis) + "`");
                sb.AppendLine(Text("YoraReport.Result") + (s.Basarili ? Text("YoraReport.Verified") : Text("YoraReport.CouldNotVerify")) + "**");
                sb.AppendLine(Text("YoraReport.MeasuredDuration") + s.SureMs.ToString("N0", Kultur) + " ms");

                if (!s.Basarili && !string.IsNullOrWhiteSpace(s.HataMesaji))
                {
                    sb.AppendLine(Text("YoraReport.Reason") + TekSatir(s.HataMesaji));
                }

                if (s.Bulgular != null && s.Bulgular.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine(Text("YoraReport.Findings"));
                    sb.AppendLine();

                    foreach (string bulgu in s.Bulgular)
                    {
                        if (!string.IsNullOrWhiteSpace(bulgu))
                        {
                            sb.AppendLine("- " + TekSatir(bulgu));
                        }
                    }
                }

                sb.AppendLine();
            }

            if (!YoraSimSecimServisi.BR32_UYGULANDI)
            {
                sb.AppendLine(Text("YoraReport.ThisRunDidNotExercise"));
                sb.AppendLine();
            }
        }

        // =====================================================================
        // 6. Güvenlik Katmanı Gözlemleri
        // =====================================================================

        private void Bolum6(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.6SecurityLayerObservations"));
            sb.AppendLine();

            bool veriVar = p.ReddedilenDenemeSayisi.HasValue || p.UretilenIslemLoglariKaydi.HasValue;

            if (!veriVar)
            {
                sb.AppendLine(Text("YoraReport.NoSecurityScenarioLogsOr"));
                sb.AppendLine();
                return;
            }

            sb.AppendLine(Text("YoraReport.MetricValue"));
            sb.AppendLine("|---|---|");
            sb.AppendLine(Text("YoraReport.RejectedAttacksOrUnauthorizedAttempts") + Say(p.ReddedilenDenemeSayisi) + " |");
            sb.AppendLine(Text("YoraReport.LiveIslemLoglariRecordsCreatedByTheCoreApplication") +
                          Say(p.UretilenIslemLoglariKaydi) + " |");

            if (p.ReddedilenTipDagilimi != null && p.ReddedilenTipDagilimi.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(Text("YoraReport.TypeCount"));
                sb.AppendLine("|---|---|");

                foreach (KeyValuePair<string, int> kv in p.ReddedilenTipDagilimi.OrderByDescending(x => x.Value))
                {
                    sb.AppendLine("| " + kv.Key + " | " + kv.Value + " |");
                }
            }

            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.TheLiveCoreCodeCreated"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.TheseObservationsDescribeBehaviorMeasured"));
            sb.AppendLine();
        }

        // =====================================================================
        // 7. Darboğaz Tespitleri ve Optimizasyon Önerileri
        // =====================================================================

        private void Bolum7(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.7BottleneckFindingsAndOptimizationSuggestions"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.TheseFindingsUseThresholdsDefined"));
            sb.AppendLine();

            var maddeler = new List<string>();

            if (p.ToplamDeadlock.HasValue && p.ToplamDeadlock.Value > 0)
            {
                maddeler.Add(Text("YoraReport.TheRunRecorded") + p.ToplamDeadlock.Value + Text("YoraReport.DeadlocksOrTimeoutsConsiderMaking"));
            }

            if (p.MaksGecikmeMs.HasValue && p.MaksGecikmeMs.Value >= GecikmeDikkatEsigiMs)
            {
                maddeler.Add(Text("YoraReport.PeakMeasuredLatencyWas") + p.MaksGecikmeMs.Value + Text("YoraReport.MsAboveThe") +
                             GecikmeDikkatEsigiMs + Text("YoraReport.MsThresholdStep8Schedule"));
            }

            if (p.Ortam != null && p.Ortam.MaxPoolSize.HasValue &&
                p.Ortam.MaksimumDbEszamanli >= p.Ortam.MaxPoolSize.Value)
            {
                maddeler.Add(Text("YoraReport.DatabaseGateCapacity2") + p.Ortam.MaksimumDbEszamanli + ") connectionString " +
                             Text("YoraReport.MaxPoolSize") + p.Ortam.MaxPoolSize.Value + Text("YoraReport.OrHigherPoolExhaustionTimeout"));
            }

            if (p.BasariOrani.HasValue && p.BasariOrani.Value < BasariOraniDusukEsigi)
            {
                maddeler.Add(Text("YoraReport.TheSuccessRateIs") + Oran(p.BasariOrani) + Text("YoraReport.BelowThreshold") + Oran(BasariOraniDusukEsigi) + Text("YoraReport.UseTheSection4Breakdown"));
            }

            if (p.DusurulenLogKaydiSayisi > 0)
            {
                maddeler.Add(Text("YoraReport.TheLogQueueDropped") + p.DusurulenLogKaydiSayisi + Text("YoraReport.RecordsBecauseItOverflowedIncrease"));
            }

            if (p.EnSikHatalar != null && p.EnSikHatalar.Count > 0)
            {
                YoraHataMesajOzeti enSik = p.EnSikHatalar[0];
                maddeler.Add(Text("YoraReport.MostFrequentEvent") + enSik.Sayi + Text("YoraReport.OccurrencesLevel") + enSik.Seviye + "): " +
                             TekSatir(enSik.Mesaj) + Text("YoraReport.IdentifyWhichStepProducedThis"));
            }

            if (maddeler.Count == 0)
            {
                sb.AppendLine(Text("YoraReport.NoRuleBasedThresholdWas"));
            }
            else
            {
                foreach (string madde in maddeler)
                {
                    sb.AppendLine("- " + madde);
                }
            }

            sb.AppendLine();
        }

        // =====================================================================
        // 8. Ölçüm Sınırlılıkları ve Geçerlilik Notu  (ZORUNLU — yumuşatılamaz)
        // =====================================================================

        private void Bolum8(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.8MeasurementLimitsAndValidity"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.ThisTestRanOnShadow"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.TheShadowAndLiveSchemas"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.TheShadowTablesHaveNo"));
            sb.AppendLine(Text("YoraReport.YoraSimDerslerHasACHECKConstraint"));
            sb.AppendLine(Text("YoraReport.ShadowTablesContainASingle"));
            sb.AppendLine(Text("YoraReport.TheShadowSchemaLacksThe"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.RevalidateTheLatencyBottleneckAnd"));
            sb.AppendLine();

            sb.AppendLine(Text("YoraReport.VirtualUsersWereInProcess"));
            sb.AppendLine();

            var eksikler = new List<string>();
            if (!p.MaksKuyrukDerinligi.HasValue) eksikler.Add(Text("YoraReport.MaximumQueueDepth2"));
            if (!p.MaksCpuYuzde.HasValue) eksikler.Add(Text("YoraReport.CPUUsage"));
            if (!p.P99GecikmeMs.HasValue) eksikler.Add(Text("YoraReport.P99"));
            if (!p.ToplamSureSn.HasValue) eksikler.Add(Text("YoraReport.TotalRunTime"));
            if (!p.BasariOrani.HasValue) eksikler.Add(Text("YoraReport.SuccessRate2"));

            if (eksikler.Count > 0)
            {
                sb.AppendLine(Text("YoraReport.MetricsUnavailableForThisRun") + string.Join(", ", eksikler) +
                              Text("YoraReport.ThisReportMarksThoseMetricsWith") + Olculmemis + Text("YoraReport.AndDrawsNoFindingsFrom"));
                sb.AppendLine();
            }

            if (p.DusurulenLogKaydiSayisi > 0)
            {
                sb.AppendLine(Text("YoraReport.DataLossTheLogQueueOverflowedAnd") + p.DusurulenLogKaydiSayisi +
                              Text("YoraReport.RecordsNeverReachedTheDatabase"));
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine(Text("YoraReport.TheLogQueueDroppedNoRecords0"));
                sb.AppendLine();
            }

            sb.AppendLine(Text("YoraReport.IntegrityEvidence") + ButunlukCumlesi(p));
            sb.AppendLine();

            if (p.GercekTabloFarki != null && p.GercekTabloFarki.Count > 0)
            {
                sb.AppendLine(Text("YoraReport.LiveTableMetricBeforeAfterDifference"));
                sb.AppendLine("|---|---|");

                foreach (KeyValuePair<string, long> kv in p.GercekTabloFarki)
                {
                    sb.AppendLine("| " + kv.Key + " | " + kv.Value.ToString("N0", Kultur) + " |");
                }

                sb.AppendLine();
            }
        }

        // =====================================================================
        // 9. Sonraki Adımlar
        // =====================================================================

        private void Bolum9(StringBuilder sb, YoraRaporPaketi p)
        {
            sb.AppendLine(Text("YoraReport.9NextSteps"));
            sb.AppendLine();

            var adimlar = new List<string>();

            adimlar.Add(Text("YoraReport.VerifyTheSection7Index"));

            if (p.ToplamDeadlock.HasValue && p.ToplamDeadlock.Value > 0)
            {
                adimlar.Add(Text("YoraReport.ReviewTheSQLServerExtendedEventsDeadlockGraphAnd") + p.ToplamDeadlock.Value +
                            Text("YoraReport.CausedTheEventsObserved"));
            }

            if (!p.MaksKuyrukDerinligi.HasValue)
            {
                adimlar.Add(Text("YoraReport.AddKuyrukDerinligiToYoraMetrikOrnekleriTo"));
            }

            if (!YoraSimSecimServisi.BR32_UYGULANDI)
            {
                adimlar.Add(Text("YoraReport.AddBasariliDersKodlariToYoraSimOgrencilerAnd"));
            }

            if (p.DusurulenLogKaydiSayisi > 0)
            {
                adimlar.Add(Text("YoraReport.IncreaseTheLogQueueCapacityThisRunLost") + p.DusurulenLogKaydiSayisi +
                            Text("YoraReport.RecordsLeavingCountsIncomplete"));
            }

            if (p.SenaryoSonuclari != null && p.SenaryoSonuclari.Any(s => s != null && !s.Basarili))
            {
                adimlar.Add(Text("YoraReport.RerunUnverifiedScenariosIndividuallySection"));
            }

            int say = 0;
            foreach (string adim in adimlar)
            {
                say++;
                if (say > 5)
                {
                    break;
                }

                sb.AppendLine(say + ". " + adim);
            }

            sb.AppendLine();
        }

        // =====================================================================
        // Kural tabanli degerlendirme cumleleri
        // =====================================================================

        private string DoygunlukCumlesi(YoraRaporPaketi p)
        {
            if (p.Ortam == null || !p.MaksEszamanli.HasValue || p.Ortam.MaksimumEszamanli <= 0)
            {
                return Text("YoraReport.SaturationCannotBeAssessedWithoutBothAConcurrencyMeasure");
            }

            decimal oran = (decimal)p.MaksEszamanli.Value * 100m / p.Ortam.MaksimumEszamanli;

            return Text("YoraReport.PeakMeasuredConcurrencyReached") +
                   Math.Round(oran, 1).ToString("0.#", Kultur) + Text("YoraReport.OfTheConfiguredCeiling") +
                   (oran >= KapiDoygunlukEsigiYuzde
                       ? Text("YoraReport.LatencyMayIncludeTheTool")
                       : Text("YoraReport.TheCeilingDidNotLimitThisRun"));
        }

        private string GecikmeCumlesi(YoraRaporPaketi p)
        {
            if (!p.P95GecikmeMs.HasValue)
            {
                return Text("YoraReport.P95LatencyWasUnavailableSo");
            }

            return Text("YoraReport.P95Narrative") + p.P95GecikmeMs.Value + " ms" +
                   (p.MaksGecikmeMs.HasValue ? Text("YoraReport.MeasuredPeak") + p.MaksGecikmeMs.Value + " ms" : string.Empty) +
                   ". " +
                   (p.P95GecikmeMs.Value >= GecikmeDikkatEsigiMs
                       ? Text("YoraReport.TheValueIs") + GecikmeDikkatEsigiMs + Text("YoraReport.MsAndWasMetOr")
                       : Text("YoraReport.TheValueIs") + GecikmeDikkatEsigiMs + Text("YoraReport.MsOrBelowTheConfiguredThreshold"));
        }

        private string KilitlemeCumlesi(YoraRaporPaketi p, int br08)
        {
            if (br08 > 0)
            {
                return Text("YoraReport.TheAtomicLimitWasEffective") + br08 + Text("YoraReport.RequestsWereRejectedAfterCapacity");
            }

            if (p.ToplamDeadlock.HasValue && p.ToplamDeadlock.Value == 0)
            {
                return Text("YoraReport.NoCapacityRejectionsOrDeadlocks");
            }

            return Text("YoraReport.NoCapacityRejectionsWereObserved");
        }

        private string ButunlukCumlesi(YoraRaporPaketi p)
        {
            if (p.GercekTabloFarki == null || p.GercekTabloFarki.Count == 0)
            {
                return Text("YoraReport.LiveTableIntegrityCouldNotBeMeasuredForThis");
            }

            bool hepsiSifir = p.GercekTabloFarki.Values.All(v => v == 0);

            if (hepsiSifir)
            {
                return Text("YoraReport.ComparingBeforeAndAfterThe");
            }

            return Text("YoraReport.CAUTIONTheBeforeAndAfter");
        }

        // =====================================================================
        // Yardimcilar
        // =====================================================================

        private static int BrSayisi(YoraRaporPaketi p, string brKodu)
        {
            try
            {
                int sayi;
                if (p.HataBrDagilimi != null && p.HataBrDagilimi.TryGetValue(brKodu, out sayi))
                {
                    return sayi;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError(YoraSabitler.LOG_ONEKI_AI + " BrSayisi hatasi: " + ex.Message);
            }

            return 0;
        }

        private string OlcumsuzIskelet()
        {
            var sb = new StringBuilder();

            sb.AppendLine(Text("YoraReport.1ExecutiveSummary"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.NoMetricsAreAvailableBecause"));
            sb.AppendLine();

            string[] basliklar =
            {
                Text("YoraReport.2LoadProfileAndSaturationAnalysis"),
                Text("YoraReport.3LatencyAndQueueBehavior"),
                Text("YoraReport.4ConcurrencyAndLockingFindings"),
                Text("YoraReport.5BusinessRuleVerificationResults"),
                Text("YoraReport.6SecurityLayerObservations"),
                Text("YoraReport.7BottleneckFindingsAndOptimizationSuggestions")
            };

            foreach (string baslik in basliklar)
            {
                sb.AppendLine(baslik);
                sb.AppendLine();
                sb.AppendLine(Text("YoraReport.NoMeasurementsAreAvailableForThisSection"));
                sb.AppendLine();
            }

            sb.AppendLine(Text("YoraReport.8MeasurementLimitsAndValidity"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.ThisTestUsesShadowTables"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.9NextSteps"));
            sb.AppendLine();
            sb.AppendLine(Text("YoraReport.1RerunTheTestAndVerifyThatItCaptures"));

            return sb.ToString().Trim();
        }

        private static string TekSatir(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
            {
                return Olculmemis;
            }

            return metin.Replace("\r", " ").Replace("\n", " ").Replace("|", "/").Trim();
        }

        private string Say(int? deger)
        {
            return deger.HasValue ? deger.Value.ToString("N0", Kultur) : Olculmemis;
        }

        /// <summary>
        /// <c>long</c> icin AYRI AD tasir (asiri yukleme DEGIL): duz bir
        /// <c>int</c> argumani hem <c>int?</c> hem <c>long</c> asiri yuklemesine
        /// esit uzaklikta oldugu icin cagri BELIRSIZ kalirdi.
        /// </summary>
        private string SayUzun(long deger)
        {
            return deger.ToString("N0", Kultur);
        }

        private string Ms(int? deger)
        {
            return deger.HasValue ? deger.Value.ToString("N0", Kultur) + " ms" : Olculmemis;
        }

        private string Sn(double? deger)
        {
            return deger.HasValue ? deger.Value.ToString("0.#", Kultur) + Text("YoraReport.SecondsSuffix") : Olculmemis;
        }

        private string Ondalik(decimal? deger)
        {
            return deger.HasValue ? Math.Round(deger.Value, 2).ToString("0.##", Kultur) : Olculmemis;
        }

        private string Ondalik2(double? deger)
        {
            return deger.HasValue ? Math.Round(deger.Value, 2).ToString("0.##", Kultur) : Olculmemis;
        }

        private string Percent(IFormattable value)
        {
            return string.Format(Kultur, Text("YoraReport.Percent"), value.ToString("0.#", Kultur));
        }

        private string Yuzde(decimal? deger)
        {
            return deger.HasValue ? Percent(Math.Round(deger.Value, 1)) : Olculmemis;
        }

        private string Oran(double? oran)
        {
            return oran.HasValue ? Percent(Math.Round(oran.Value * 100d, 1)) : Olculmemis;
        }

    }
}
