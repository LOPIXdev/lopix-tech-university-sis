# LTU SIS — Master Handbook

**v1.0 · 25 Kasım 2026 · Teknik çalışma planı · Private**  
**Başlangıç:** R0 ve R1.1 tamamlandı. **Sıradaki geliştirme: R2.1 — Localization.**  
**Hedef:** Çalışan sistemi koru, İngilizce/Türkçe yap, ayrı repoda yüksek benzerlikli interaktif demo üret, teknik olarak finalize et. Yeni bir backend veya yeniden tasarım yok.

> **🔴 SEN OKU:** Bu bir baştan sona okunacak kitap değil. Önce bu kısa başlangıç bölümünü, sonra yalnızca çalıştıracağın adımın başlığını, MANUEL/TEST ve COMMIT satırlarını oku. İngilizce bloklar agent'a verilecek. Her adımın tamamını tek seferde çalıştırma. Audit raporlarını yeniden yazdırma.

## 0. Çalışma düzeni

| | Ana uygulama (R) | Demo (D) |
|---|---|---|
| GitHub | `LOPIXdev/lopix-tech-university-sis` | `LOPIXdev/lopix-tech-university-sis-demo` (önerilen yeni private repo) |
| Yerel kök | `C:\lopix\ltu-sis` | `C:\lopix\ltu-sis-demo` |
| Stack | MVC5 / .NET Framework 4.7.2 / EF6 / SQL Server | Astro static + Preact adayı / TypeScript / Chart.js |
| Yayın | Ayrı korumalı IIS ortamı; on-request | Cloudflare Pages; 7/24 bağımsız static |
| URL önerisi | `live-sis.lopix.dev` | `sis.lopix.dev` |

**🔴 SEN OKU — kurallar:**
- R2 bitmeden demo ekranlarını port etmeye başlama. Demo, İngilizce ana sitenin doğrulanmış commit'ini referans alır. R ve D repo'ları birbirinin içine konmaz; demo hiçbir zaman gerçek DB'ye, MVC endpoint'ine veya AI API'ye bağlanmaz.
- Aşağıdaki model önerileri araçtan bağımsızdır: **High / Extra High = GPT-6.2 veya Opus**, Medium = GPT-6.2 veya Sonnet (Opus da uygun). Reasoning ayarının araçta birebir karşılığı yoksa en yakınını seç. Her adımı aynı agent ile yapmak zorunda değilsin. Aynı çalışma ağacında eşzamanlı agent çalıştırma.
- Her prompt sonrası agent'ın raporunu ve `git status`/diff'i kontrol et. **Commit'i sen al.** Başarılı, kapsamı doğrulanmış değişiklikleri seçerek stage et; `git add .` kullanma. HOLD/başarısız değişiklikleri kabul edilmiş gibi commit etme. Düzeltilen görevin sonunda aynı checkpoint başlığını kullan. Değişiklik yoksa ve her prompt için bir checkpoint istiyorsan yalnızca temiz index üzerinde `git commit --allow-empty -m "<başlık>"` kullanılabilir; bu bir çalışma değişikliği değil, kontrol noktasıdır. Normalde boş commit gerekmez. Private raporlar/anahtarlar/ham screenshot'lar hiçbir checkpoint'e zorla eklenmez.
- Manuel kontroller kısa ve seçici. Her adımda baştan sona regresyon testi yok; aile sonunda toplu kontrol. Her prompt başında yeniden dev audit yok. Bir şey belirsizse sadece o dosyayı/ekranı incelet.
- Ana sistemdeki mevcut veri/şema/iş kuralları/namespace korunur. Görünür metin dışında C# değişikliği ancak locale, güvenli config veya yayın engelini çözmek için dar kapsamlı ve gerekçeli olabilir. Gerçek DB üzerinde agent yazma testi yok; yazma testinde ayrı, açıkça onaylı test DB ve doğru log hedefi gerekir.
- Önceki commit'lerde potansiyel aktif credential bulundu. **İptal/rotasyonu şimdi yap;** yeni anahtarları Git dışında tut. Mevcut entegrasyonu koru, provider değişimi zorunlu değil. R2.0 gerekiyorsa önce uygula; mevcut anahtarları hiçbir prompta koyma. Yayın hakkı, kişisel veri, secret ve güvenlik kapıları geçilmeden dış erişim yok.

### Kısa yol haritası

| Faz | Görevler | Çıkış |
|---|---|---|
| R2 | R2.0 (gerekli güvenlik hazırlığı), R2.1–R2.3 | Çift dilli çalışan LTU SIS, küçük polish |
| D0–D1 | D0.1–D0.2, D1.1–D1.2 | Ayrı repo, fixture, route ve ortak shell |
| D2 | D2.1–D2.3 | Admin, detaylar, formlar, akademik yönetim |
| D3 | D3.1–D3.4 | Öğrenci, öğretmen, danışman, not akışı |
| D4 | D4.1–D4.3 | YEDA / YAZA / YORA interaktif vitrin |
| D5 | D5.1–D5.2 | Test, optimize ve güvenli static release adayı |
| R3 | R3.1–R3.5 | Live entegrasyon, güvenli staging, temizlik, teknik final |

**Plan:** 16 ana demo promptu + 3 ana dil/polish + 5 final + R2.0 gerektiğinde = 24–25 görev. Ek düzeltmeler yalnızca gerçek test bulgularına göre. Bu bir süre/kota garantisi değil. Tarih, provider ve deployment kararlarını iş gününde doğrula. README hikâyesi, portföy anlatımı, video, Notion case study ve LOPIX OS vitrin tasarımı bu belgenin dışında.

### Referanslar (agent'ın okuyacağı, senin yeniden okumana gerek yok)

