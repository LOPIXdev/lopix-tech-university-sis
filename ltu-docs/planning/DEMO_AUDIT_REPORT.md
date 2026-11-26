# 1. Executive Summary

**LTU SIS technical and visual audit · 25 November 2026 · Internal planning document**

**COMPLETE for the read-only audit.** The current LTU SIS baseline is a single ASP.NET MVC 5 application with three academic roles and three integrated modules. Its recognizable UI, existing navigation and clearly bounded data contracts make a high-fidelity static replica feasible. The live application can retain its Windows, IIS, SQL Server, authentication and AI architecture.

**PROPOSED** Use Astro static output with browser-based interactions and a shared, typed fictional dataset. Prerender the public entry and route documents. Use a small client-side state store under the demo routes for cross-role workflows, and load charts and module-specific code where needed. Preserve the burgundy entry, dark role sidebar, distinct dashboards, academic detail screens and the visual identities of YEDA, YAZA and YORA. The recommended scope includes a linked student selection and advisor decision, grade-entry and publication previews, and all three module showcases.

**OBSERVED** The rebrand is visible in the current login and shared shell. Former marks remain in sampled YEDA and YORA media, and historical domains persist in captured data. The private history contains populated integration and gate credential fields, a database backup and SQL export, and internal module reports. Public demo publication needs rights clearance and an explicit artifact allowlist. Controlled live access has additional prerequisites, notably secret rotation, an isolated fictional database, diagnostic restrictions, and direct-route and hub authorization review.

# 2. Audit Scope and Evidence