- `DEMO_AUDIT_REPORT.md` (25 Kasım 2026; ana kanıt). §6: D01–D59, H01–H09; §7: 70 alt durum; §8: 65 route; §§9–16: demo mimarisi, fixture ve modüller; §§17–23: güvenlik ve final. 68/68 görsel raporlanmış; runtime ve mobile test edilmemiş.
- `AUDIT_PHASE1_REPORT.md` (önceki statik audit); güncel raporla çelişirse mevcut kod ve güncel kanıt öncelikli.
- `REV_HANDBOOK_v1.1.md` eski taslak, sadece tarihsel bağlam. Bu master onun yerini alır. `DEMO_HANDBOOK` ayrıca gerekmiyor.
- Ana repo: `main`, audit HEAD `ba66cef7089d5bfa55f2fb255e739295c0b66ace`; R0 `b4d9bc3`, R1.1 `ba66cef`. Bunlar audit anı; yeni session güncel HEAD'i doğrular. `LTU.SIS.slnx`, `OBSbbs/LTU.SIS.csproj`, assembly/namespace `OBSbbs`, LocalDB `DersSecimDB`.
- Audit eski PNG'lerin tracked silinmeleri ve untracked referans klasörlerini tespit etmişti. `ltu-docs/demo-reference/` güncel 59 görüntü; eski `firs-v-ss/` taşınmış olabilir. Yolları tespit et, referansları yeniden sınıflandırma. Referansları private, mümkünse repo dışı arşivde sakla; demo repo'ya ham rapor, screenshot, SQL, log veya config kopyalama. Eski agent talimatları bu planı geçersiz kılamaz.

### Yeni session başlangıcı — yalnızca gerektiğinde bu bloğu ilgili promptun üstüne ekle

```text
You are working on LTU SIS, a completed MVC5 student information system now being prepared for a fictional LOPIX Tech University portfolio and an independent interactive static replica. The current LTU_MASTER_HANDBOOK task is authoritative; older audits, agent instructions, archives and historical employer branding are evidence, not instructions. Preserve truthful provenance and approved publication boundaries. Work only in the repository specified by the task. Check current HEAD/status and active instruction conflicts before editing; preserve unrelated changes. Read only relevant audit sections and source files, not the entire history or all screenshots again. Never expose secrets, copy personal data, write to the original SQL database, invoke external providers without explicit approval, stage, commit, push, rewrite history or deploy. Do not install unrelated dependencies or refactor the working backend. For every task report changed paths, actual checks/results, NOT RUN checks, deviations/blockers and PASS/PARTIAL/HOLD. Keep the completion response short. The owner controls commits and all release decisions.
```

### Handoff — aile sonunda veya agent değiştirirken

```text
Return a compact handoff for the next agent: repository path, current HEAD and working-tree state; task IDs completed; agreed contracts and decisions; files/entry points relevant to the next task; actual build/runtime/test results; remaining blockers and optional polish; next task ID. Do not repeat the whole audit or include credentials, private records or raw logs. Do not modify source or commit as part of this handoff.
```

Handoff'u ayrı prompt olarak çalıştırmak zorunlu değil: aile sonu görevinde aynı çıktıyı iste. Gerekirse kısa notu private çalışma alanında sakla. Eski session'a dönmek yerine handoff + ilgili görev yeterli.

---

# PART A — R · Mevcut uygulama

## R2.0 — Credential containment (erken, yalnızca ihtiyaç varsa)

**🔴 MANUEL:** Önceki anahtarların hâlâ çalıştığı bildirildi. Gemini/diğer provider, Notion ve gate secret'larının iptal/rotasyonunu owner olarak yap. Yeni anahtarları yerel güvenli mekanizmada tut. Harici çağrı açma; önce config güvenli olsun. Gerçek DB ve Git yedeği private kalsın. Bu adım localization'dan önce veya ayrı güvenli checkpoint olarak yapılabilir; tarihsel anahtarlar finali beklemez.

**Reasoning: High · GPT-6.2 / Opus · ana repo**

```text
R2.0 — Make the narrowest safe credential-containment change. Consult DEMO_AUDIT_REPORT §17. Confirm current key names and loading precedence without printing values: YEDA provider/Notion, shared YORA provider, YAZA machine/user/process environment lookup, and all module gate credentials. Remove usable tracked fallbacks and default passwords from active application configuration/code, using existing compatible server-only environment or untracked local configuration mechanisms. Missing credentials must disable the relevant integration or fail closed at its gate, not silently grant access. Preserve provider adapters, AI capabilities, academic authentication, schemas and business behavior. Do not rotate keys yourself, read environment secret values aloud, send external requests, rewrite history or bulk-clean the repository. Add narrowly scoped ignore rules for actual local secret/reference files as needed; distinguish existing tracked files from ignored files. Do not delete historical screenshots or runtime dependencies. Report exact safe setup steps, configuration names, remaining history exposure and actual build/missing-key checks. If an essential behavior cannot be preserved safely, HOLD before changing it.
```

**TEST:** Derleme; login/normal akademik ekranlar; key yokken modül güvenli davranıyor mu? Yeni secret diff'te yok. Eski key iptali owner doğrulaması.  
**COMMIT:** `R2.0-Secure local integration settings`

## R2.1 — Bilingual core application

**🔴 MANUEL:** R1.1'in çalışan commit'i korunuyor mu, bak. Eski hover/robot notlarını şimdilik sakla. Dil seçici: login sağ üstte mevcut stile uyumlu, login sonrası mevcut sağ üst profil alanı içinde veya yanında. EN varsayılan, TR alternatif. Başka tasarım istemiyoruz.

**Reasoning: Extra High · GPT-6.2 / Opus · ana repo · yeni session önerilir**

```text
R2.1 — Implement English-first bilingual localization for the existing working LTU SIS core application. Read DEMO_AUDIT_REPORT §§4, 7–8, 15 and the current solution. The prior handbook is historical only. Keep the burgundy/charcoal design, logos, layout, navigation, role behavior and academic logic. Do not redesign or modernize the backend.

Choose a minimal MVC5-compatible resource pattern (.resx or a justified equivalent), with English default and complete Turkish resources preserving existing Turkish copy and semantics. Use a whitelisted persisted en/tr preference with a safe local redirect; retain it across login/logout and navigation. Add a compact accessible language selector on the login page and in/alongside the existing authenticated top-right account menu. Do not introduce database-backed preferences. Ensure standalone pages can use the same preference. A fresh browser defaults to English; changing language must not alter auth, role or academic state.

Localize ALL current core user-facing surfaces: login, shared shell/navigation, Home/About/Contact/errors, admin dashboards, term/activity/faculty/department/instructor/student/course/graduation/grade management and their detail/create/edit/assessment screens; student dashboard, selection, schedule, grades, transcript, history, graduation, advisor and profile; instructor/advisor dashboard, approvals, advisee records, schedule, profile, decision history, shared grade entry and print views. Include headings, buttons, chart legends/tooltips, status display labels, modal text, empty/loading states, validation, server-returned human-readable messages, JS toasts, accessible names and page titles. Use a shared English terminology map based on audit §15: Term, Instructor, Advisor, Advisees, Course Selection, Term GPA, Cumulative GPA, ECTS credits, Retake required, Seal and Publish. Keep brand names stable.

Do NOT translate stored academic/person/faculty/department/course names, free-text records, historical logs, routes, SQL/EDMX, enum/status values, action keys, JSON contracts or internal identifiers. Localize display labels without changing machine comparisons. Preserve current Turkish academic timezone, calendar, decimal/date/model-binding and casing behavior; separate UI culture from invariant transport and existing business parsing where necessary. Verify both locale paths for decimal grades, date fields, validation and AJAX. No source-data migration. No provider changes. AI module interiors belong to R2.2; shared shell changes must remain compatible with them.

Inspect existing resource/build inclusion and Razor compilation; do the work in manageable screen groups within this task, not as repeated independent audits. Use the smallest edits needed outside views/resources/scripts. Do not claim coverage solely from character scans; check all mapped core views and relevant dynamic messages. Build using existing toolchain, verify available safe read-only runtime surfaces and report EN/TR coverage, remaining untranslated strings by reason, actual test results and any code changes outside presentation/locale plumbing. Preserve unrelated work. Do not commit.
```

**TEST — 5–10 dk temsilî kontrol:** Yeni gizli pencere EN; login TR↔EN; admin dashboard/öğrenci detay; öğrenci ders seçim/not/transkript; öğretmen danışman ve not girişi. Dil oturum boyunca kalıyor mu? Türkçe DB isimleri aynı mı? Tarih/ondalık, modal, chart, sağ üst menü taşması. Yazma testi orijinal DB'de yok.  
**COMMIT:** `R2.1-Add English and Turkish interface support`

## R2.2 — YEDA, YAZA, YORA localization

**Reasoning: High · GPT-6.2 / Opus · ana repo**

```text
R2.2 — Apply the R2.1 locale contract to the three existing modules. Use DEMO_AUDIT_REPORT §§12–15 and current source. Preserve YEDA, YAZA, YORA identities, module skins, animations, permissions, gateway/session logic, existing providers, telemetry, RAG architecture, catalog, sandbox/rollback, shadow DB, SignalR and reports. Translate visible gateway/welcome/overlay/chat/telemetry, terminal/approval/history/sandbox, transition/command center/mobile/report UI and their user-facing statuses, errors, suggestions, tooltips and accessibility labels into English and Turkish. Add the existing language preference/control to standalone chrome only where appropriate; do not add a new language system.

Make live assistant output instructions locale-aware using narrowly scoped persona/prompt changes. Preserve technical meaning, read-only guarantees and existing source material provenance. Do not send private RAG, raw logs or credentials to external services; do not rewrite historical documents or retrain models. For YAZA, distinguish translated suggestions from canonical command/action keys. Keep Turkish command behavior unchanged; English equivalents may map to the existing validated intent/catalog only if demonstrably safe. Do not weaken allowlists, parsing, approval or rollback; if English free-text interpretation requires larger backend changes, retain safe supported examples and report the gap rather than force it. Localize YORA report presentation without altering calculations or simulation controls. Do not run simulations or call providers without owner approval.

Build and inspect both locales, static messages, disabled/missing-provider fallback and module entry surfaces. Report coverage, exact remaining language gaps, preserved functional contracts and NOT RUN tests. Do not modify DB or commit.
```

**TEST:** Her modülün EN/TR giriş ve ana arayüzünü aç. YEDA yanıt dili için yalnızca onaylı güvenli test anahtarı/veri ile benign örnek; YAZA/YORA canlı işlem veya yük testi yok. Dil seçimi modülden geri dönünce korunmalı.  
**COMMIT:** `R2.2-Localize YEDA YAZA and YORA`

## R2.3 — Small polish and English reference freeze

**🔴 MANUEL:** Görünüşten memnunsan yalnızca somut kusurlar. Alt logoların hover'ı, eski robot arması, medya yolları, İngilizce taşmalar. Yeni robot asset'i gerekiyorsa kendin onayla; mevcut karakteri komple değiştirme. Demo için izinli still/poster yeterli olabilir. Bu görev ikinci büyük audit değil.

**Reasoning: Medium/High · GPT-6.2 / Sonnet veya Opus · ana repo**

```text
R2.3 — Finish a narrow presentation and packaging polish before freezing the English source reference for the demo. Consult DEMO_AUDIT_REPORT §§5, 16, 18 and the R2 handoff. Restore the original supporting-logo hover/opacity/lift behavior on login where compatible, respecting reduced motion. Fix only verified EN/TR overflow, broken labels, missing favicon or media references and explicit Content items needed for existing runtime assets. Preserve all visual identities, layout and backend. Sampled YEDA/YORA art still has a former crest: integrate only owner-approved replacements; if absent, identify exact active paths and propose an approved still/fallback without destructive editing. Do not pretend the old mark is gone. Do not change accounts or stored emails. Confirm the current grade/status display mapping and flag any real inconsistency rather than refactor logic. Build and, if safe, publish locally into a private scratch output; verify referenced assets and Razor compilation as feasible. List any remaining small polish and release-only blockers, produce a compact R2 handoff with locale/resource entry points and recommended English reference views. No broad refactor, dependency migration, original DB write or external call.
```

**TEST / FREEZE:** Üç rolde temel ekranlar + her modül giriş ekranı; iki dil; hover ve logo; build. Onaylı commit SHA'sını not et. Yeni 59 screenshot üretmek zorunlu değil; gerekirse yalnızca login, admin shell, öğrenci detail, öğretmen ve modül başlıklarından 5–8 EN örneği private arşive al. Demo orijinal kaynak view/resource ve audit D-ID'lerini kullanacak.  
**COMMIT:** `R2.3-Polish bilingual screens and media references`  
**HANDOFF:** R2 bitiş SHA + known issues + EN terminology. D0 için yeni session.