| Evidence | Coverage and limits |
| --- | --- |
| Repository | `C:\lopix\ltu-sis`, branch `main`, full HEAD `ba66cef7089d5bfa55f2fb255e739295c0b66ace`. Inspected the working tree, tracked inventory, project metadata, selected source, and representative historical changes. Authenticated GitHub metadata and comparison confirmed private visibility and remote `main` identical to the local SHA. The remote commit query corroborated the recent baseline. Other remote branches were represented by local tracking refs. [Private repository](https://github.com/LOPIXdev/lopix-tech-university-sis) |
| Planning documents | Read `AUDIT_PHASE1_REPORT.md` at repository root and the available draft `Guide-REV/REV_HANDBOOK.md`, labeled v1.0, dated 24 November. The requested v1.1 filename was absent from the inspected workspace. The audit and handbook are historical evidence. |
| Screenshot references | **68 discovered and 68 visually inspected**. All 59 current desktop screenshots in `ltu-docs/demo-reference/` and all nine historical screenshots in `ltu-docs/temp-old/firs-v-ss/`. The historical files match the nine tracked `ltu-docs/firs-v-ss/` files in HEAD byte-for-byte and are counted once. Four supplied logo images, the YEDA avatar fallback, and three frames from each of seven WebM files were also inspected. |
| Screen accounting | **65 distinct routed screens** in §8. A route alias counts once. The three grade-entry views shared by Admin and Instructor count once each. Admin and advisor academic/approval screens count separately because they have separate routes and permission context. **40 distinct route patterns** are visible in the current images after normalizing query strings and record IDs. **70 secondary screens, dialogs and interaction-state groups** are indexed in §7. Crops, tabs and scrolled states do not add routed screens. |
| Verification method | Compared screenshots with controller view returns, Razor links, layouts and scripts. Read key names and presence only for secrets, without copying values. Inspected selected running-path boundaries in source, asset bytes and video metadata. Used official Astro, Cloudflare and vendor package references for planning. |
| UNVERIFIED | Fresh build, published output, direct-route runtime access, SQL contents, actual provider connectivity or credential validity, real simulation results and benchmark methodology, small-screen runtime behavior, remaining asset frames, QR destinations, rights to publish and hosting readiness. Historical refs were sampled. Raw reports, dumps, archive and chat contents were outside disclosure scope. |

**Evidence labels** OBSERVED means directly inspected. INFERRED means an interpretation or expected behavior that requires verification. PROPOSED means a future design choice. UNVERIFIED means the check was outside the audit or evidence was unavailable. Source-derived screen states in §7 are intentionally identified as such even when their parent was captured.

The pre-existing worktree had nine tracked historical PNG deletions and untracked `demo-reference/` and `temp-old/` directories. The new report is the audit deliverable. Application files, screenshots, settings, database, Git index and history were left as found. No app workflows, dependency install, build/publish, external AI request, commit, push or deployment ran.

# 3. Repository History and Current Baseline

| Stage | Evidence | Portfolio case-study angle |
| --- | --- | --- |
| Original internship, August 2026 | Initial commit `86ac05d` on 13 August. `c753774` on 30 August closes a YEDA development stage. YAZA module work appears on 30 August through 1 September, including `ae88904`, `f8fa74e` and `adc164d`. | Explain the progression from a student information system to a separate observation and configuration layer. Describe the internship provenance accurately and seek clearance for any employer-derived detail. |
| Academic hardening and simulation, early September | Enrollment and grade service changes appear in the `af066bd` to `878a59e` sample. YORA work spans `18ed4f7` to `6c460af`, with shadow data and a command-center workflow. | Case studies can cover transactional enrollment, grade lifecycle, and observable simulation using cleared evidence. |
| Interaction and profile refinement, 7–9 September | `504663c` admin dashboard, `6be8ddb` admin student detail, `5f3668b` academic detail, `fc048c9` student dashboard, `2b22a95` instructor dashboard and `703129d` YEDA gateway. | Show how detailed role journeys and action pathways grew around the existing services. |
| Migration and LTU rebrand, November | `eebb1a0` imported historical artifacts. `b4d9bc3` is R0 migration, reconnect and solution rename. `ba66cef` is R1.1, touching login, shell, home, module text/personas, favicon and LTU logo assets. The GitHub baseline agrees. | Present LOPIX Tech University as the fictional portfolio identity of this revision. Distinguish delivered rebrand work from future localization, access hardening and demo implementation. |
| Portfolio finalization and demo | Proposed in the owner brief. The previous handbook's public showcase chapter predates the interactive scope in this audit. | Present the independent demo as a planned frontend deliverable with explicitly fictional data and scripted module states. |

HEAD contains 598 tracked paths. They include one web project, separate module controller/view/script trees, `DbScripts/`, two root-level Razor copies outside the web project, historical notes, database artifacts and tooling binaries. `OBSbbs` remains the assembly and namespace. Rename its internal identifiers only if a later migration has a concrete benefit.

# 4. Current System Architecture

| Layer | Observed implementation | Demo boundary |
| --- | --- | --- |
| Host and MVC | `LTU.SIS.slnx` → `OBSbbs/LTU.SIS.csproj`, classic System.Web web application, .NET Framework 4.7.2, MVC 5.2.9, Razor 3.2.9. `Global.asax.cs` registers areas, MVC routes, filters, bundles, logging and module bootstraps. `App_Start/RouteConfig.cs` uses `{controller}/{action}/{id}`, default `Hesap/Giris`. YAZA prepends its console and sandbox routes. Module views may resolve via explicit paths or custom engines. | Render equivalent markup from static templates and typed screen models. Keep role and route metadata in one demo manifest. |
| Authentication and navigation | `HesapController` handles challenge, password validation, throttling/lockout, Forms Authentication and logout. `BaseController` checks session and periodically checks account activity. `RolYetkiAttribute` gates controllers by session role. Ownership is checked in relevant actions and services. `_NavbarPartial.cshtml` branches by role, and `_Layout.cshtml` renders the account menu. | Role selection is a local viewing mode. Use three explicit demo homes and a shared shell. All fixtures are public by design. |
| Data | EF6 6.5.2 Database First `Models/Entity/Model1.edmx`, generated `Model1.Context.cs`, `DersSecimDBEntities`. Entities cover user/role, faculty, department, student, instructor, term, course, slot, selection, assessment, scores/results, summaries and logs. `Models/ViewModels/` defines dashboard, timetable, transcript, selection, grading, profile and graduation projections. SQL Server-specific locking and transactional capacity changes occur in `DersSecimServisi` and `OnayServisi`. | Use a small normalized fictional data model and selectors. Keep server concurrency, SQL procedures and official GPA/publishing semantics outside the replica. |
| Academic workflows | Admin services power dashboards and CRUD. `DersSecimServisi`, `KrediLimitiServisi`, `OnayServisi` and timetable services coordinate enrollment · `NotServisi`, `HarfNotuServisi`, `GnoServisi`, `TranskriptServisi`, `DersGecmisiServisi` and `MezuniyetServisi` serve grades and progress. | Preserve real choices, relationships and messages with a bounded set of example decisions and calculated display values. |
| Rendering and frontend | `Views/Shared/_Layout`, `_NavbarPartial`, `_MesajPartial` and `_OnayModal`, plus per-feature Razor with inline CSS/JS. Core layout loads Bootstrap 4.6.2, jQuery 3.7.0, jQuery Validation 1.19.5 and unobtrusive validation. Local Popper and page-specific Chart.js 4.4.1 are available. Bootstrap 5.2.3 ESM is present in the tree and YAZA gateway references Bootstrap 5.3.3 from a CDN. `BundleConfig` declares legacy bundles and disables optimization. | Reuse approved CSS, icons and chart presentation and adapt the Bootstrap behaviors in use. The demo build supplies all needed assets itself. |
| Request and state contracts | `Scripts/site.js` sends MVC AJAX with anti-forgery tokens and reload/redirect/error behavior. Razor injects selectors, URLs, HTML, model values and chart JSON. Local behaviors include sidebar state, dropdowns, table filters/sorts, calendars, form rows and print. Server work includes uniqueness, advisor lookups, live capacity refresh, approval, grade preview and log detail. | Use local data adapters behind controls and avoid retaining MVC forms, route strings as network targets, tokens, or session fields. |
| YEDA | Global `TelemetryAttribute` captures masked request events in a per-session buffer. Gate/role placement in `YedaGatewayController`, MVC host partial, polling, AI Q&A and session summaries via `YedaController`. `DataFusionService` and `RagIndexService` add academic/log context and ranked local Markdown passages. Gemini/Anthropic adapters and optional Notion output. | Preserve gateway, welcome, overlay and drawer. Drive them with fictional browser events and a shared, public-safe response set. |
| YAZA | `YazaBootstrap` checks SQL catalog readiness. `YazaGatewayController` and `YazaAgentController` split gate/history from intent and proposal lifecycle. `YazaKatalog`, `YazaCozumleyici`, `YazaBridge`, sandbox state, audit and rollback connect local/optional Gemini parsing to catalogued configuration. | Use a fixed local state machine and a single illustrative configuration scenario. |
| YORA | `YoraController`, `YoraKumandaController`, `YoraKosuServisi`, `YoraSenaryoMotoru` and shadow-schema SQL drive runs. `Startup.cs` maps SignalR when enabled. `YoraHub`, publisher, telemetry and log services deliver state, metrics and events. Report packages, local/optional AI commentary, and optional Notion publication. | Use one deterministic playback clock and a fictional report. Exclude operational controls and transport. |

# 5. Visual Audit and Design System

| Pattern | OBSERVED | PROPOSED reproduction and verification |
| --- | --- | --- |
| Entry | D01 shows a deep burgundy-to-charcoal gradient, rounded white card, crest lockup, field icons, supporting LOPIX marks and low-set footer. `Giris.cshtml` owns its styles. H01 shows the same structure before the rebrand. | Keep composition and visual proportions. Give the protected sign-in link the familiar burgundy treatment and provide a prominent demo entry within the card. Compare at desktop and mobile sizes. |
| Academic shell | Fixed charcoal sidebar with crest, grouped icon-and-label entries, active burgundy inset, scroll cue and copyright. White title/header with account dropdown. Pale main canvas and footer. `Content/Site.css` defines 256 px expanded and 72 px mini at CSS scale, a mobile drawer below 992 px, and sidebar reduced-motion rules. D02–D25, D37–D59 show the same shell. | Preserve the visual hierarchy and active parent while nested. Reproduce mini and drawer states, focus return, escape, scroll containment and keyboard access to icon-only links. |
| Colors, type and spacing | `Site.css` sets burgundy `#8B1E28`, red `#C0222D`, charcoal `#17171A` for the sidebar and a Segoe UI/system stack. Student hero uses purple, instructor hero blue. Dashboards use generous card gutters, subtle shadows and light separators and more saturated semantic accents. Terminal interfaces use a system monospace stack. | Lift scoped tokens and spacing. Check English line lengths and contrast on muted text and chips. Prefer system fonts. |
| Cards and charts | Oversized tabular metrics, icon tiles, colored top rules, wave accents and progress bars. Admin bars/donut and support panels, profile occupancy and outcomes, paired GPA lines and threshold, YORA sparklines/two live-style charts. Hover examples in D14 and D38. | Preserve Chart.js configurations where safe. Give charts a readable data summary and keyboard-equivalent data access. Retain distinct empty/ready charts and data states. |
| Grid, forms and dialogs | Sticky light table headings, status chips, typography hierarchy, filters, switches, visual delete affordances, page selectors, tinted timetable cards and darker headers on grade/assessment forms. Source defines Bootstrap dialogs, dismissible toasts and modal loading for grade/seal/log views. | Use descriptive control labels, visible validation, responsive horizontal containment or corresponding card layout, and consistent modal focus/escape behavior. Preserve dangerous-action affordances with contextual restriction only where relevant. |
| Module skins | YEDA navy glass-like panels, cyan bubbles, coral primary action and telemetry drawer. YAZA charcoal terminal, green send, blue/amber step and status accents. YORA midnight grid, dense framed panels and mint/red/amber operational signals. D34 and H08 show different stages of the same robot transition. | Preserve skins and module motion cues independently. Gate animation by visitor action, support reduced motion, and retain meaningful status text for loading, empty and complete states. |
| Responsive evidence | No current screenshot demonstrates a mobile viewport. D14, D29, D30, D33, D36 and D40 have cropped content and should be read as partial desktop evidence. D50 and D56–D58 also crop at least part of the right edge. Source includes mobile-specific roster markup and YORA has a distinct mobile control view. | Verify at a narrow phone, tablet breakpoint and wide desktop in the implementation phase. Check sticky positioning with the sandbox banner, chart labels, combined filter controls and horizontal table overflow. |

# 6. Screenshot Inventory

Current files are under `ltu-docs/demo-reference/`. Paths omit the local host and normalize record IDs. A dash identifies a crop with no visible address. Its parent is inferred from the adjacent capture and matching content. The source column maps each image to the view or host. The capture IDs also appear in §8 to link each image to proposed demo behavior. Treat screenshots as internal reference, including browser chrome, autofill, institutional records and timestamps. Replace all scene data with fictional content.

| ID | Filename | Role / module | Route | Source | Visual and interaction evidence | Publication concern |
| --- | --- | --- | --- | --- | --- | --- |
| D01 | Ekran görüntüsü 2026-11-25 212535.png | Entry | `/` | `OBSbbs/Views/Hesap/Giris.cshtml` | Burgundy gradient, centered crest/card, credentials, challenge, supporting marks and footer | Account autofill, browser chrome |
| D02 | Ekran görüntüsü 2026-11-25 212542.png | Admin | `/Admin/Index` | `OBSbbs/Views/Admin/Index.cshtml` | Top dashboard, term/window alert, five KPIs and linked quick actions | Aggregates, account avatar |
| D03 | Ekran görüntüsü 2026-11-25 212547.png | Admin | `/Admin/Index` | `OBSbbs/Views/Admin/Index.cshtml` | Scrolled quick actions, faculty bar chart and selection donut, preview headings | Aggregates |
| D04 | Ekran görüntüsü 2026-11-25 212558.png | Admin | `/Admin/Index` | `OBSbbs/Views/Admin/Index.cshtml` | Bottom scroll, pending selections, audit preview, shared footer | Student names/IDs and log events |
| D05 | Ekran görüntüsü 2026-11-25 212613.png | Admin | `/AdminDonem/Index` | `OBSbbs/Views/AdminDonem/Index.cshtml` | All terms tab, search, switches, closed-window badge, edit/window actions | Operational calendar |
| D06 | Ekran görüntüsü 2026-11-25 212619.png | Admin | `/AdminDonem/Index` | `OBSbbs/Views/AdminDonem/Index.cshtml` | Past terms and sticky table header after scroll | Operational calendar |
| D07 | Ekran görüntüsü 2026-11-25 212625.png | Admin | `/AdminDonem/Index` | `OBSbbs/Views/AdminDonem/Index.cshtml` | Active-only tab showing one row and expired window | Operational calendar |
| D08 | Ekran görüntüsü 2026-11-25 212630.png | Admin | `/AdminLog/Index` | `OBSbbs/Views/AdminLog/Index.cshtml` | Audit filters, status chips and report download beside inconsistent read-only copy | Accounts, timestamps, descriptions |
| D09 | Ekran görüntüsü 2026-11-25 212634.png | Admin | `/AdminLog/Index` | `OBSbbs/Views/AdminLog/Index.cshtml` | Scrolled heterogeneous events and security-test traces | Names, record/run IDs and raw log text |
| D10 | Ekran görüntüsü 2026-11-25 212641.png | Admin | `/AdminFakulte/Index` | `OBSbbs/Views/AdminFakulte/Index.cshtml` | Faculty type/count chips, status tabs/search, eligible delete control | Institutional catalog and IDs |
| D11 | Ekran görüntüsü 2026-11-25 212645.png | Admin | `/AdminBolum/Index` | `OBSbbs/Views/AdminBolum/Index.cshtml` | Faculty select, active/inactive tabs, student/course counts and status switches | Institutional catalog and IDs |
| D12 | Ekran görüntüsü 2026-11-25 212650.png | Admin | `/AdminOgretmen/Index` | `OBSbbs/Views/AdminOgretmen/Index.cshtml` | Sortable roster, search and status tabs, advisee/course counts and row actions | Staff names, numbers, legacy email domains |
| D13 | Ekran görüntüsü 2026-11-25 212655.png | Admin | `/AdminOgretmen/Detay/{id}` | `OBSbbs/Views/AdminOgretmen/Detay.cshtml` | Instructor profile, contact and course assignment, teaching KPIs, occupancy bars and cohort donut | Staff contact/identity and workload |
| D14 | Ekran görüntüsü 2026-11-25 212704.png | Admin | — (parent D13) | `OBSbbs/Views/AdminOgretmen/Detay.cshtml` | Cropped cohort donut with hovered slice and count/percent tooltip | Cohort counts |
| D15 | Ekran görüntüsü 2026-11-25 212721.png | Admin | `/AdminDers/Index` | `OBSbbs/Views/AdminDers/Index.cshtml` | Catalog, collapsed Filters, sortable headers, capacity bars, exam/edit/status controls | Instructor names, institutional courses and counts |
| D16 | Ekran görüntüsü 2026-11-25 212728.png | Admin | `/AdminDers/Sinavlar/{id}` | `OBSbbs/Views/AdminDers/Sinavlar.cshtml` | Assessment editor, type/date/room/weight rows, add/remove and valid total | Offering ID and rooms |
| D17 | Ekran görüntüsü 2026-11-25 212750.png | Admin | `/AdminOgrenci/Index` | `OBSbbs/Views/AdminOgrenci/Index.cshtml` | Roster tabs, collapsed filters, detail/academic/edit and lifecycle tools | Names, student numbers, advisers |
| D18 | Ekran görüntüsü 2026-11-25 212757.png | Admin | `/AdminOgrenci/Detay/{id}` | `OBSbbs/Views/AdminOgrenci/Detay.cshtml` | Profile, advisor link, transcript/selection actions, GPA series, result donut and progress | Identity and academic results |
| D19 | Ekran görüntüsü 2026-11-25 212808.png | Admin | `/AdminOgrenci/Akademik/{id}` | `OBSbbs/Views/Ogretmen/OgrenciAkademik.cshtml` | Academic header, ECTS progress and met/missing/unassessable criteria | Identity, GPA, graduation progress |
| D20 | Ekran görüntüsü 2026-11-25 212814.png | Admin | `/AdminOgrenci/Akademik/{id}` | `OBSbbs/Views/Ogretmen/OgrenciAkademik.cshtml` | Scrolled term transcript, GPA sparkline, green/amber/red grade outcomes | Course grades and academic history |
| D21 | Ekran görüntüsü 2026-11-25 212822.png | Admin | `/AdminOgrenci/MezuniyetDenetim?bolumId={id}` | `OBSbbs/Views/AdminOgrenci/MezuniyetDenetim.cshtml` | Department-filtered graduation audit, informational banner and detail links | Student identity and eligibility |
| D22 | Ekran görüntüsü 2026-11-25 212829.png | Admin | `/NotGiris/Derslerim` | `OBSbbs/Views/NotGiris/Derslerim.cshtml` | Term/search controls, grade-entry open and component-missing rows, timetable link | Offering and enrollment data |
| D23 | Ekran görüntüsü 2026-11-25 212835.png | Admin | `/NotGiris/Index?dersId={id}` | `OBSbbs/Views/NotGiris/Index.cshtml` | Blank score cells, draft notice, weighted preview, Save and Seal actions | Student roster and assessment details |
| D24 | Ekran görüntüsü 2026-11-25 212842.png | Admin | `/NotGiris/Program?donemId={id}&ogretmenId={id}` | `OBSbbs/Views/NotGiris/Program.cshtml` | Term/instructor selected, colored timetable, summary and Print | Instructor identity and scheduling |
| D25 | Ekran görüntüsü 2026-11-25 212910.png | Admin | `/AdminNot/Index?donemId={id}&durum=muhursuz` | `OBSbbs/Views/AdminNot/Index.cshtml` | Unsealed filter, component-missing badges, recalculation control | Instructor identity and grade operations |
| D26 | Ekran görüntüsü 2026-11-25 212915.png | Admin · YEDA | `/YedaGateway/Kapi` | `OBSbbs/Yeda/Views/Gateway/Kapi.cshtml` | Split robot gateway, access field with reveal and focused ring | Masked credential, verify robot artwork |
| D27 | Ekran görüntüsü 2026-11-25 212927.png | Admin · YEDA | `/YedaGateway/Index` | `OBSbbs/Yeda/Views/Gateway/Index.cshtml` | Welcome, current-role continuation and three capability cards | Account role context, verify robot artwork |
| D28 | Ekran görüntüsü 2026-11-25 212951.png | Admin · YEDA | `/Admin/Index` | `OBSbbs/Yeda/Views/Shared/_YedaHost.cshtml` | Chat overlay, suggested prompts, assistant reply, status/time, microphone/send/minimize/clear | Captured prompts/reply and timing |
| D29 | Ekran görüntüsü 2026-11-25 213019.png | Admin · YEDA | — (parent D28) | `OBSbbs/Yeda/Views/Shared/_YedaHost.cshtml` | Cropped follow-up chat with a claim about live API and one request | Original prompt/reply and request timings |
| D30 | Ekran görüntüsü 2026-11-25 213025.png | Admin · YEDA | — (parent D28) | `OBSbbs/Yeda/Views/Shared/_YedaHost.cshtml` | Cropped open telemetry drawer, single request, pause/clear/close and floating launcher | Session key and request details |
| D31 | Ekran görüntüsü 2026-11-25 213037.png | Admin · YAZA | `/yaza-konsol` | `OBSbbs/Yaza/Views/YazaGateway/Giris.cshtml` | Green monospace gateway and focused masked field | Masked gateway credential |
| D32 | Ekran görüntüsü 2026-11-25 213050.png | Admin · YAZA | `/yaza-konsol/Konsol` | `OBSbbs/Yaza/Views/YazaGateway/Konsol.cshtml` | Sandbox step active, proposal impact and technical accordion, permission cards, audit trail and command chips | Staff/session context, internal paths, configuration history |
| D33 | Ekran görüntüsü 2026-11-25 213053.png | Admin · YAZA | — (parent D32) | `OBSbbs/Yaza/Views/YazaGateway/Konsol.cshtml` | Cropped active test card, countdown, open sandbox/promote/cancel/cleanup affordances | Internal setting identifiers and historical values |
| D34 | Ekran görüntüsü 2026-11-25 213120.png | Admin · YORA | `/Yora/Gecis` | `OBSbbs/Yora/Views/Yora/Gecis.cshtml` | Robot loading transition, colored wordmark, progress and phase status | Former institutional crest on robot artwork |
| D35 | Ekran görüntüsü 2026-11-25 213130.png | Admin · YORA | `/Yora/Merkez` | `OBSbbs/Yora/Views/Yora/Merkez.cshtml` | Ready state, six empty KPIs, empty charts and streams, scenario/report controls | Internal controls and labels |
| D36 | Ekran görüntüsü 2026-11-25 213155.png | Admin · YORA | — (parent D35) | `OBSbbs/Yora/Views/Yora/Merkez.cshtml` | Running state with sparklines, series, local commentary, event feed and successful repeat-selection card | Student/offering IDs, raw operational events and unverified metrics |
| D37 | Ekran görüntüsü 2026-11-25 213220.png | Student | `/Ogrenci/Index` | `OBSbbs/Views/Ogrenci/Index.cshtml` | Purple dashboard, KPI cards, account dropdown and active YAZA test banner | Student/advisor identity, academic data and setting |
| D38 | Ekran görüntüsü 2026-11-25 213227.png | Student | `/Ogrenci/Index` | `OBSbbs/Views/Ogrenci/Index.cshtml` | Scrolled GPA tooltip, academic calendar and selection preview under sandbox banner | GPA, course selection and dates |
| D39 | Ekran görüntüsü 2026-11-25 213236.png | Student | `/OgrenciDers/Sec` | `OBSbbs/Views/OgrenciDers/Sec.cshtml` | Credit bar, bulk action, closed-window banner, retake filter and already-added row | Enrollment detail, rooms/times and setting |
| D40 | Ekran görüntüsü 2026-11-25 213239.png | Student | — (parent D39) | `OBSbbs/Views/OgrenciDers/Sec.cshtml` | Cropped dismissed-capable business-rule error toast after selection attempt | Original rule context and credit load |
| D41 | Ekran görüntüsü 2026-11-25 213252.png | Student | `/OgrenciDers/Secilenler` | `OBSbbs/Views/OgrenciDers/Secilenler.cshtml` | Selection totals, credit meter, pending and approved rows, no row action in capture | Relationships and enrollment dates |
| D42 | Ekran görüntüsü 2026-11-25 213302.png | Student | `/Ogrenci/Program` | `OBSbbs/Views/Ogrenci/Program.cshtml` | Term, approved-only checkbox, printable timetable with dashed pending tile | Scheduling and staff identities |
| D43 | Ekran görüntüsü 2026-11-25 213311.png | Student | `/Ogrenci/Notlarim?donemId={id}` | `OBSbbs/Views/Ogrenci/Notlarim.cshtml` | Historic term filter, GPA/credit KPIs, published grades and retake list | Grades and attempts |
| D44 | Ekran görüntüsü 2026-11-25 213316.png | Student | `/Ogrenci/Transkript` | `OBSbbs/Views/Ogrenci/Transkript.cshtml` | Scrolled two GPA curves and reference threshold above a term table | Grades and credit history |
| D45 | Ekran görüntüsü 2026-11-25 213322.png | Student | `/Ogrenci/DersGecmisim` | `OBSbbs/Views/Ogrenci/DersGecmisim.cshtml` | Course-level outcomes and all-attempts table, completed/retake badges | Academic record |
| D46 | Ekran görüntüsü 2026-11-25 213326.png | Student | `/Ogrenci/Mezuniyet` | `OBSbbs/Views/Ogrenci/Mezuniyet.cshtml` | Scrolled criteria and progress panels, ECTS fallback copy, missing courses | Progress and academic results |
| D47 | Ekran görüntüsü 2026-11-25 213330.png | Student | `/Ogrenci/Mezuniyet` | `OBSbbs/Views/Ogrenci/Mezuniyet.cshtml` | Top profile and informational threshold summary, same route as D46 | Identity and progression |
| D48 | Ekran görüntüsü 2026-11-25 213334.png | Student | `/Ogrenci/Danismanim` | `OBSbbs/Views/Ogrenci/Danismanim.cshtml` | Scrolled approved/rejected totals and searchable decision history | Advisor identity, decisions and dates |
| D49 | Ekran görüntüsü 2026-11-25 213338.png | Student | `/Ogrenci/Profilim` | `OBSbbs/Views/Ogrenci/Profilim.cshtml` | Readonly identity, disabled security shortcut, GPA line, result donut and advisor card | Email from legacy domain, identity and grades |
| D50 | Ekran görüntüsü 2026-11-25 213357.png | Instructor | `/Ogretmen/Index` | `OBSbbs/Views/Ogretmen/Index.cshtml` | Blue hero, pending-approval call to action, KPIs, donut and calendar with active sandbox banner | Staff identity, approvals and operational counts |
| D51 | Ekran görüntüsü 2026-11-25 213403.png | Instructor | `/Ogretmen/Index` | `OBSbbs/Views/Ogretmen/Index.cshtml` | Scrolled roster tab, search, page size/page count, advisee tab and pending cards without banner in frame | Student identities and enrollment |
| D52 | Ekran görüntüsü 2026-11-25 213410.png | Instructor | `/Ogretmen/Danisanlarim` | `OBSbbs/Views/Ogretmen/Danisanlarim.cshtml` | Pending-only toggle, highlighted advisees and separate approval/academic/timetable links | Advisee identity, credit loads |
| D53 | Ekran görüntüsü 2026-11-25 213414.png | Instructor | `/Ogretmen/OnayPaneli?ogrenciId={id}` | `OBSbbs/Views/Ogretmen/OnayPaneli.cshtml` | Student summary, pending versus approved credit, row decisions and bulk approve | Academic risk, identity and choices |
| D54 | Ekran görüntüsü 2026-11-25 213421.png | Instructor | `/Ogretmen/OgrenciAkademik?ogrenciId={id}` | `OBSbbs/Views/Ogretmen/OgrenciAkademik.cshtml` | Scrolled academic risk, unmet criteria, GPA sparkline and term evidence | Student academic record |
| D55 | Ekran görüntüsü 2026-11-25 213424.png | Instructor | `/Ogretmen/KararGecmisim` | `OBSbbs/Views/Ogretmen/KararGecmisim.cshtml` | Decision totals, page size, status filter, search and decision table | Names, decisions and timestamps |
| D56 | Ekran görüntüsü 2026-11-25 213430.png | Instructor | `/NotGiris/Derslerim` | `OBSbbs/Views/NotGiris/Derslerim.cshtml` | Instructor-scoped courses, term and page size, right side cropped | Course assignments and counts |
| D57 | Ekran görüntüsü 2026-11-25 213433.png | Instructor | `/NotGiris/Index?dersId={id}` | `OBSbbs/Views/NotGiris/Index.cshtml` | Two-component draft grading, seal and roster, right side cropped | Student IDs/names and grades context |
| D58 | Ekran görüntüsü 2026-11-25 213436.png | Instructor | `/NotGiris/Program` | `OBSbbs/Views/NotGiris/Program.cshtml` | Own timetable with term selector and colored blocks, right side cropped | Schedules and student counts |
| D59 | Ekran görüntüsü 2026-11-25 213441.png | Instructor | `/Ogretmen/Profilim` | `OBSbbs/Views/Ogretmen/Profilim.cshtml` | Readonly academic profile, disabled security shortcut, occupancy and advisee charts | Legacy domain, staff phone and number |

### Historical comparison set

All nine files are under `ltu-docs/temp-old/firs-v-ss/`. Their tracked originals at HEAD are in `ltu-docs/firs-v-ss/`. Their material is for internal comparison. Original account, telemetry, operational details and employer marks stay private.

| ID | Filename | Role / route | Visual evidence and demo relevance |
| --- | --- | --- | --- |
| H01 | image (18).png | Public entry, address cropped | Prior crest, supporting company marks and footer on the same login composition. Autofill present. Confirms the visual rebrand comparison to D01. |
| H02 | image (19).png | Admin dashboard, address cropped | Old sidebar mark and unchanged dashboard composition. Retain the composition with current LTU assets and fictional metrics. |
| H03 | image (20).png | Admin · YEDA, `/YedaGateway/Kapi` | Old institutional text, robot chest mark, focused gateway field. Compare against D26 and check embedded media separately from visible rebrand text. |
| H04 | image (21).png | Admin · YEDA, `/YedaGateway/Index` | Full role continuation, capabilities and historical information panel. Retain hierarchy and replace internal copy. |
| H05 | image (22).png | Admin · YEDA, dashboard overlay crop | Empty assistant with robot, tips and composer, and partial log behind it. Useful empty-state reference. |
| H06 | image (23).png | Admin · YEDA, dashboard overlay crop | Historical assistant reply and a partial telemetry drawer. Shows prior persona language and reply layout. |
| H07 | image (24).png | Admin · YAZA, `/yaza-konsol/Konsol` | Written approval stage, proposal risk and allowed range, current/proposed values, internal paths and prior history. Complements D32–D33. |
| H08 | image (25).png | Admin · YORA, `/Yora/Gecis` | Earlier transition frame with old robot mark and intermediate progress. Confirms the art continuity visible in D34. |
| H09 | image (26).png | Admin · YORA, command center inferred from crop | Prior ready command-center empty state. Use D35 as primary reference for that state. |

# 7. Complete Screen and Navigation Inventory

The journey map follows actual view links and controller returns. The route and source inventory is the per-screen matrix in §8. Direct routes, named query parameters, shared view variants and experimental surfaces are included. The root-level `Views/` copies are outside the web application and were excluded from screen counts.

| Journey | Source-backed navigation and dependencies |
| --- | --- |
| Entry | `/` → `Hesap/Giris` → role-specific dashboard. The layout branches by active session role. Logout returns to entry. Home/About/Contact and application errors resolve separately. The generic Home navigation link is commented out in the shared sidebar. |
| Admin duties | Overview → term, audit log, faculty, department, instructors, course catalog, students, graduation audit, grade entry and grade administration. Dashboard quick actions go to standalone create pages. Pending selection rows go to the student-specific admin approval panel. The audit log also has module launch media. |
| Admin student depth | Student list → Details, Academic Status, Edit, or Add. Details → advisor instructor profile, active/history/retake tabs, course edit, transcript/academic status and Manage Selections. Graduation audit → department results → `MezuniyetDetay` redirects to Academic Status. The two admin academic/approval pages use instructor Razor with Admin link and action variants. Add/Edit are full pages. |
| Admin instructor/course depth | Instructor list → Details, Create or Edit. Details → edit profile, mail link, Add Course, Courses/Advisees/Schedule tabs, grade sheet, course editor, advisee approval or academic status, instructor timetable. Course catalog → Create/Edit and assessment components editor · components condition the grading entry path. |
| Student enrollment | Dashboard or sidebar → Course Selection → individual or bulk selection with registration-window, credit, capacity, repeat and schedule rules → Selected Courses → permitted withdrawal, advisor decision and approval status → Weekly Schedule → approved-only or mixed view. Dashboard calendar and credit cards also consume the same term and selection state. |
| Student academic record | Grades → term selector and grade-component detail modal → Transcript and Course History → Graduation Status. My Advisor exposes their contact information and decision history. Profile links to transcript, schedule and selections and includes a disabled account-security shortcut. Published grades and saved summaries supply the record views. |
| Instructor/advisor | Overview separates Students Taking My Courses from My Advisees. Dashboard and sidebar lead to Advisees. Each row opens Approval Panel, Academic Status or Advisee Timetable. Approval panel supports single/bulk decisions and a rejection reason. Decision History has its own route. Profile links to grades, approvals and teaching timetable. |
| Grading, two roles | `NotGiris/Derslerim` → course grade worksheet or assessment setup when available to Admin → draft scores → Seal Preview → Publish. `NotGiris/Program` is shared, with an extra instructor selector for Admin. `AdminNot/Index` is the distinct reopening and recalculation route. |
| Modules | Admin links open YEDA gate, YAZA gate and YORA transition. YEDA welcome continues with the existing signed-in role to a normal SIS screen with assistant and telemetry surfaces. YAZA console opens History or Sandbox, with a shared banner on academic screens during a sandbox state. YORA transition opens Command Center, with overlays for validation, report and mobile control. Its diagnostics and mobile controller are separate routes. |

### Secondary screens, dialogs and interaction states

Each ID is one reviewable state group. Named sub-variants share the same component or workflow. Routed details are counted in §8 only. The inventory includes source-backed groups whose rendered interaction remains unverified.

| ID | Area | State or interaction | Evidence |
| --- | --- | --- | --- |
| S01 | Entry and shell | Login input, password reveal, challenge, errors and lockout | D01 + source |
| S02 | Entry and shell | Role landing and account dropdown | D37 + _Layout |
| S03 | Entry and shell | Expanded, mini and mobile drawer · navigation cue | D02 + Site.css |
| S04 | Entry and shell | Shared confirmation, AJAX loading and dismissible toast | D40 + _OnayModal/site.js |
| S05 | Entry and shell | Shared fallback error view and reference-code messaging | source |
| S06 | Admin dashboard and academic setup | Dashboard registration-window alert and state | D02 |
| S07 | Admin dashboard and academic setup | Dashboard quick create, faculty chart and enrollment donut | D03 |
| S08 | Admin dashboard and academic setup | Dashboard pending approval and recent log feeds | D04 |
| S09 | Admin dashboard and academic setup | Term all/active/inactive tabs, search and sticky table | D05–D07 + source |
| S10 | Admin dashboard and academic setup | Term activation/manual window confirmation | source |
| S11 | Admin dashboard and academic setup | Term create/edit and uniqueness feedback | source |
| S12 | Admin dashboard and academic setup | Audit filters, paging and event-type chips | D08–D09 + source |
| S13 | Admin dashboard and academic setup | Audit event old/new detail modal and loading/error | source |
| S14 | Admin dashboard and academic setup | Audit report selection, CSV/JSON/print dialog and filters | source |
| S15 | Admin dashboard and academic setup | Audit module tiles and transition affordances | source |
| S16 | Admin dashboard and academic setup | Faculty and department status, count or faculty filters, visible-delete confirmation | D10–D11 + source |
| S17 | Admin dashboard and academic setup | Faculty and department code uniqueness/form validation | source |
| S18 | Admin dashboard and academic setup | Instructor roster sort/search/status and lifecycle | D12 + source |
| S19 | Admin dashboard and academic setup | Instructor profile KPI/occupancy and cohort tooltip | D13–D14 |
| S20 | Admin dashboard and academic setup | Instructor detail courses, advisees and schedule tabs | source |
| S21 | Admin dashboard and academic setup | Instructor form staff-number/email validation | source |
| S22 | Admin dashboard and academic setup | Course catalog collapsed filters, sort, capacity and row operations | D15 + source |
| S23 | Admin dashboard and academic setup | Course form dependent inputs, meeting rows and validation | source |
| S24 | Admin dashboard and academic setup | Assessment components add/remove, weights and total validation | D16 + source |
| S25 | Admin dashboard and academic setup | Student roster filters, statuses, and row actions | D17 + source |
| S26 | Admin dashboard and academic setup | Student profile advisor link, GPA and outcomes | D18 |
| S27 | Admin dashboard and academic setup | Student detail current/history/retake tabs and deeper links | source |
| S28 | Admin dashboard and academic setup | Admin academic summary, graduation cards and term transcript | D19–D20 |
| S29 | Admin dashboard and academic setup | Admin selection management, approval/rejection/bulk variants | shared source |
| S30 | Admin dashboard and academic setup | Graduation department picker, paginated results and academic-detail redirect | D21 + source |
| S31 | Admin dashboard and academic setup | Sealed/unsealed/missing grade-management filters and reason modal | D25 + source |
| S32 | Admin dashboard and academic setup | Grade-management recalculation and feedback | source |
| S33 | Student journeys | Dashboard calendar, GPA hover and selected course preview | D37–D38 |
| S34 | Student journeys | Registration open/closed conditions and live credit meter | D39 + source |
| S35 | Student journeys | Retake-only filter, capacity bubble and already-selected row | D39 + source |
| S36 | Student journeys | Single/bulk selection, conflict/full/closed validation and toast | D39–D40 + source |
| S37 | Student journeys | Selected-course pending/approved/rejected and withdrawal confirmation | D41 + source |
| S38 | Student journeys | Approved-only weekly schedule and print | D42 + source |
| S39 | Student journeys | Term grades, retake callout and published results | D43 |
| S40 | Student journeys | Course-component detail dialog from grades | source |
| S41 | Student journeys | Transcript term panels, GPA overlay and print | D44 + source |
| S42 | Student journeys | Course history summary and all attempts | D45 |
| S43 | Student journeys | Graduation summary, detailed criteria and unmet/not-assessed state | D46–D47 |
| S44 | Student journeys | Advisor contact card, decision status/date/search | D48 + source |
| S45 | Student journeys | Profile deep links and disabled security shortcut | D49 |
| S46 | Instructor and shared grading | Instructor calendar, chart, two roster tabs and pending shortcuts | D50–D51 + source |
| S47 | Instructor and shared grading | Advisee pending-only filter and row links | D52 |
| S48 | Instructor and shared grading | Approval single/bulk and reject reason dialog | D53 + source |
| S49 | Instructor and shared grading | Advisee academic risk, GPA and term evidence | D54 |
| S50 | Instructor and shared grading | Advisee schedule, approved-only filter and print | source |
| S51 | Instructor and shared grading | Instructor decision totals, filters and pagination | D55 + source |
| S52 | Instructor and shared grading | Instructor profile stats, charts, roster and timetable shorts | D59 + source |
| S53 | Instructor and shared grading | Grade course list term/search, page size and component-missing state | D22/D56 |
| S54 | Instructor and shared grading | Grade worksheet draft entry, weighted preview and sealed read-only state | D23/D57 + source |
| S55 | Instructor and shared grading | Seal preview modal, incomplete-score acknowledgement and publish outcome | source |
| S56 | Instructor and shared grading | Teaching timetable role-dependent instructor selector and print | D24/D58 |
| S57 | Module showcases | YEDA gate field and capability summary | D26 |
| S58 | Module showcases | YEDA welcome, role continuation and informational panel | D27/H04 |
| S59 | Module showcases | YEDA launcher, empty chat, suggestions and waiting state | H05 + source |
| S60 | Module showcases | YEDA replies, clear/minimize, source refs and summary status | D28–D29 + source |
| S61 | Module showcases | YEDA telemetry drawer, pause/clear and expandable request detail | D30 + source |
| S62 | Module showcases | YAZA proposal allowed range, risk, impacted areas and written approval | H07 + source |
| S63 | Module showcases | YAZA denied request, cancel and history status | source |
| S64 | Module showcases | YAZA sandbox active log, timer and sandbox entry actions | D32–D33 |
| S65 | Module showcases | YAZA sandbox global banner and affected student credit display | D37–D42 |
| S66 | Module showcases | YAZA live validation, expiry and rollback views/states | source |
| S67 | Module showcases | YORA transition progression and skip/reduced motion opportunity | D34/H08 |
| S68 | Module showcases | YORA ready, countdown, active, stop and reset states | D35–D36 + source |
| S69 | Module showcases | YORA scenario picker, event lanes, card and commentary | D35–D36 + source |
| S70 | Module showcases | YORA validation, mobile code and report overlays, loader and publication status | source |

# 8. Demo Coverage and Interaction Matrix

Source paths are relative to `OBSbbs/Views/` for core screens and `OBSbbs/` for module paths, with `.cshtml` implied. Original route examples omit optional query values unless important to distinguish a detail. A dash means the screen is source-backed without a matching supplied capture. References that show only an entry action or shared view are qualified. §7 indexes nested states and the preceding journey map supplies their navigation context.

**Behavior** A = functional frontend interaction. B = resettable browser-memory simulation. C = scripted workflow or playback. D = contextual restriction with Request Live Access. E = omit from public replica. **Priority** P0 = essential, P1 = depth, P2 = extension, P3 = low value or costly. The final column also gives relative implementation effort and source reuse potential (L/M/H, low/medium/high). Reuse assumes rights clearance.

### Public / support

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Sign in | `/ or /Hesap/Giris` | `Hesap/Giris` | D01 H01 | Public entry | A demo role choice · D protected sign-in | Role profiles · no auth/session/challenge calls | P0 L H |
| 2 | Home | `/Home/Index` | `Home/Index` | — | Direct route | E generic landing · entry covers purpose | Static copy | P3 L H |
| 3 | About | `/Home/About` | `Home/About` | — | Direct route | E as standalone · use a short entry description | Static copy | P3 L H |
| 4 | Contact | `/Home/Contact` | `Home/Contact` | — | Direct route | E as standalone · use approved access channel | Approved destination only | P3 L H |
| 5 | Not found | `/Hata/SayfaBulunamadi` | `Hata/SayfaBulunamadi` | — | Invalid path or error routing | A demo 404 and safe return | Static host routing | P1 L M |
| 6 | Server error | `/Hata/SunucuHatasi` | `Hata/SunucuHatasi` | — | Application error handler | E as replica route · A friendly component failure | Local error state · no reference log lookup | P3 L M |
| 7 | Access denied | `/Hata/YetkisizErisim` | `Hata/YetkisizErisim` | — | Protected route and ownership checks | A demo navigation guard and switch role prompt | Local route guard · no security claims | P2 L M |
| 8 | Developer sandbox | `/DevSandbox/Index` | `DevSandbox/Index` | — | Admin direct route | E internal AI log/testing tool | Exclude dispatcher, logs and provider | P3 L L |

### Admin

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 9 | Overview | `/Admin/Index` | `Admin/Index` | D02–D04 H02 | Admin sidebar | A charts, quick links and linked previews | Term, people, offerings, selections, invented events → projections | P0 M H |
| 10 | Term settings | `/AdminDonem/Index` | `AdminDonem/Index` | D05–D07 | Sidebar or Overview | A tabs/search · C window example · D actual term switch | Terms and one explicit demo clock → selectors | P1 M H |
| 11 | Create term | `/AdminDonem/Ekle` | `AdminDonem/Ekle` | — | Term settings | A input/date-order validation · D create | Term types and periods → local validation | P2 M H |
| 12 | Edit term | `/AdminDonem/Duzenle/{id}` | `AdminDonem/Duzenle` | — | Term row | A prefilled dates · D save or window change | Term and valid dates → fixture lookup | P2 M H |
| 13 | System activity | `/AdminLog/Index` | `AdminLog/Index` | D08–D09 | Sidebar or Overview | A query/date filters, event comparison modal · D private export | Fictional events and field diffs → local detail · optional fixture-only print | P1 M H |
| 14 | Faculties | `/AdminFakulte/Index` | `AdminFakulte/Index` | D10 | Sidebar | A type, counts, status tabs and search · B hide inactive row | Faculties/departments → local selectors | P1 L H |
| 15 | Add faculty | `/AdminFakulte/Ekle` | `AdminFakulte/Ekle` | — | Faculties | A form · D real save | Faculty types and local uniqueness | P2 L H |
| 16 | Edit faculty | `/AdminFakulte/Duzenle/{id}` | `AdminFakulte/Duzenle` | — | Faculty row | A prefilled form · D real save | Faculty fixture lookup | P2 L H |
| 17 | Departments | `/AdminBolum/Index` | `AdminBolum/Index` | D11 | Sidebar | A faculty/status filters, student/course counts · B hide inactive row | Faculty, department, people, courses → local selectors | P1 L H |
| 18 | Add department | `/AdminBolum/Ekle` | `AdminBolum/Ekle` | — | Departments or Overview quick action | A faculty picker and local validation · D real save | Faculties, department types/identifiers | P1 L H |
| 19 | Edit department | `/AdminBolum/Duzenle/{id}` | `AdminBolum/Duzenle` | — | Department row | A prefilled form · D real save | Department and faculty fixtures | P2 L H |
| 20 | Instructor roster | `/AdminOgretmen/Index` | `AdminOgretmen/Index` | D12 | Sidebar or Overview | A tabs, sort, search, detail · B hide inactive row · D status change | Instructor profiles and course/advisee counts | P0 M H |
| 21 | Instructor details | `/AdminOgretmen/Detay/{id}` | `AdminOgretmen/Detay` | D13–D14 | Roster or student's advisor link | A profile charts, courses/advisees/schedule tabs and deep links | Role profile + offerings/advisees/slots | P0 M H |
| 22 | Add instructor | `/AdminOgretmen/Ekle` | `AdminOgretmen/Ekle` | — | Roster or Overview quick action | A input/dependent fields · D account creation | Faculty/department and title fixtures · local duplicate check | P1 M H |
| 23 | Edit instructor | `/AdminOgretmen/Duzenle/{id}` | `AdminOgretmen/Duzenle` | — | Roster or Details | A prefilled form · D save and live account actions | Instructor record + roster relationships | P2 M H |
| 24 | Course catalog | `/AdminDers/Index` | `AdminDers/Index` | D15 | Sidebar or Overview | A filters/sort, capacity and detail links · D lifecycle writes | Offerings, terms, staff, departments → local query | P0 M H |
| 25 | Define course | `/AdminDers/Ekle` | `AdminDers/Ekle` | — | Catalog, Overview or instructor details | A dependent selects, add meeting rows and input checks · D save | Course/term, slot and staff fixtures → local options | P1 M H |
| 26 | Edit course | `/AdminDers/Duzenle/{id}` | `AdminDers/Duzenle` | — | Catalog or profile course tab | A prefilled offering and slot controls · D save | Offering projection → local lookups | P1 M H |
| 27 | Assessment components | `/AdminDers/Sinavlar/{id}` | `AdminDers/Sinavlar` | D16 | Course row or missing components in grade list | A add/remove component and 100 percent total · B temporary changes · D real save | Assessment types, weights, dates and rooms→local editor | P1 M H |
| 28 | Student roster | `/AdminOgrenci/Index` | `AdminOgrenci/Index` | D17 | Sidebar or Overview | A status/search/filter/sort, two pages and nested links · B hide local row · D status write | Students, departments and advisors → indexed fixtures | P0 M H |
| 29 | Student details | `/AdminOgrenci/Detay/{id}` | `AdminOgrenci/Detay` | D18 | Student row | A links, GPA, credit/ECTS and outcomes, current/history/retake tabs | Student, terms, selections, attempts and advisor → combined projection | P0 M H |
| 30 | Add student | `/AdminOgrenci/Ekle` | `AdminOgrenci/Ekle` | — | Roster or Overview quick action | A input, dependent advisor and errors · B optional fictional row · D real creation | Departments/classes/advisors → local lookup and duplicate check | P1 M H |
| 31 | Edit student | `/AdminOgrenci/Duzenle/{id}` | `AdminOgrenci/Duzenle` | — | Roster or Details | A edit preview and advisor picker · D save | Student and advisor fixture projections | P1 M H |
| 32 | Student academic status | `/AdminOgrenci/Akademik/{id}` | `Ogretmen/OgrenciAkademik` | D19–D20 | Roster, Details or graduation row | A eligibility criteria, transcript and GPA evidence | Published attempts and term summaries → shared academic selector | P0 M H |
| 33 | Manage selections | `/AdminOgrenci/OnayPaneli?ogrenciId={id}` | `Ogretmen/OnayPaneli` | D04 entry · D53 shared view | Dashboard pending row or Student Details | A deep link/rejection modal · B one demo decision · D real override | Student, offerings and decision history → shared state | P1 M H |
| 34 | Graduation audit | `/AdminOgrenci/MezuniyetDenetim?bolumId={id}` | `AdminOgrenci/MezuniyetDenetim` | D21 | Sidebar or roster | A department filtering, eligibility badges and detail redirect | Students, ECTS/GPA and criteria → local rules display | P1 M H |
| 35 | Grade management | `/AdminNot/Index?donemId={id}&durum={status}` | `AdminNot/Index` | D25 | Sidebar or dashboard KPI | A filters and reopen reason dialog · C illustrative result · D reopen/recalculate | Term offerings and seal statuses → local read model | P1 M H |

### Student

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 36 | Overview | `/Ogrenci/Index` | `Ogrenci/Index` | D37–D38 | Student sidebar | A charts, calendar, account and course quick links | Term, GPA series, advisor, schedule and enrollments → derived dashboard | P0 M H |
| 37 | Course selection | `/OgrenciDers/Sec` | `OgrenciDers/Sec` | D39–D40 | Sidebar | A retake filter/credit and status · B add/bulk and rule feedback | Offerings, slots, capacity, active term, limits → deterministic mutation | P0 H M |
| 38 | Selected courses | `/OgrenciDers/Secilenler` | `OgrenciDers/Secilenler` | D41 | Sidebar, dashboard or selection flow | A badges, credit summary · B eligible withdrawal with confirmation | Selections and decision state → shared store | P0 M H |
| 39 | Weekly schedule | `/Ogrenci/Program` | `Ogrenci/Program` | D42 | Sidebar or Dashboard/Profile | A term selector, approved-only, print | Offerings, slots and selections → shared timetable component | P0 M H |
| 40 | My grades | `/Ogrenci/Notlarim?donemId={id}` | `Ogrenci/Notlarim` | D43 | Sidebar or Dashboard | A term, metrics and grade-detail modal from _DersDetayModal | Published results, attempts and exam components → local detail adapter | P0 M H |
| 41 | Transcript | `/Ogrenci/Transkript` | `Ogrenci/Transkript` | D44 | Sidebar, Grades or Profile | A GPA trend, term panels and example print | Published attempts and summaries → local projection | P0 M H |
| 42 | Course history | `/Ogrenci/DersGecmisim` | `Ogrenci/DersGecmisim` | D45 | Sidebar or academic links | A latest outcome and all-attempts tables | Attempts keyed by course and term → selectors | P1 M H |
| 43 | Graduation status | `/Ogrenci/Mezuniyet` | `Ogrenci/Mezuniyet` | D46–D47 | Sidebar or Grades | A evaluation criteria, ECTS progress and missing list | Published credit outcomes and illustrative rules · preserve unassessable state | P1 M H |
| 44 | My advisor | `/Ogrenci/Danismanim` | `Ogrenci/Danismanim` | D48 | Sidebar or Overview | A fictional contact card and filterable decision history | Advisor, approved/rejected decisions → shared state selectors | P1 L H |
| 45 | My profile | `/Ogrenci/Profilim` | `Ogrenci/Profilim` | D49 | Sidebar or account menu | A charts/links and disabled account-security affordance | Student, advisor, grades and selections → shared profile projection | P1 M H |

### Instructor

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 46 | Overview | `/Ogretmen/Index` | `Ogretmen/Index` | D50–D51 | Instructor sidebar | A two roster tabs, search/pagination, KPIs, calendar and pending links | Offerings, enrollments and assigned students → scoped projections | P0 M H |
| 47 | Advisees | `/Ogretmen/Danisanlarim` | `Ogretmen/Danisanlarim` | D52 | Sidebar or overview approvals | A pending/search/pagination and three per-row links | Advisor assignments + selection state → local selectors | P0 M H |
| 48 | Approval panel | `/Ogretmen/OnayPaneli?ogrenciId={id}` | `Ogretmen/OnayPaneli` | D53 | Advisees or Overview | A confirm/reject reason · B approve, reject or bulk with visible shared changes | Advisor, student, term selections and reasons → state reducer | P0 H M |
| 49 | Advisee academic status | `/Ogretmen/OgrenciAkademik?ogrenciId={id}` | `Ogretmen/OgrenciAkademik` | D54 | Advisees or Approval Panel | A transcript and risk/criterion comparisons | Published attempts, criteria and term summaries → shared academic view | P0 M H |
| 50 | Advisee weekly schedule | `/Ogretmen/DanisanProgram?ogrenciId={id}` | `Ogretmen/DanisanProgram` | — | Advisees row | A term/filter/print and approval link | Scoped student selections and slots → shared timetable | P1 M H |
| 51 | Decision history | `/Ogretmen/KararGecmisim` | `Ogretmen/KararGecmisim` | D55 | Sidebar or Overview | A search/filter/page and counts · B reflect new demo decisions | Decision fixtures and in-memory events → scoped query | P1 L H |
| 52 | Academic profile | `/Ogretmen/Profilim` | `Ogretmen/Profilim` | D59 | Sidebar or account menu | A workload, charts and shortcuts · D account security as applicable | Instructor, teaching load, seal statuses and advisees → profile projection | P1 M H |

### Admin + Instructor

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 53 | Grade-entry courses | `/NotGiris/Derslerim` | `NotGiris/Derslerim` | D22 D56 | Sidebar or profile | A term, search, sorting, page size and grade/component links | Offerings, role scope and assessment statuses | P0 M H |
| 54 | Grade worksheet | `/NotGiris/Index?dersId={id}` | `NotGiris/Index` | D23 D57 | Grade-entry course or instructor details | A input/weight preview and _MuhurOnizlemeModal · B draft · C publish sample · D real sealing | Approved roster, weights, draft/published state → deterministic preview | P0 H M |
| 55 | Teaching timetable | `/NotGiris/Program` | `NotGiris/Program` | D24 D58 | Grade-entry list, sidebar or profile | A term, admin instructor chooser, print and colored schedule | Offerings, slot table and instructor associations | P1 M H |

### YEDA

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 56 | Gateway | `/YedaGateway/Kapi` | `Yeda/Views/Gateway/Kapi` | D26 H03 | Admin module link | A local overview and enter CTA · D live gate | Approved robot asset and capability copy | P0 L H |
| 57 | Welcome | `/YedaGateway/Index` | `Yeda/Views/Gateway/Index` | D27 H04 | Gateway | A continue as selected demo role · C host chat and telemetry on dashboard | Scripted Q&A, public-safe sources and fictional events → local adapter | P0 M H |

### YAZA

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 58 | Gateway | `/yaza-konsol or /yaza-konsol/Giris` | `Yaza/Views/YazaGateway/Giris` | D31 | Admin module link | A credential-free demo entry · D live gate | Terminal styles and approved copy | P0 L H |
| 59 | Console | `/yaza-konsol/Konsol` | `Yaza/Views/YazaGateway/Konsol` | D32–D33 H07 | Gateway | A input and suggestions · C propose, approve, sandbox and rollback · D actual promotion | Fictional value/range/impacts → state machine without SQL | P0 H M |
| 60 | History | `/yaza-konsol/Gecmis` | `Yaza/Views/YazaGateway/Gecmis` | — | Console history | A fixture history · B reflect the walkthrough · D production rollback | Synthetic audit state and values | P1 M H |
| 61 | Sandbox entry | `/yaza-sandbox` | `Yaza/Views/YazaSandbox/Index or SandboxYok` | D33 entry · D37–D42 banner | Console active test card | A active/unavailable and student links · C temporary limit overlay | Local timer and draft setting · scoped banner | P1 M M |

### YORA

| # | Original screen | Original route | Source view | Reference | Parent | Nested behavior | Fixture and dependency replacement | Priority / effort / reuse |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 62 | Transition | `/Yora/Gecis` | `Yora/Views/Yora/Gecis` | D34 H08 | Module link or log tile | A skippable transition and approved poster | Local media and progress | P1 L H |
| 63 | Command center | `/Yora/Merkez` | `Yora/Views/Yora/Merkez` | D35–D36 H09 | Transition | A play/pause/reset · C scenario and report · D DB proof and mobile code | Fictional samples, events, commentary and summary → local playback clock | P0 H M |
| 64 | SignalR diagnostics | `/Yora/Teshis` | `Yora/Views/Yora/Teshis` | — | Admin direct route | E internal controls | Exclude hub diagnostics | P3 L L |
| 65 | Mobile controller | `/YoraKumanda/Index` | `Yora/Views/YoraKumanda/Index` | — | Command-center code overlay | D live pairing · E executable controller | Exclude PIN, token, SignalR and command service | P3 H L |

Additional endpoint-only surfaces include sign-out, the Home diagnostic, the developer AI diagnostic, module JSON handlers and `/signalr/hubs`. They have no independent replica screen count. `MezuniyetDetay` redirects to admin Academic Status. The YEDA overlay stays attached to the role shell, the two YAZA sandbox templates are states at one URL, and the shared fallback error Razor is a presentation state.

# 9. Demo Architecture Options

| Approach | Fidelity and reuse | State, routes and localization | Effort and risk |
| --- | --- | --- | --- |
| Static HTML/CSS/JS derived from Razor | Fastest first screen and direct CSS reuse. Shared layouts and generated record pages need a templating convention early. | Native links and low JS cost. Browser-memory continuity across full-page loads requires a persistent client shell or session-scoped storage. | Low prototype effort. Repeated markup and screen glue increase work as role journeys and localization grow. |
| Astro static pages with interactive components | Strong for shared shells, page-level CSS and compiled templates. Chart.js and selected source class names carry over. | Build-time routes and metadata, one dictionary system. Separate page loads require an explicit demo state strategy. | Medium setup. Good deep-linking and small initial payload. Excessively small islands can duplicate state and wiring. |
| Lightweight component SPA, such as Preact or Vue | Strong for form/roster reuse and linked state. Requires a deliberate port of Razor markup and UI behavior. | One router and memory store. Configure refresh/deep-link fallback and bundle splitting, including locale imports. | Medium initial effort. Larger hydrated surface and more default JS than necessary for entry and explanatory screens. |
| **Recommended hybrid** · Astro static output plus a client route shell within the demo | Astro for the login-style entry, pathway pages, static route documents and distinctive layouts. One small component runtime for role state, reusable tables, calendars, dialogs and scenarios. | Prebuild paths for each public route and registered fictional ID. Keep the role shell alive for in-demo navigation through a small client route coordinator or supported persistent component. Page refresh resets mutations. Module islands load on demand and share the fixture contract. | Medium initial effort. Test direct links, browser back/forward, static fallback, keyboard navigation and state survival through role swaps before expanding. One component runtime and one route manifest limit duplication. |

**PROPOSED** Prototype one student-to-advisor round trip before choosing the client router or island persistence mechanism. Prerender an HTML entry at each supported URL and give unknown paths a consistent 404. Preserve query filters where useful. If continuity is fragile in the prototype, use one routed client shell under `/demo/` and retain Astro for the public entry and static wrapper. Both variants produce independently hosted static assets. Adopt English routes such as `/demo/admin/students/` and retain the original route map in internal planning. [Astro islands](https://docs.astro.build/en/concepts/islands/) · [Cloudflare Pages route and fallback behavior](https://developers.cloudflare.com/pages/configuration/serving-pages/)

| Existing dependency | Reproduction decision |
| --- | --- |
| `Site.css`, inline Razor styles and SVG icons | Reuse permitted tokens, layout selectors, card/table/form CSS and icons. Extract per-screen blocks as scoped styles. Keep only selectors with known dependencies to reduce cross-page regressions. |
| `Scripts/site.js`, Bootstrap 4 and jQuery plugins | Adapt the sidebar, sticky-header calculations and styling. Reimplement dropdowns, confirmations and toast behavior with accessible local components. Use one isolated plugin only if source fidelity or delivery cost justifies it. |
| MVC-generated URLs, `Html.BeginForm`, AJAX, anti-forgery | Replace with demo route links, client event handlers and local adapters. Keep server-required writes behind explicit live-access affordances. |
| Razor model values, JSON and EF | Convert template loops/conditions and chart initialization to typed selectors over fictional data. Use a single source of truth for IDs, relationships and statuses. |
| `Scripts/chart.min.js` | Adapt Chart.js 4.4.1 theme/config where approved. Import an approved distribution on chart pages. Destroy chart instances on unmount and supply textual summaries. |
| YEDA scripts | Reuse approved CSS and presentation logic after stripping endpoint wiring. Replace polling and AI requests with a local event feed and responses. Drop the speech API and external export integration in the recommended scope. |
| YAZA console script | Adapt terminal DOM and styling. Build a small local transition model for proposal, confirmation and rollback. Remove runtime HTTP/status polling and privileged action handlers. |
| YORA layout and `yora.js` | Adapt chart/stream rendering and overlays. Replace `/signalr/hubs`, commands, polling and report calls with one playback clock and authored samples. |

Put the demo in a separate private development repository or separately scoped workspace with its own static build and release allowlist. Keep the approved route map, design tokens, terminology and fixture contract as synchronization points. Record the live baseline SHA when importing approved presentation code and compare future revisions to the demo by component and journey.

# 10. Fixture Data and Simulated Behavior

**PROPOSED** Use 12 fictional students, four instructors (three active and one inactive), two faculties, three departments, four terms (including three completed), around 12 course definitions and 16–20 offerings across those terms, and enough grading and decision data for one detailed student and at least one alternate advisee. Twelve students yield two pages at ten per page. Use a small variety of cohorts and one empty filter result.

- Normalize `faculty`, `department`, `person`, `student`, `instructor`, `advisorAssignment`, `term`, `course`, `offering` and `meeting`. Different terms can offer the same course code under distinct offering IDs.
- Model `selection`, `decision`, `assessmentComponent`, `assessmentScore`, `publishedResult`, `courseAttempt` and `termSummary`. Use separate draft and published data. Keep ECTS and institutional credit fields distinct. Include passed, conditional and failed/retake examples and a grade sheet with an incomplete score and a finished example.
- Give the main demo student a valid selection, a full or conflicting option and a prior failed attempt. Seed a pending selection for comparison. Use one fictional advisor assigned to that student. The same decision updates the approval panel, decision histories, student schedule filter, and dashboard counts. A published sample appears in the corresponding grades and transcript view if the walkthrough includes that step.
- Keep one deterministic academic clock and explicit open/closed examples. Use the actual UI semantics for pending/approved/rejected, scope visible sections by role, and explain that graduation status is preliminary. Derived GPA and completion values must agree with the demonstration rule and documented assumptions. Keep an unassessable compulsory-course example as observed.
- Store temporary changes only in the visitor's page-session memory. Switch roles inside the same shell, reset from a named visible control, and explain that a hard reload restores the fixture baseline. A separate locale or sidebar preference may use local storage. Use synthetic IDs and neutral reserved example domains for display.
- Separate derived fixture counts, separately verified publishable aggregates, cleared recorded evidence and illustrative telemetry. Dashboard figures and YORA readings in the supplied images support UI design. Reuse any scale claim only with measurement date, definition, permission and reproducible evidence. A public case study can carry approved historical figures with provenance and methodology.

# 11. Login and Controlled Live Access Experience

**PROPOSED** Preserve `Giris.cshtml`'s gradient, card, crest, two supporting marks and footer. Give the card three clear options in the original visual system.

| Option | Interaction |
| --- | --- |
| Explore Interactive Demo | Opens an in-card chooser or routes to a compact role chooser. Describe exploration as account-free with fictional data. Preserve role switching in the shell account menu, with the current role visible. |
| Sign In | Links to an approved protected hostname. Cloudflare Access evaluates access before IIS serves the real LTU login. While live access is unavailable, show an honest on-request state and a path to request access. Credential and challenge controls belong to that protected environment. |
| Request Live Access | Opens the owner-approved intake with only essential contact, evaluation purpose and timing. Provide a response expectation and privacy/retention wording once agreed. A static destination can be an approved external form or an owner-operated contact channel. |

A brief persistent Demo label plus a reset control is sufficient in the shell. Show the live-access CTA at a real boundary such as account creation, production grade sealing, YAZA promotion or YORA infrastructure validation. Keep routine tables and safe interactions uninterrupted. If using Tunnel and Access, gate the entire approved live hostname and verify application-level role checks, expired/revoked access and closed origin paths before exposing it. [Cloudflare Access self-hosted applications](https://developers.cloudflare.com/cloudflare-one/access-controls/applications/http-apps/self-hosted-public-app/)

# 12. YEDA Showcase Strategy

**OBSERVED** The gate and welcome screens use a separate layout and robot loop. The welcome flow resolves the existing SIS role. The host partial injects module options and scripts only when the session visibility conditions hold. The YEDA client polls JSON endpoints separately from YORA SignalR. `TelemetryAttribute` captures request details with key-based masking. `TelemetryBuffer` retains up to 20 events per session and `DataFusionService` can enrich answers with server-side context. `RagIndexService` ranks chunks from local Markdown. Optional Notion output and provider calls are server concerns. D28–D30 show actual presentation states. D29 is an assistant statement about connectivity and does not independently verify a provider.

**PROPOSED** Use a credential-free gateway, welcome and role continuation. The navy overlay labels its status Demo mode and includes prompt chips, idle animation and accessible focus behavior. Write four English scripts to explain a registration rejection, explain a selected fictional request in everyday and technical language, summarize the demo session, and answer with a public-safe rule reference. Allow local drawer pause, clear, collapse and expand, with fictional method, status, latency and detail. Present unknown typed questions with a prompt chooser and provide reset. Use approved still art until the animation and fallback have clearance. Exclude private RAG, actual request payloads, AI providers, mic and Notion publishing.

# 13. YAZA Showcase Strategy

**OBSERVED** `YazaKatalog`, `YazaGuvenlik`, `YazaAgentController`, `YazaBridge` and audit/rollback code constrain requests to known configuration changes. Local parsing and optional Gemini produce intent, while the controller checks proposal and workflow boundaries. `YazaSandboxDurum` is a process-wide temporary overlay that can affect academic screens. Shared Razor renders its banner. The real workflow includes a sandbox, live promotion, validation/expiry and rollback, with additional cleanup behavior. D32–D33 and H07 establish the terminal stage presentation.

**PROPOSED** Offer an example credit-limit request and a benign unsupported request. Match input only to approved example actions. In the supported path, show fictional current/proposed values and an allowed range, risk and impacted screens, simulated written approval, sandbox status and timer, and the updated credit bar via a student link. Support cancel/expire, an illustrative outcome, restore the base value, and update fictional history. Make the distinction legible with local status labels. Keep the live-promotion affordance restricted. Preserve a small technical explanation of catalog validation and rollback for evaluators. The demo uses no model, general command processor, production setting, cleanup routine or database.

# 14. YORA Showcase Strategy

**OBSERVED** YORA coordinates a command center, simulation and reporting over SQL-backed shadow data, background run services and SignalR telemetry. Commands, diagnostic surfaces, mobile control, verification overlay and report/export support exist in code. D35 shows the empty charts and streams. D36 shows a running timeline with populated cards, streams, scenario and local commentary. Neither image validates benchmark methods or measured scale. The tracked reports include 19 JSON and nine Markdown files with potentially sensitive metadata fields, including operator/run context and machine identification.

**PROPOSED** Use the distinctive transition with approved media, a skip action and a reduced-motion poster. Start in Ready. Play one bounded, fictional enrollment-rule demonstration with ordered datapoints, metrics, event panels and safe semantic outcome cards. Use an elapsed clock with pause/resume/reset, bounded rolling windows, and a completed state that opens a synthetic closing report with a clear source label. Keep the feed readable and avoid announcing every telemetry tick to assistive technology. If owner-approved recorded data becomes available, publish a derived payload with coarse phases, checked units/date/conditions and redacted source fields. Use synthetic playback until that review is complete. The public replica excludes runnable load or security scenarios, infrastructure polling, shadow writes, mobile pairing, report generation calls and Notion. A contextual restriction can retain DB validation or mobile pairing as evidence of the live scope without creating executable controls.

# 15. Localization Strategy

| Scope | Implementation direction |
| --- | --- |
| Public demo | English default for routing labels, pages, forms and dialogs, grades, state and errors, chart legends/tooltips, empty/loading states, accessibility names and example module interactions. Use stable message keys, one dictionary structure, pluralization, and `Intl` for dates/numbers. Add Turkish later through copy maps and an allowlisted locale choice. Translate scripted replies and fixture titles by locale where useful. Use one template and the same records for both languages. |
| Full MVC application | `Web.config` sets Turkish UI and formatting culture. Introduce English default resources and a Turkish satellite with MVC 5-compatible resource access, safe persisted locale, request culture, Razor/validation/JS strings and localized error messages. Preserve Turkish academic records, statuses as machine codes, route identifiers and invariant date/decimal payloads. Verify date parsing, casing, collation, time zone, published grades and term-window behavior in both languages. |
| AI and console | Keep YEDA, YAZA and YORA names. The demo localizes authored scripts. The live app needs locale-aware prompts and outputs, YAZA local-intent and date/number parsing coverage, and independent testing of live/provider-disabled paths. |

Use **Term** for Dönem, **Course Selection** and **Selected Courses** for Ders Seçimi and Seçilen Dersler, **Instructor** consistently for teaching staff, and **Advisor** and **Advisees** for the relationship. Use **Term GPA** for ANO, **Cumulative GPA** for GNO, **ECTS credits** for AKTS, **Retake required** for Alttan, and **Seal and Publish** for the grade workflow. Use **Graduation Eligibility Check**, **Not assessed**, and **Pending approval** in appropriate status contexts. Use **System Activity** or **Audit Log** consistently after the owner chooses one vocabulary.

# 16. Asset Reuse and Performance Strategy

| Asset / cost | OBSERVED | PROPOSED |
| --- | --- | --- |
| LTU and LOPIX marks | The four `ltu-docs/logos/` images match the files `ltu-university-wordmark.png`, `ltu-university-emblem.png`, `lopix-tech-emblem.png` and `lopix-os-wordmark.png` byte-for-byte. Their current total is about 2.9 MB before any favicon. Current entry references three of them. | Clear for publication, generate size-appropriate transparent variants, retain the aspect ratios, avoid layout shift with dimensions, and preserve the source originals privately. |
| YEDA | `yedalogoanimation.webm` about 3.0 MB, `yedachatanimation.webm` 5.2 MB, `LASTyedaintro.webm` 6.1 MB by decimal size. Sampled frames and the `Yeda/Content/yeda-avatar.png` fallback show the historical crest-like chest mark matching H03/H05. | Keep gateway and empty-chat animation visual roles. Replace/re-render only approved media and begin with a safe still. Load motion on intent. |
| YAZA | `logoyazaanimation.webm` about 3.1 MB and `LASTyazaintro.webm` 5.7 MB. Sampled frames show the code-symbol robot, with no obvious former institution mark in the reviewed frames. | Preserve the compact terminal identity. Use a cleared static or compressed preview after full-sequence and rights review. |
| YORA | `yora-intro2.webm` about 6.3 MB and `yoraiconanimation.webm` 5.0 MB. Former mark is visible in D34 and sampled intro/icon frames. | Use a cleared poster first. A retained transition should be skippable and visually equivalent with motion off. |
| Heavy entry paths | The seven WebM files total about 34.3 MB decimal. `AdminLog/Index.cshtml` has three video tiles with `preload="auto"`. YEDA chat already has a lazy video creation path. | Use route-scoped lazy loading for media and charts. Preload only the critical entry logo variant. Use a static preview to avoid simultaneous autoplay downloads. |
| Static runtime | Chart.js is page-local in MVC. Timetables, roster filters and role projections can work with compact fixtures. Current visual evidence is largely one desktop browser. | Bundle scoped shared CSS and small per-role/module chunks. Load detailed fixtures on entry to demo and playback data when opening a module. Manage canvas lifecycles and test keyboard, mobile, WebM fallback and print in representative Chromium, Firefox and Safari/WebKit runs. |

Use a performance checkpoint after the first vertical slice. On a cold static entry, verify the Network panel shows no videos, charts, backend requests or third-party fonts. Measure transferred bytes and responsiveness with a throttled desktop and mobile profile. Keep first-load budgets provisional until the logo and component prototype are measured.

# 17. Security, Privacy and Publication Boundaries

### Credential loading and exposure

**OBSERVED** The working `OBSbbs/Web.config` and the committed pre-R0 version contain populated secret-bearing fields. Key presence and equality were compared without reproducing values. Current environment-variable values, provider account status and credential validity are UNVERIFIED. Treat committed credentials that may still work as exposed and rotate promptly through owner-managed channels. Use newly issued secrets only via a secure, local or deployment-managed configuration. Keep the canonical repo private pending a separate release decision.

| Area | Keys and precedence | Risk and next verification |
| --- | --- | --- |
| YEDA provider | `Yeda/Core/YedaAyar.cs`: process-visible `YEDA_AI_KEY` takes precedence over `Yeda.Ai.ApiKey` in app settings. `Yeda.Ai.Provider`, `Yeda.Ai.Model` and `Yeda.Ai.Enabled` are app settings. Current source supports Gemini and Anthropic. | High. Populated tracked fallback. Replace the fallback and verify configured provider and least-privilege credential through a separate approved task. |
| YEDA Notion | Process-visible `YEDA_NOTION_TOKEN` then `Yeda.Notion.Token` · `Yeda.Notion.PageId` and `Yeda.Notion.Enabled` are app settings. | High token exposure. Page ID is sensitive destination metadata. Verify destinations and minimization independently. |
| YEDA gateway | `Yeda.Gate.Password` via app settings with an in-code fallback. Gateway session marker and real SIS session play different roles. | High for external exposure. Use actual authentication/authorization and review direct endpoints. Retire default and committed gate credentials. |
| YAZA Gemini and gateway | `Yaza/Llm/GeminiIstemci.cs` checks `YAZA_GEMINI_API_KEY` Machine → User → Process, returns empty when unavailable, and reads `YazaLlmAktif` and `YazaGeminiModel` from app settings. `YazaGeminiApiKey` is populated in history but the current client uses the environment lookup. `YazaParola` is read by `YazaGuvenlik` with an in-code fallback. | High. Rotate old key if previously usable, even if unused by this client path. Review scope precedence on the staged worker and retire gate fallback. |
| YORA provider and Notion | `Yora/Llm/YoraAiKapisi.cs` shares YEDA provider and API key. `Yora.Ai.Enabled`, `Yora.Ai.CanliModel` and `Yora.Ai.RaporModel` are YORA app settings, with model fallbacks through YEDA. `YoraNotionServisi` uses the shared YEDA token and `Yora.Notion.PageId` / `Yora.Notion.Enabled`. | High shared credential and outbound context risk. Test independent enablement and isolate destinations and permissions. |
| SQL and logging | `DersSecimDBEntities` in `Web.config` supplies the EntityClient connection. Current configuration uses integrated security. Startup separately configures `log4net.config`, whose ADO.NET target names the same catalog on a different server or instance. | Medium/high environment coupling. Verify worker identity, both database targets and actual logging precedence in isolated staging. Keep connection details out of the public build. |

### Public demo

- Publish an allowlisted build output containing HTML, hashed CSS/JS, approved fonts/icons/logos/media, fictional fixtures, license notices and public-safe copy. Scan the actual output, archives and public source maps for credentials, private identifiers, live URLs and data. Use a restrictive content policy consistent with the chosen intake link and static assets.
- Exclude source-derived operational scripts, private screenshots, archived prompts and reports, DB backup and SQL data exports, private tools and configuration. The tracked extensionless database backup and the root SQL export are separate from the signed-off fixture pipeline. YEDA source includes private RAG artifacts, and YORA report metadata needs redaction review.
- Inspect app bytes, requests and storage during demo navigation. Expect no SIS, SignalR, AI provider, database or analytics calls unless an independently approved feature changes the public scope. Limit approved intake to a deliberate visitor action. Remove private hostnames and QR assets from public materials.
- Confirm owner/employer and third-party permission for every approved extract, including UI code, original icons, logos, module art, and recorded evidence. Vendor notices and approved component licenses travel with the build when required. Rights for original layouts and assets remain UNVERIFIED. If permission is narrower, derive visual fidelity from allowed design references and approved equivalents. Preserve truthful internship provenance in owner-approved case-study copy.

### Controlled live application

| Finding | Evidence and release consequence |
| --- | --- |
| Anonymous Home diagnostic | `HomeController.AyarTest` is anonymous and invokes the YAZA assistant path and returns settings/diagnostics. Remove from the external publish profile or gate it server-side before enabling external access. Keep `DevSandboxController` internal. Its current source produces a dry-run AI report from in-memory log context. |
| YORA transport and dispatch | `Startup.cs` maps SignalR when enabled. `YoraHub` source has no explicit Hub authorization attribute and client-callable telemetry/log and diagnostic operations. Main controller uses Admin role checks and protected posts on many operations. Review hub permissions independently and disable diagnostic dispatch for visitor profiles. A controller guard alone cannot establish hub authorization. |
| YORA mobile and sandbox boundaries | Mobile controller has a separate PIN/token/active-run filter and throttling. `Yora/Gecis` explicitly allows anonymous access. `YazaSandboxController.Index` intentionally exposes a sandbox summary to support a student walkthrough. Verify intended audiences, summaries and logs at direct entry points before connecting the tunnel. |
| Session, cookies and ownership | Forms config allows non-Secure cookies and the configured Forms timeout is long. Logout is GET. `SifreHelper.cs` uses legacy PBKDF2 settings. Inspect actual tickets/cookies, apply TLS and staged security defaults, and plan compatible hash migration or disposable evaluation accounts. Check session expiration, auth filter ordering, admin versus instructor access, student's own records and advisor/course ownership. |
| Provider context and encoding | Review data fusion, prompt bounds, masking, status/error replies, report formatting, dynamic HTML, CSV export and output encoding. Limit outbound AI/Notion context and block it by default for evaluation unless cleared. Disable live promotion, irreversible writes and operations for visitor accounts. |
| Dependencies | Manifest pins OWIN 2.1.0, flagged with high-severity advisories by NuGet. Bootstrap 4 is end of life. Verify compatible targeted updates and binding redirects against a staging restore and tests for session, forms, dropdowns, AJAX and SignalR. A full advisory scan and deployment test remain open. [Microsoft.Owin package](https://www.nuget.org/packages/Microsoft.Owin/2.1.0) · [Bootstrap 4 end of life](https://getbootstrap.com/docs/4.6/end-of-life/) |

**PROPOSED** Controlled access uses separate IIS publish output, a fictional or cleared evaluation database, restricted outbound credentials, disposable accounts, a scoped Access policy and an operator-run availability window. Validate authorization and data boundaries from the permitted and denied viewpoints before onboarding evaluators. Keep production-like operations isolated from original development material.

# 18. Full Application Revision Findings

| Status | Finding and roadmap action |
| --- | --- |
| OBSERVED · R1 identity | R1.1 supplies LTU favicon and four project Content logo entries. Rebranded login, dashboard shell and module text are visible. Home and current persona changes appear in the revision diff. Update the handbook baseline. Preserve `OBSbbs` internals and existing academic semantics. |
| OBSERVED · R1 remaining media | Current YEDA and YORA sampled videos retain crest-like marks. Screenshot rows also show former institutional email domains in captured accounts. Treat source identifiers, stored data and visible branding as distinct work. Approve an art replacement or poster and verify full videos/fallbacks, role shells, title/favicons, unauthenticated paths and in-browser media behavior. |
| OBSERVED · R1/R3 logo detail | The R1.1 diff in `Giris.cshtml` removed supporting-logo opacity, grayscale and 2 px hover lift transitions, and retained layout and sizing. Runtime appearance is UNVERIFIED. Treat restoration as small polish and respect reduced-motion preferences. |
| OBSERVED · R3 project packaging | Current project contains the four LTU images and no obsolete explicit image item surfaced in this check. Physical live assets such as `images/yedalogoanimation.webm`, `images/yora-intro2.webm` and `Yeda/Content/yeda-avatar.png` are still referenced and lack explicit Content entries. `MvcBuildViews=false`. The YORA center's current code card links to the mobile route and no longer references the old QR image identified in the previous audit. Legacy QR files remain on disk. Verify actual packaged assets, Razor and fallback paths in clean publish. |
| OBSERVED · R3 UI accuracy | Roster trash on inactive student/instructor/faculty/department rows removes only a visible row and adjusts counters. Activation has separate live actions. System Activity combines an export-prohibited banner with a report dialog and browser export code. D37 shows total selections and a separate pending count, while D49 pairs a total with pending-language copy. Confirm which counts the profile intends to label and derive them independently in the demo. |
| OBSERVED · R2/R4 language | Turkish remains default in MVC and widespread in Razor, forms, messages and scripts. YEDA/YORA/YAZA integration names and semantics are stable portfolio elements. Resource extraction and provider-disabled fallback verification should precede AI language polish. Do not infer provider health from assistant output. |
| UNVERIFIED · R3/R5 readiness | Clean restore, publish contents, logger behavior, role transfer, mobile UI and mixed Bootstrap runtime behaviors remain untested. The Release transform only removes the compilation debug attribute. Previous MSBuild success is a historical baseline. Test Windows/IIS staging with explicit environment settings and role-boundary checks after focused fixes. |
| Release requirement · R6/R8 | Resolve credential exposure, private artifact allowlist, rights, diagnostics and authorization before an external live session. Resolve rights, fixture privacy and static build evidence before public demo release. Handle history separately under owner control. |
| PROPOSED · R7 revision | Replace the screenshot-led showcase milestone with the high-fidelity interactive scope in §19. Keep a short case study and approved visuals as optional entry support. Make live access a separately reviewed handoff. |

# 19. Demo Scope Options

| Option | Visitor coverage | Relative effort and trade-off |
| --- | --- | --- |
| Lean demo | Login-style entry and role switcher, three dashboards, admin students list/detail, student course selection and selected courses, advisor approval, compact scripted previews of all three modules. | Lowest. Demonstrates one connected journey but offers limited grading, academic records and module detail. |
| **Recommended high-fidelity demo** | All essential P0 screens plus relevant P1 depth. Admin filters, term/faculty/department, course and profile tabs, representative add/edit forms, approval, audit and grades. Student selection, timetable, grades/transcript, retakes, graduation and advisor/profile. Instructor advisee records, approval, schedule and grading. Interactive YEDA chat/drawer, YAZA proposal/sandbox/history, and YORA playback/report. | Medium-high. Shared components and a single fixture contract keep effort bounded. Supports the strongest portfolio walkthroughs with public-safe interactions. Use contextual restrictions for large irreversible live operations. |
| Extended replica | More P2 forms and branches, print/export examples, expanded fixture scenarios, Turkish UI, broader accessibility and viewport coverage, additional cleared recorded evidence, more module paths and comparison states. | Highest. Extra work concentrates in uncommon states, responsive details, language QA and long-term maintenance. Retain the same public boundary. |

# 20. Proposed Development Families and Dependencies

| Family | Dependency and checkpoint |
| --- | --- |
| Demo foundation | Owner confirms allowed assets, framework prototype scope and role-switch treatment. Define static route manifest, fixture schema, terminology and component boundaries. Checkpoint a direct-linkable, resettable Admin → Student → Instructor shell with responsive and accessibility behavior. |
| Demo academic flows | Depends on foundation, then split shared tables/forms, admin detail depth, student records and advisor/grading paths into related tasks. Checkpoint a full selection → decision → schedule flow, published/draft grading preview, two-page roster and one keyboard walkthrough. |
| Demo module presentation | Scope YEDA, YAZA and YORA in separate groups after the shell, design tokens and local adapter interfaces are known. Roles/academic figures and YAZA demo overlay need the same fixture contract. Module work can otherwise proceed independently. Owner verifies media treatment and each stage against the current captures. |
| Demo release | Integrate approved entry actions and separately confirmed live-access destination. Validate refresh/back, reset, data coherence, privacy allowlist, no backend traffic, no motion/audio surprises, responsive layout and English microcopy. Verify an artifact built from the isolated project only. |
| REV core and localization | R1 asset clearance and responsive verification, R2 resource strategy, R3 targeted issues and dependency review. Can run independently of demo implementation. Agree terminology and approved visuals once for both. |
| REV integrations and readiness | R4 provider/config security and real module behavior, then R5 clean publish and smoke checks. R6 live access depends on staged security gates and publish clearance. R7 portfolio integration follows demo readiness. R8 documents reproducible setup, private/public scope and case-study provenance. |

Codex can implement scoped routes, components, fixtures, adapters, checks and documented release inventories after decisions are captured. Owner reviews assets, visual equivalence, terminology, public wording and the controlled-live model. Keep handoffs to baseline SHA, scope and known deviations, touched paths, verification, unresolved decisions and the next dependency. Let the owner control Git commits. This audit supplies inputs for `REV_HANDBOOK_FINAL.md` and `DEMO_HANDBOOK_FINAL.md`.

# 21. Risks, Blockers and Open Decisions

| Priority | Risk or decision | Resolution criterion |
| --- | --- | --- |
| Public release blocker | Publication permissions for original UI code, employer-derived art, vendor assets, marks and evidence. | Owner-approved allowlist or cleared substitute for each asset and code family. |
| Public release blocker | Accidental transfer of historical records, identifiers, credential material or internal telemetry. | Fictional data provenance, exported artifact scan, route/network test and owner review. |
| Live release blocker | Committed credentials, anonymous diagnostics, hub/sandbox/direct-route boundaries and unknown clean-publish behavior. | Rotated credentials, isolated staging, approved hardening and passed protected/end-to-end checks before any external exposure. |
| Implementation risk | Same text and visuals spread across inline Razor, CSS, JavaScript and the module surfaces. | Compare against the screenshot IDs and source matrix. Lock reusable tokens and shared components after the first journey and verify captured and source-only states. |
| Implementation risk | Cross-role state resets accidentally on navigation or leaks between models. | Prototype direct links and memory persistence in one browser session, verify reset and reload, and derive view counts from shared records. |
| Evidence gap | Mobile behavior, QR targets, full asset frames, true simulation performance, provider health, licensing and runtime publish status. | Use cleared art or interim posters and synthetic playback now. Verify live claims and edge cases in separate approved work. |
| Owner decisions | Exact media treatment, intake destination and copy, optional Turkish timing, chart/copy vocabulary, live evaluation window and repository/release boundary. | Record decisions in the two final handbooks after reviewing the first visual and data-contract checkpoint. |

# 22. Recommended Next Actions

### Owner and manual actions

1. Confirm publication rights and approve a minimal asset list and media fallback. Keep private references outside public outputs.
2. Rotate potentially usable committed provider, Notion and gateway credentials through approved mechanisms. Confirm which credentials can be retired. Review the external live-access posture separately.
3. Choose the intake contact or form, privacy wording and administrative owner. Review the login CTA order and the first vertical slice on desktop/mobile.
4. Decide whether to release scoped technical metrics later. Approve definitions, date, provenance and redacted evidence before reuse.

### Future Codex implementation actions

1. Prototype the static entry, role shell, route manifest and coherent fixture model in the agreed independent workspace. Verify reset and deep links.
2. Implement the linked academic journey and representative admin forms, grade worksheet and record detail, then extend via the coverage matrix.
3. Reproduce module UI from approved styles with prerecorded or synthetic fixture adapters. Add state, accessibility, asset and network verification.
4. For REV work, prepare a separate targeted credential/publish/authorization remediation plan and verify in isolated staging once authorized.

### Decisions for ChatGPT and the owner

1. Turn this audit into the two separate final handbooks and adopt the recommended scope or choose a deliberate lean first release.
2. Choose persistent client routing after the spike and agree on release repository/hosting boundaries.
3. Choose the English academic terminology, Turkish release sequencing, balance of locally simulated and restricted writes, and whether sanitized recordings will supplement synthetic playback.

# 23. Final Assessment

The high-fidelity interactive LTU SIS demo is feasible as a static frontend and can show the depth of the three academic roles and three modules through shared fictional data. An Astro build with a small interactive demo shell offers a practical balance of fidelity, state consistency and static deployability. The first acceptance checkpoint should be a complete selection-and-advisor-decision journey with a nested academic record, a working reset and static deep links. Proceed to broader coverage after that checkpoint and require rights, data isolation and output verification for release. Treat any protected live evaluation as its own launch decision and preserve the original application's engineering and provenance.