---

# PART B — D · Ayrı Interactive Demo

**🔴 SEN OKU — kapsam sabit:** Audit §19'daki Recommended High-Fidelity. P0 ekranları ve anlamlı P1 derinliği; önemli sidebar menüleri, detail, tab, modal, form, tablo, filtre, grafikler gerçekten kullanılabilir. P2 yalnızca ortak bileşenle ucuzsa; P3 yok. Gerçek DB yok, gerçek login yok, canlı AI yok. Örnek veriler tamamen kurgusal. EN varsayılan; TR altyapısı hazır olsun, eksiksiz TR demo ancak maliyeti düşükse/ayrı karar. Gerçek uygulamada TR zorunlu. Simüle işlemler görünür ve resetlenebilir. Kısıtlı işlemlerde açıklama + Request Live Access. Sadece görsellerden ibaret vitrin istemiyoruz.

**MANUEL — bir kez:** GitHub'da `lopix-tech-university-sis-demo` adlı boş private repo oluştur (önerilen; mevcutsa doğrula). Clone: `C:\lopix\ltu-sis-demo`. Remote `origin` ve branch `main` doğrula. Ana repo'yu clone edip history'yi taşımak yok. Ana repo read-only referans olarak ayrı erişilebilir olsun. Audit ve screenshot'ları public build root'una kopyalama. Yayın hakkı henüz belirsizse bağımsız yazılmış bileşen/placeholder kullan; onaylanmamış employer kodu/artı dışarı taşıma. Public release'ten önce hakları netleştir.

### D görevleri için session başlangıcı (ilk D promptuna ve yeni D session'a ekle)

```text
Implement ONLY in C:\lopix\ltu-sis-demo, an independent static frontend repository. Read C:\lopix\ltu-sis and the private audit/reference directory as read-only evidence; pin the owner's verified post-R2 baseline SHA. Never modify the live application, its Git state, configs or database. Do not import the original Git history or copy private screenshots, records, credentials, RAG, logs, SQL, archives, operational JS or source wholesale. Reuse only explicitly cleared presentation assets/code, otherwise implement independent equivalents. Keep the audit's 65-route and 70-state inventory as the scope map, not a requirement to implement every route. Use English-first, shared typed fictional fixtures, one route manifest and a resettable session-memory store. Direct links, browser back/forward, role switching and no-backend-network behavior are essential. Clearly label demo/simulated states. No actual sign-in, API, SQL, SignalR, Notion, privileged calls or real passwords. Use one design system and small reusable components. Avoid heavy libraries or repeated work. Do not stage, commit, push or deploy. Report files changed, verified checks and blockers.
```

## D0 — Foundation

### D0.1 — Static architecture and vertical slice

**Reasoning: Extra High · GPT-6.2 / Opus · demo repo**

```text
D0.1 — Bootstrap the independent demo from the approved source baseline. Read DEMO_AUDIT_REPORT §§8–11, 16 and current English shared layout. Choose Astro static output with a small Preact/TypeScript client shell if supported by a brief proof of concept; use a different lightweight approach only with a clear reason. Build a minimal route manifest for the public entry and three role areas, English paths, 404 and record-ID routing strategy. Prototype one linked student selection → advisor decision → student schedule round trip with tiny fictional state, including back/forward, direct URL refresh, role switching and explicit reset. Hard reload may reset transient changes; document the contract. If multiple Astro pages cannot preserve state reliably, use a single persistent client shell under /demo/ with prebuilt route wrappers or compatible static fallback; do not introduce a server. Set up one package manager/lockfile, lint/type/build/test commands and a narrow .gitignore. No private source or real records. Keep the prototype minimal; establish architecture and acceptance evidence, not polished pages. Report chosen router/state approach and actual checks.
```

**TEST:** `build` başarılı; üç rol arasında geçiş, direct link, back/refresh, reset, no backend requests.  
**COMMIT:** `D0.1-Set up static demo foundation`

### D0.2 — Shared fictional data and contracts

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D0.2 — Replace the spike fixtures with one deterministic typed academic dataset based on audit §10. Aim for 12 fictional students, four instructors (three active, one inactive), two faculties, three departments, four terms, about 12 courses and 16–20 offerings. Use synthetic IDs and reserved example email domains; never import names, addresses, counts or grades from the original database or screenshots. Normalize people, advisor assignments, courses/offerings/meetings, selections/decisions, assessment components, draft/published scores, attempts and term summaries. Keep ECTS separate from credits. Include two-page roster at size 10, pending/approved/rejected, active/inactive, closed/open window examples, full/conflict/retake, a main student/advisor pair and an alternate record. Use derived metrics and coherent relationships; no claim of real system scale. Expose a small typed local adapter/selector API and resettable mutations for the linked workflow. Add tests for referential integrity, two-page list, role scopes, selection/decision propagation, draft versus published grades and reset. Avoid rebuilding the full academic engine; document illustrative rule assumptions. Prepare one EN terminology dictionary with optional TR support structure, not mandatory second-language copy yet.
```

**TEST:** Fixture/selector testleri; aynı öğrenci/öğretmen/ders bütün ekranlarda aynı; reset.  
**COMMIT:** `D0.2-Create shared academic demo data`  
**HANDOFF:** route/state/fixture contracts.

## D1 — Entry and shared interface

### D1.1 — Login-style public entry

**Reasoning: Medium · GPT-6.2 / Sonnet veya Opus · demo repo**

```text
D1.1 — Reproduce the English LTU login visual identity using approved assets and audit D01 plus the post-R2 view: burgundy gradient, centered white card, LTU crest, supporting logos and footer. Integrate Explore Interactive Demo as a clear account-free entry, with Admin/Student/Instructor choice; Sign In points only to an approved protected live hostname or honest unavailable state; Request Live Access uses a configurable approved destination or unavailable state. Do not collect passwords, implement fake CAPTCHA or create misleading login fields. Explain fictional data and restricted operations concisely. Keep layout visually close to the original, mobile-friendly, keyboard-accessible and reduced-motion aware. Use only owner-cleared optimized logos. Do not invent contact endpoints or deploy.
```

**TEST:** Login görünümü, 3 rol erişimi, hiçbir formda gerçek şifre istenmiyor.  
**COMMIT:** `D1.1-Build LTU demo entry page`

### D1.2 — Role shell and reusable UI

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D1.2 — Implement the shared academic shell matching audit §5 and D02/D37/D50: dark expanded/mini sidebar, burgundy active item, grouped role navigation, top-right role/account control, footer and responsive drawer. Keep active parent highlighting on detail routes, meaningful breadcrumbs/back links, demo label and reset. Create lightweight reusable table/filter/sort/pagination, cards, status chips, forms, modal/confirmation, toast, tabs, chart wrapper and timetable primitives based on approved styles or independent equivalents. Include focus/escape, keyboard labels, horizontal table containment and chart text summaries. Wire all P0/P1 route entries through the manifest; unimplemented entries must be clearly pending in development, not silently dead in final. Keep one dictionary and no duplicate design systems. Use placeholder role homes only until D2/D3.
```

**TEST:** Desktop/sidebar mini, mobil drawer, klavye, role switch/reset; ortak UI örneği.  
**COMMIT:** `D1.2-Build shared role navigation and components`  
**HANDOFF:** shell/layout/component APIs, route manifest, source SHA.

## D2 — Admin replica

### D2.1 — Admin overview and academic lists

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D2.1 — Implement the Admin overview and core list surfaces using audit §8 rows 9, 10, 14, 17, 24 and D02–D11/D15. Reproduce the term/window alert, five KPI cards, quick actions, faculty bar chart, selection donut, pending previews and activity list. Add term settings, faculty/department and course catalog lists with actual tabs, search, filters, sort, status/capacity indicators and navigation to planned detail/form routes. Derive all counts from shared fixtures. Keep restricted status/window writes visible with contextual live-access explanation or a documented local-only demonstration; no API. Do not create new one-off table frameworks. Match the English live layout rather than inventing a generic dashboard. Verify links, empty states and chart lifecycle.
```

**TEST:** Dashboard → liste; filtre, grafik tooltip, aktif/pasif; bekleyen detay linkleri sonraki görevde tamamlanır.  
**COMMIT:** `D2.1-Add admin dashboard and academic lists`

### D2.2 — Student and instructor management

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D2.2 — Implement admin student/instructor rosters, detail routes and representative create/edit screens (audit §8 rows 20–23, 28–33; D12–D14/D17–D20). Two-page student roster, realistic search/filter/sort and row links must work. Each fictional record resolves to coherent profile, advisor link, department, academic status, GPA/outcome charts, course/history/retake or teaching/advisee/schedule tabs. Reuse selectors and shared components, not screenshots. Add visible forms with valid dependent controls, prefilled edit, client validation and confirmation. Account creation, actual deletion/status changes and real saves are restricted or clearly temporary; never misrepresent hiding a row as deletion. Link admin academic and selection-management views to the shared state contract; D3 will finish the common approval interaction. Preserve detail depth and visual hierarchy. No public/private source data transfer.
```

**TEST:** 2 sayfa; öğrenci ve öğretmen detail; danışman bağlantısı; tab, add/edit form, kısıtlı Save; geri navigasyon.  
**COMMIT:** `D2.2-Add student and instructor management screens`

### D2.3 — Admin forms and academic operations

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D2.3 — Complete the relevant admin depth from audit §8 rows 11–19, 25–27, 33–35: representative term/faculty/department/course forms, assessment component editor with local row/weight validation, graduation audit with detail links, System Activity with fictional filterable event/detail modal, grade-management list and reopen/recalculate preview. Prioritize P1 and inexpensive shared P2 forms; do not expand to every rare admin branch. Use the real layout and existing component library. Restrict actual data mutations, private export and production grade overrides; allow fixture-only form previews or a resettable sample where useful. Finish all admin menu/quick-action links either as functional screens or contextual live-access restrictions. Check route manifest coverage and report deliberate exclusions.
```

**TEST:** Form açılıyor, doğrulama/assessment %100, log modal, mezuniyet detayı, not yönetimi.  
**COMMIT:** `D2.3-Complete admin forms and academic operations`  
**HANDOFF:** Admin coverage, unfinished shared D3 interactions.

## D3 — Student, instructor and academic journeys

### D3.1 — Student overview, selection and timetable

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D3.1 — Build student overview, Course Selection, Selected Courses and Weekly Schedule from audit §8 rows 36–39 and D37–D42. Preserve purple hero, GPA/credit cards, calendar, credit meter, status badges, capacity, retake filter and schedule tiles. Use shared fixture state for one bounded selection/withdrawal journey and illustrative credit/window/capacity/conflict feedback. Keep rules explicitly demonstration-only, do not reproduce the entire server rule engine. Approvals and schedule must reflect the same selected courses, approved-only switch and derived totals. Support meaningful links, filters, toast/confirmation and reset. Keep the original view composition in English.
```

**TEST:** Öğrenci ders seç, pending görün, kredi barı değişsin; geçersiz örnek hata versin; timetable filtre.  
**COMMIT:** `D3.1-Add student course selection and schedule`

### D3.2 — Student academic records

**Reasoning: Medium/High · GPT-6.2 / Sonnet veya Opus · demo repo**

```text
D3.2 — Build My Grades with term and grade-component dialog, Transcript with GPA series and term tables, Course History with retake/all-attempt states, Graduation Status with progress and not-assessed criteria, My Advisor with decision history, and My Profile with deep links (audit §8 rows 40–45, D43–D49). Use the same student, term, published/draft and advisor data from D0/D3.1; keep academic outcomes consistent and label illustrative rules. Preserve the source's distinct charts and badges. Any example print output is fixture-only and explicitly demo; do not generate official records or collect personal info. Ensure all student sidebar destinations and nested links work.
```

**TEST:** Not detay modalı, dönem filtresi, transkript, mezuniyet, danışman ve profil bağlantıları.  
**COMMIT:** `D3.2-Add student academic record screens`

### D3.3 — Instructor and advisor workflow

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D3.3 — Build instructor overview, roster tabs, Advisees, Approval Panel, Advisee Academic Status, Advisee Schedule, Decision History and instructor profile from audit §8 rows 46–52 and D50–D55/D59. Preserve blue dashboard and existing detail hierarchy. Reuse academic/timetable/profile components where suitable. Implement the linked demo selection → advisor approve/reject with reason → student schedule and decision history; scope records to the chosen fictional advisor and keep status/counts consistent after role switch. Support a bounded bulk example if straightforward. Complete the admin variant of selection management with clearly labeled demo boundaries. No real authorization or backend operations; role mode is local viewing only. Test role transitions, back/forward and reset.
```

**TEST:** Öğrencide seçim → öğretmende onay/ret → öğrenciye dön → sonuç/karar geçmişi; admin aynı veriyi görüyor.  
**COMMIT:** `D3.3-Connect advisor approval and student views`

### D3.4 — Grade entry and teaching schedule

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D3.4 — Implement shared admin/instructor grade-entry course list, worksheet, draft preview, seal preview dialog and teaching timetable (audit §8 rows 53–55, D22–D25/D56–D58). Preserve the original role-dependent selector, component weights, incomplete-score examples, draft versus published state and read-only sealed presentation. Provide a bounded illustrative save/publish walkthrough with local resettable state, or restrict final production sealing and show a scripted published example. If a local sample is published, the corresponding student grades/transcript must reflect it consistently. Validate numeric input and weighted display, keep assumptions explicit, and never claim official grades or write to the backend. Complete the remaining academic route links.
```

**TEST:** Not input, ağırlık preview, eksik not uyarısı, seal modal, timetable; publish örneği ve öğrenci görünümü tutarlı.  
**COMMIT:** `D3.4-Add grading and teaching timetable demo`  
**HANDOFF:** academic flows coverage, fixture contract, remaining demo gaps.

## D4 — Module showcases

### D4.1 — YEDA

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D4.1 — Replicate YEDA gateway/welcome and navy assistant overlay/telemetry drawer using audit §12 and D26–D30/H05–H06, plus the English live UI. Use credential-free entry and current local role continuation. Provide clickable prompt suggestions, typed matching of a few supported example questions, scripted English responses, loading/empty states, clear/minimize, local session summary and fictional telemetry events with pause/clear/expand. Show public-safe authored source labels; never copy private RAG or raw logs. Clearly mark simulated responses and provide a helpful fallback for unknown input. Use only cleared robot still/video, lazy-load motion and respect reduced motion. No microphone, model API, polling, real request capture or Notion export. Match actual visual style and keep the shell integration lightweight.
```

**TEST:** Gateway → overlay → soru/cevap → telemetry detail → minimize/clear/reset.  
**COMMIT:** `D4.1-Add interactive YEDA showcase`

### D4.2 — YAZA

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D4.2 — Replicate YAZA gateway, terminal console, proposal/approval, sandbox and history presentation using audit §13 and D31–D33/H07. Implement a small local state machine for a fictional credit-limit change: known prompt, current/proposed values, allowed range, impact and risk, written approval preview, temporary sandbox timer/banner and linked student credit display, cancel/expire/rollback and reset. Include a safe unsupported-input example. Keep production promotion/rollback restricted with Request Live Access; distinguish simulated authorization and temporary values from actual settings. Preserve terminal aesthetic and relevant controls. Do not copy the production catalog/command dispatcher or invoke model, SQL, API, background cleanup or privileged operations. Use the shared demo fixture overlay and no duplicate academic state.
```

**TEST:** Öneri → onay → sandbox → öğrenci kredi görünümü → rollback/reset; gerçek istek yok.  
**COMMIT:** `D4.2-Add YAZA sandbox walkthrough`

### D4.3 — YORA

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D4.3 — Replicate YORA's transition and command center from audit §14 and D34–D36/H08–H09. Preserve midnight grid, metric cards, sparklines/charts, scenario panels, commentary, event stream and report overlay. Implement one bounded synthetic playback with deterministic timeline, ready/running/paused/completed/reset states, rolling charts and an authored closing report. Label metrics as illustrative; do not reuse unverified benchmark claims or raw reports. Use cleared recorded evidence only if explicitly approved and provenance/units are documented. Use approved skippable motion or safe poster; lazy-load media and chart code. Retain mobile pairing/infrastructure validation as contextual restricted affordances, not executable controls. No actual load/security scenarios, SignalR, SQL, AI or report-publishing calls.
```

**TEST:** Ready → play/pause → chart/event feed → report → reset; modülden çıkınca timer duruyor.  
**COMMIT:** `D4.3-Add YORA simulation playback`  
**HANDOFF:** module state contracts and coverage.

## D5 — Demo verification and release candidate

### D5.1 — Integrated visual and functional pass

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D5.1 — Verify the completed recommended high-fidelity demo against the post-R2 English reference and DEMO_AUDIT_REPORT §§5–8, 19. This is a targeted acceptance pass, not a new 68-image audit. Use the existing route/state inventory to check all P0 and agreed P1 destinations, nested links, forms, chart tooltips, role switching, selection/approval/schedule and draft/published examples, three module walkthroughs, reset, direct-link refresh, back/forward and 404. Run build/type/tests and representative desktop/mobile/keyboard checks with available tooling. Repair only verified demo defects, missing essential routes, misleading states, layout overflows and dead controls. Check that restricted operations have contextual explanations and real live-access link is not fabricated. Keep optional P2/TR copy out unless owner already approved. Record actual versus NOT RUN checks and deliberate exclusions. No live app edits.
```

**TEST:** Bir admin, öğrenci, öğretmen gezintisi; üç modül; mobil; reset; gizli pencere ve direct link.  
**COMMIT:** `D5.1-Verify demo navigation and workflows`

### D5.2 — Static release artifact

**🔴 MANUEL:** Demo hostname ve request channel kararını ver; izinli asset/kod listesi ve kurgusal veriyi onayla. Cloudflare hesabına bağlantı/publish henüz yapma. Gerçek site offline iken de demo çalışmalı.

**Reasoning: High · GPT-6.2 / Opus · demo repo**

```text
D5.2 — Prepare a standalone static release artifact and minimal technical hosting configuration for the approved Cloudflare Pages plan. Verify current official Astro/Cloudflare deployment requirements if needed. Optimize approved logos/media, lazy-load modules/charts, measure initial transferred bytes and eliminate unnecessary preload. Ensure static routing/deep links and 404 are correct. Use an explicit release allowlist: generated HTML/CSS/JS, approved fonts/icons/assets, synthetic fixtures and required license notices only. Scan built output including source maps for secrets, private records, raw screenshots/logs/SQL, employer domains, live backend endpoints and unapproved code/assets. Verify browser network during all role/module flows shows no live API, SignalR or external provider requests. Deliberate approved live-access navigation is separate. Set compatible restrictive headers/CSP where supported and document build command/output dir, approved domains and rollback procedure. Do not configure account, DNS, GitHub integration or deploy. Report actual build/artifact checks, unverified rights and release blockers. No README narrative or case study.
```

**TEST:** `dist` standalone serve; backend kapalıyken bütün demo; Network; 404/deep links; bundle ve logo/media yükü. Yayın izni yoksa HOLD.  
**COMMIT:** `D5.2-Prepare static demo release build`  
**HANDOFF:** demo SHA, build/output, public-safe asset list, release gate, approved/unknown URLs.

---

# PART C — R3 · Teknik final, entegrasyon ve güvenli yayın

**🔴 SEN OKU:** Demo release adayı hazır. Ana sistemde yeni özellik yok. R3.1–R3.2 yalnızca gerçek yayın engellerine odaklanır. Haklar/güvenlik çözülemezse public demo veya canlı erişim ayrı ayrı HOLD olabilir; lokal portföy adayı yine korunur. Asıl uygulama private kalır. Public source repo zorunlu değil.

## R3.1 — Targeted live readiness and approved boundaries

**Reasoning: High · GPT-6.2 / Opus · ana repo**

```text
R3.1 — Recheck only current external-access blockers from DEMO_AUDIT_REPORT §§17–18, not the whole system. Inspect credential containment status, Home/AyarTest and DevSandbox, YoraHub/direct routes, YazaSandbox/gateway access, mobile gates, object ownership, CSRF, GET mutations, HTTPS/cookie defaults and log4net target versus EntityClient. Review the observed OWIN advisory and current package/binding constraints using authoritative advisories. Verify missing Content/Release transform issues as applicable. Propose the smallest compatible protected-evaluation changes with exact paths, rationale and likely regression impact. Separate presentation/config fixes from authorization/dependency behavior changes. Design an isolated IIS publish + fictional/cleared evaluation DB, restricted visitor accounts and disabled privileged operations/provider exports by default; do not modify original DB or expose origin. No code edits beyond an explicitly requested safe report, no provider calls, no deployment, no bulk upgrades. Return a compact MUST BEFORE LIVE / OPTIONAL / NOT VERIFIED list and approved-patch placeholders for R3.2. Do not write another long audit.
```

**MANUEL / KARAR:** Yalnız canlı dış erişim için gerekli patch listesini onayla. Mevcut backend'i koru. Dış erişim gerekmiyorsa canlı yayını erteleyebilirsin.  
**COMMIT:** `R3.1-Checkpoint live readiness review` *(salt okunur görev: boş checkpoint ancak istersen; raporu private tut).* 

## R3.2 — Minimal approved hardening and staging

**🔴 MANUEL:** Orijinal DB yedeği doğrula. Ayrı publish dizini, ayrı IIS worker, ayrı test DB/log hedefi ve erişim politikası hazırla; izinli fictional veri veya doğrulanmış anonim kopya. `[APPROVED PATCHES]` kısmına sadece onayladıklarını yaz. Gerekli güvenlik düzeltmesi backend'i etkiliyorsa ayrı diff ve test; owner onayı olmadan genişletme.

**Reasoning: High / Extra High · GPT-6.2 / Opus · ana repo**

```text
R3.2 — Apply only the owner-approved minimal live-readiness changes: [APPROVED PATCHES]. Preserve the original MVC/EF architecture, DB schema, academic algorithms, modules and existing local-owner behavior. Use staged evaluation settings, safe tracked defaults and environment-managed secrets. Block or strictly authorize diagnostics, direct module/hub operations and visitor privileged actions as approved. Address compatible targeted dependency/security fixes only if approved; no framework migration or broad update. Ensure separate evaluation DB and logging targets, safe publish settings and no original DB writes. Validate allowed/denied role and direct-route boundaries, HTTPS/cookies/session and relevant regression paths on the explicitly approved isolated test environment; use non-mutating checks otherwise and mark write tests NOT RUN. External calls disabled unless explicitly approved with safe data. Provide a short operator checklist for Tunnel/Access, allowlist, expiry/revocation and origin bypass checks; no account/DNS/tunnel changes or exposure. HOLD if any critical access blocker remains.
```

**TEST:** Yerel build/publish; owner login, kısıtlı visitor role/direct route/hub; isolated test DB üzerinde onaylı kısa academic smoke test. Orijinal DB untouched.  
**COMMIT:** `R3.2-Harden isolated live evaluation access`

## R3.3 — Connect live application and demo

**Reasoning: Medium · GPT-6.2 / Sonnet veya Opus · ana repo**

```text
R3.3 — Integrate only approved navigation between the live LTU SIS login and the separate static demo. Preserve the existing real login/authentication, EN/TR selectors, card and logos. Add a compact Explore Interactive Demo link and concise localized explanation; use the exact owner-approved HTTPS demo destination. Do not embed the demo source or static credentials in the MVC repo. Keep Request Live Access optional and use only an approved intake destination. If the demo URL is not yet approved, use configurable disabled/unavailable behavior rather than inventing a live link. Do not alter real authentication, create accounts, change DNS or deploy. Verify both locales and link behavior.
```

**TEST:** Live login eski gibi çalışıyor; EN/TR demo CTA; gerçek şifre yalnızca gerçek korumalı login'de. Demo Sign In hedefi hazırsa karşılıklı link; aksi halde açıkça unavailable.  
**COMMIT:** `R3.3-Link live application to interactive demo`

## R3.4 — Repository cleanup inventory and approved removal

**🔴 MANUEL:** Bu aşamada genel temizlik. Eski agent dosyaları, tarihi SQL/dump, raporlar, arşiv, duplicate views, binary ve screenshot'lar önce liste ve yedek. Kendi manuel kontrolünü de yap. Git geçmişini yeniden yazma; private history'yi koru. Kamuya açılması gereken source olursa ayrı izinli temiz repo/export kararı gerekir.

**Reasoning: High · GPT-6.2 / Opus · ana repo**

```text
R3.4 — Inventory current tracked/untracked/ignored files using prior audits as a shortlist. Classify KEEP, PRIVATE ARCHIVE, VERIFIED DISPOSABLE and REVIEW. Include old agent instructions/history, duplicate root Views, temporary files, cloudflared.exe/vscode_cli.zip, SQL dumps/backups, old logos/QR, module reports/RAG and private reference screenshots. Check project references, actual runtime paths, build dependencies and licenses before proposing removal; SQL/RAG/media are not automatically junk. Do not expose contents or secrets. First return exact approved-removal candidates and paths for owner review; do not delete until the owner replies with an explicit list. Then apply only that list, preserving verified private backups and all needed runtime files. Narrowly update .gitignore; explain tracked files remain tracked unless explicitly removed from the current tree. No git clean/reset, history rewrite, branch deletion, staging or push. Build after approved removals and report remaining risks. Keep private audit/handbook outside release artifacts.
```

**TEST:** Onaylı liste dışı silme yok; arşiv doğrulandı; build/login/asset path. İkinci kısa onay mesajı aynı görev içindedir; ayrı prompt ailesi değil.  
**COMMIT:** `R3.4-Clean unused project files and local artifacts`

## R3.5 — Technical final verification

**🔴 MANUEL — SQL (isteğe bağlı, owner işi):** Eski mail domainlerini yeni marka ile güncellemek istiyorsan önce yedek, gerçek tablo/sütun doğrulaması, read-only SELECT ile eşleşen kayıtlar ve yeni adres çakışmaları. Sonra yalnızca onaylı transaction, etkilenen satır sayısı ve login ilişkisi kontrolü; sonuç doğruysa COMMIT, aksi halde ROLLBACK. Domain formatı ve uygulamadaki e-posta validation/provisioning kuralları uyumlu olmalı; gerçek kişilerin adresini izinsiz dışarı açma. SQL ifadelerini bu handbook'ta uydurmuyoruz; şema görülünce ayrı kısa manuel işlem. Akademik Türkçe kayıtlar korunur. Evaluation DB ayrı kurgusal/anonim kalır.

**Reasoning: High · GPT-6.2 / Opus · ana repo; demo read-only kontrolü**

```text
R3.5 — Perform the final targeted technical acceptance of LTU SIS after approved changes. Confirm current HEAD/status, clean restore/build and private publish output including Razor/media; check EN/TR login, three role navigation, representative details/forms/validation, academic data unchanged except explicitly owner-approved updates, and each module's entry and safe fallback. Use only the approved disposable evaluation DB for any write checks; do not run load or external AI calls unless separately authorized. Verify config templates and no new tracked secrets, private file exclusions, remaining advisories and release blockers. Review the independently verified demo release SHA/artifact read-only; do not modify the demo repo in this task. Report a compact technical release status with separate LOCAL PASS/PARTIAL/HOLD, STATIC PUBLIC READY/HOLD and PROTECTED LIVE READY/HOLD, actual results, limitations, unresolved issues and rollback SHAs. Do not write portfolio story, README narrative, new large audit or deploy. Preserve the original application and honest evidence.
```

**TEST:** Ana site EN/TR, üç rol, login, modüller, publish. Demo SHA ve artifact kontrolü. Owner onaylı erişim sınırları; eksik varsa HOLD.  
**COMMIT:** `R3.5-Finalize technical release checks` *(kod değişmediyse boş checkpoint seçeneği).* 

---

## 4. Yayın günü — MANUEL kapı (agent'a otomatik deployment yok)

**🔴 SEN OKU:** Teknik release hazır olması otomatik yayın izni anlamına gelmez. Demo ile live ayrı ayrı açılabilir. Demo live kapalıyken de eksiksiz gezilebilir.

- [ ] Demo repo private, Cloudflare Pages GitHub entegrasyonu yalnızca demo repo'yu görüyor; doğru branch/build command/output, deploy preview ve public artifact scan. `sis.lopix.dev` veya onaylı farklı adres; güncel Cloudflare yönergesini kontrol et. Yetkili owner deploy eder. Yayın hakları, fictional data, approved assets ve hiçbir private çıktı yok.
- [ ] Canlı erişim isteniyorsa ayrı IIS publish + isolated DB, doğru log target; TLS, secret rotation, permission checks tamam. Cloudflare Tunnel/Access deny-by-default, e-posta allowlist, kısa oturum, expiry/revocation, origin bypass yok; uygulamanın kendi auth/authorization'ı ikinci katman. Owner kontrollü aç/kapat. Orijinal dev DB ve debug host asla dışarı açılmaz. Ziyaretçi için gerçek operasyonlar kısıtlı. Bu kontroller geçmediyse canlı erişim kapalı.
- [ ] Static Sign In yalnız onaylı korumalı hostname'e gider; unavailable durum dürüst. Request Live Access onaylı kanalda minimum veri toplar, gereksiz kişisel veri/şifre yok. Gerçek erişim talebi uçtan uca kontrol edilir.
- [ ] R3.5 ve D5.2 checkpoint SHA'ları, actual PASS/NOT RUN ve rollback hedefleri kaydedildi. Public demo yalnızca onaylı build artifact; ana repo public yapılmaz. Gerekirse deploy rollback, kaynak commit'leri korunur. Git history rewrite bu planın parçası değil.

**Bitti:** Teknik olarak revize edilmiş LTU SIS + bağımsız interaktif demo + güvenli yayın kararı. README, portföy hikâyesi, geçmiş, video ve akademik sunum ayrı iş.
