<p align="center">
  <img src="ltu-docs/media/brand/ltu-crest.png" width="141" alt="LOPIX Tech University crest">
</p>

<h1 align="center">LOPIX Tech University — Student Information System</h1>

<p align="center"><b>A full-stack academic management system with transactional workflows, dedicated mobile interfaces and three AI-assisted engineering modules.</b></p>

What began as a course registration assignment during my six-week software engineering internship grew into a broader academic platform, covering relational database design, concurrent enrollment, advisor approvals, grade finalization and academic records.

Beyond the academic system, I developed **YEDA, YAZA and YORA** to address three problems I met along the way: understanding system behavior, experimenting with controlled configuration changes and investigating concurrent workloads.

<p align="center">
  <a href="https://projects.lopix.dev/live/ltusis-demo/">
    <img src="https://img.shields.io/badge/INTERACTIVE_LIVE_DEMO-Explore-991B1B?style=for-the-badge" alt="Interactive Live Demo">
  </a>
  <a href="#engineering-documentation">
    <img src="https://img.shields.io/badge/ENGINEERING_DOCUMENTATION-Read-334155?style=for-the-badge" alt="Engineering Documentation">
  </a>
  <a href="https://github.com/LOPIXdev/lopix-tech-university-sis-demo">
    <img src="https://img.shields.io/badge/DEMO_REPOSITORY-GitHub-24292F?style=for-the-badge&logo=github" alt="Demo Repository">
  </a>
</p>

## Engineering Documentation

Throughout my internship and subsequent development, I maintained a detailed engineering archive in Notion, documenting not only the final system but also the process behind it.

The archive includes foundational learning, technical research, development planning, architectural decisions, implementation steps, failed attempts, debugging, refactoring, and validation records.

Three development documents are available in English, while the original technical learning archive is preserved in Turkish.

| Document | Content | Language |
| --- | --- | --- |
| [Implementation & Progress Records](ltu-docs/media/notion-docs/implementation-progress.en.md) | Detailed implementation history, source code excerpts, database changes, debugging, regression checks, and YORA simulation reports. | English |
| [Original Technical Learning Archive](ltu-docs/media/notion-docs/education-notes-TR-original.md) | The original collection of technical learning notes, research, practical exercises, code examples, and concept explanations. | Turkish (Original) |
| [Daily Planning & Development Schedule](ltu-docs/media/notion-docs/daily-planning-and-schedule.en.md) | Phase-by-phase development planning, technical tasks, business rules, checkpoints, test scenarios, and definitions of done. | English |

> These documents are historical engineering records, not specifications of the current system. They preserve the project's evolution, including experimental approaches, superseded decisions, mistakes, and the gradual transition from manual development to AI-assisted engineering.

<p align="center">
  <a href="ltu-docs/media/originals/desktop/hero-admin.png">
    <img src="ltu-docs/media/originals/desktop/hero-admin.png" width="95%" alt="Administrator dashboard">
  </a>
  <br>
  <sub><b>Administrator Dashboard</b></sub>
</p>

<p align="center">
  <a href="ltu-docs/media/originals/desktop/hero-student.png">
    <img src="ltu-docs/media/originals/desktop/hero-student.png" width="95%" alt="Student dashboard">
  </a>
  <br>
  <sub><b>Student Dashboard</b></sub>
</p>

<p align="center">
  <a href="ltu-docs/media/originals/desktop/hero-instructor.png">
    <img src="ltu-docs/media/originals/desktop/hero-instructor.png" width="95%" alt="Instructor and advisor dashboard">
  </a>
  <br>
  <sub><b>Instructor / Advisor Dashboard</b></sub>
</p>

<p align="center">
  <sub>Three academic roles in one connected system, with English and Turkish interface support.</sub>
</p>

<p align="center">
  <b>50+</b> hours of foundational learning · <b>183</b> main-system commits reviewed, as of 26 Nov 2026<br>
  <b>3</b> academic roles: Administrator, Student, Instructor / Advisor · <b>3</b> engineering modules: YEDA, YAZA, YORA
</p>

I began with learning rather than building. My learning archive records more than 50 hours on SQL Server, relational design, C# and MVC, and the first commits were written by hand, with AI used mostly as a technical reference. Conversations with university academic staff shaped how grading and finalization work. As the system grew I brought in coding agents for much of the implementation, while the requirements, architecture, debugging, testing and documentation stayed my responsibility.

<p align="center">C# · ASP.NET MVC 5 · Entity Framework 6 · SQL Server · SignalR</p>

<p align="center"><a href="#academic-system">Academic system</a> · <a href="#academic-workflows">Workflows</a> · <a href="#desktop-and-mobile-experience">Mobile</a> · <a href="#beyond-the-sis">YEDA, YAZA, YORA</a> · <a href="#system-architecture">Architecture</a> · <a href="#development-journey">Journey</a> · <a href="#interactive-showcase">Showcase</a></p>

A separate interactive showcase (Astro, Preact, TypeScript) runs on fictional data and never touches the original backend. It has no public address yet; the [Interactive showcase](#interactive-showcase) section explains how the two applications differ.

## Academic system

The system is organized around academic relationships: faculties and departments, students and instructors, courses and their term-specific offerings, enrollments and assessment results. Those relationships drive the rules each role works under.

- **Administrator:** manages academic structures, terms, users, course offerings and policies, and oversees grades, academic progress and audit activity.
- **Student:** selects courses, follows advisor decisions and weekly schedules, and views published grades, GPA, transcripts, previous attempts and graduation progress.
- **Instructor / Advisor:** manages assigned courses and advisees, reviews enrollment requests, configures assessments and enters grades within authorized scope.

## Academic workflows

### Course registration and advisor approval

A course request has to pass more than form validation. The selection window must be open, the student eligible, the credit load within the limit, the timetable free of conflicts and the section's capacity not yet used up. The request then waits for the student's advisor, who approves or rejects it, and that decision becomes part of the student's academic state. Repeat-course rules apply too, which is why the advisor panel flags a retake.


<p align="center">
  <a href="ltu-docs/media/originals/desktop/academic-course-selection.png">
    <img src="https://github.com/user-attachments/assets/deaa70ea-36b3-4ab3-968c-eccb8fbc8e73" width="95%" alt="Student course selection interface">
  </a>
  <br>
  <sub><b>Admin — Student Details</b>
</sub>
</p>

<p align="center">
  <a href="ltu-docs/media/originals/desktop/academic-advisor-approval.png">
    <img src="https://github.com/user-attachments/assets/161f1d2d-ffe7-42d6-8b0a-d2bacdce8f45" width="95%" alt="Advisor course approval panel">
  </a>
  <br>
  <sub><b>Admin - Instructor Details</b></sub>
</p>

### Grade integrity and academic records

Grading follows one rule that came out of those conversations with academic staff. Instructors must be able to revise draft marks, but finalized results must not stay open to ordinary edits, and a correction after finalization has to be a deliberate, recorded act.

- **Editable draft marks.** Each course defines its assessment components and weights. Instructors enter and revise marks, and drafts stay hidden from students.
- **Calculation and publication.** Grades are calculated from the weighted components, then sealed and published by the instructor. Published results feed term summaries, GPA and transcripts.
- **Sealed academic results.** A sealed course is no longer open to ordinary edits.
- **Authorized reopening.** Only an administrator can reopen a sealed course, and the dialog asks for a written reason that the audit record keeps.

<p align="center">
  <a href="ltu-docs/media/originals/desktop/academic-grade-draft.png">
    <img src="ltu-docs/media/originals/desktop/academic-grade-draft.png" width="95%" alt="Instructor grade entry with weighted assessments, draft marks and grade publication controls">
  </a>
  <br>
  <sub><b>Instructor — Grade Entry & Publication</b><br>Draft marks, weighted assessments and the Seal and Publish action.</sub>
</p>

<p align="center">
  <a href="ltu-docs/media/originals/desktop/academic-grade-reopening.png">
    <img src="ltu-docs/media/originals/desktop/academic-grade-reopening.png" width="95%" alt="Administrator grade management with an authorized reopening dialog">
  </a>
  <br>
  <sub><b>Administrator — Authorized Grade Reopening</b><br>The reopening dialog requires a written justification before a sealed course can be reopened.</sub>
</p>

<details>
<summary><b>Additional academic capabilities</b></summary>

- Academic term management, manual closure of selection periods and dependency-aware administrative changes.
- Capacity and credit limits, timetable conflicts, withdrawals and repeat-course rules.
- Approval history with decision status and rejection reasons.
- Weighted assessments, mark validation, grade calculation, sealing and administrative reopening.
- Term summaries, GPA, transcripts, course-attempt history and a preliminary graduation eligibility assessment. The latter is a screening step, not a complete curriculum-based degree audit.
- System activity, audit history, validation feedback and reporting.

</details>

## Desktop and mobile experience

The phone interfaces are designed for small screens in their own right, not shrunken copies of the desktop pages. Navigation collapses behind a menu button. Each role dashboard reorganizes its information into summary cards with academic indicators such as GPA, credit load, graduation progress and pending approvals, so the most useful state comes first. Forms and filters are adapted to small screens.

Students follow their course selections, credit load and approval states, instructors review and decide on advisee requests, and grade-entry controls are available from a phone. Dense grade tables and timetables keep their columns and scroll horizontally where they must, and instructors get a day-based view of their teaching schedule. I have not verified these layouts across the wider range of phones and browsers.

<p align="center">
  <a href="ltu-docs/media/originals/mobile/mobile-admin-dashboard.png"><img src="ltu-docs/media/originals/mobile/mobile-admin-dashboard.png" width="32%" alt="Administrator mobile dashboard with a collapsible navigation button and academic summary cards"></a>
  <a href="ltu-docs/media/originals/mobile/mobile-student-dashboard.png"><img src="ltu-docs/media/originals/mobile/mobile-student-dashboard.png" width="32%" alt="Student mobile dashboard with GPA, credit load, graduation progress and pending approval cards"></a>
  <a href="ltu-docs/media/originals/mobile/mobile-instructor-dashboard.png"><img src="ltu-docs/media/originals/mobile/mobile-instructor-dashboard.png" width="32%" alt="Instructor mobile dashboard with pending advisor approvals, advisees, course load and grade publishing rate"></a>
  <br><sub><b>Administrator</b> · <b>Student</b> · <b>Instructor / Advisor</b> (left to right)<br>The original application on a phone, with a dedicated session for each academic role. </sub>
</p>
<p align="center">
  <a href="ltu-docs/media/originals/mobile/mobile-admin-student-management.png">
    <img src="ltu-docs/media/originals/mobile/mobile-admin-student-management.png" width="32%" alt="Mobile student management with filters, student records and administrative controls">
  </a>
  <a href="ltu-docs/media/originals/mobile/mobile-admin-course-catalog.png">
    <img src="ltu-docs/media/originals/mobile/mobile-admin-course-catalog.png" width="32%" alt="Mobile course catalog showing business rule BR-11 preventing course deactivation while approved students exist">
  </a>
  <a href="ltu-docs/media/originals/mobile/mobile-admin-student-analytics.png">
    <img src="ltu-docs/media/originals/mobile/mobile-admin-student-analytics.png" width="32%" alt="Mobile academic analytics showing interactive GPA trends and course outcome distribution">
  </a>
  <br>
  <sub><b>Student Management · Business Rule Enforcement · Academic Analytics</b><br>Administrative workflows, validation feedback and interactive academic charts adapted for mobile use.</sub>
</p>

YORA has a mobile interface of a different kind, a remote controller for its desktop operations center. It is covered under [Beyond the SIS](#beyond-the-sis) and is not a fourth academic role.

## Beyond the SIS

Each of the three engineering modules has a different responsibility and its own limits.

### YEDA: contextual engineering assistant

As my learning archive grew, finding the right explanation while working inside the application got harder. YEDA puts selected runtime context, such as recent requests with their status and timing, next to retrieval from my development documentation. It can explain a rule or an operation in context, summarize a session and export learning records, with a model provider behind the assistant.

Its purpose is observation and learning, not editing academic data. Retrieval brings existing documents into an answer; it does not mean the model was trained on them.

<p align="center"><a href="ltu-docs/media/originals/desktop/yeda-contextual-assistant.png"><img src="ltu-docs/media/originals/desktop/yeda-contextual-assistant.png" width="92%" alt="YEDA assistant panel explaining the last request next to a live request telemetry list and the system activity table"></a><br><sub>YEDA explaining a request in context, beside the live request telemetry. The audit table uses Turkish domain labels.</sub></p>

### YAZA: controlled configuration assistant

YAZA asks a narrower question: how can a natural-language request become a bounded configuration experiment without making the language model an unrestricted database operator?

A request is turned into a typed proposal against an allowlist of settings. Deterministic validation restricts the supported operations and values, and an operator has to approve the proposal explicitly before anything runs. Approval applies the change in a **test environment**: a temporary, process-wide configuration override with no database write, which can be inspected on the live screens. **Cancel test** discards the override and leaves the stored value as it was. **Promote to live** is a separate, deliberate action that needs its own authorization and goes through a privileged live-write path; the console log for that path lists saving the previous value, a database transaction and an audit record. If a live change has to be undone, that is a further explicit step that restores the saved previous value. A test override never becomes a permanent database change by itself. The side panel lists what YAZA may change: each setting shows its current value, its allowed range where one exists, and a risk level.

**Request → Validate → Approve → Test → Promote or restore**

<p align="center">
  <a href="ltu-docs/media/originals/desktop/yaza-sandbox.png"><img src="ltu-docs/media/originals/desktop/yaza-sandbox.png" width="90%" alt="YAZA console with a TEST ENVIRONMENT ACTIVE card for a credit limit change, the message that no database write was made, Promote to live and Cancel test buttons, and a side panel of allowed settings with ranges and risk levels"></a>
  <br><sub>The temporary test environment is active. The console reports that no database write was made, and Promote to live and Cancel test are both available.</sub>
</p>

<p align="center">
  <a href="ltu-docs/media/originals/desktop/yaza-rollback.png"><img src="ltu-docs/media/originals/desktop/yaza-rollback.png" width="90%" alt="YAZA console log with database transaction messages for a credit limit update and a final message that the change was rolled back and the previous value restored"></a>
  <br><sub>A later console log for the same kind of change: transaction messages, then a message that the previous value was restored.<br>A log message does not establish the persisted database state. These are separate captures of a credit-limit change from 30 to 35.</sub>
</p>

The test environment is a process-wide override, so it offers no per-user isolation, and recovery is not guaranteed to be atomic across every failure mode. The application's control logic, not the model, defines what YAZA may do.

### YORA: operations and risk analysis

YORA runs bounded, in-process concurrent scenarios against SQL shadow tables to study academic rules under simulated activity. Operation outcomes and timing samples feed a SignalR-enabled dashboard, scenario views and a closing report, and a database verification step compares selected database counts. It is a spot check on chosen counts, not a verification of the whole database or of its isolation. AI-assisted commentary and report interpretation sit next to the measured data, with a local reporting fallback.

<p align="center"><a href="ltu-docs/media/originals/desktop/yora-command-center.png"><img src="https://github.com/user-attachments/assets/b78f4956-abba-4a7e-9b38-b75ddc625928" width="92%" alt="YORA command center during a run, with concurrent users, operations per second, latency, gate utilization and CPU readouts, throughput and latency charts, an AI commentary panel and a live feed of operation outcomes with timings"></a><br><sub>The operations command center mid-run: readouts, throughput and latency charts, the live operation feed, scenario and security feeds, and controls for the closing report and database verification. </sub></p>
<p align="center"><a href="ltu-docs/media/originals/desktop/yora-command-center.png"><img src="https://github.com/user-attachments/assets/36991c1b-c224-445a-aede-51142896356a" width="92%" alt="YORA command center during a run, with concurrent users, operations per second, latency, gate utilization and CPU readouts, throughput and latency charts, an AI commentary panel and a live feed of operation outcomes with timings"></a><br><sub>Detailed report and optimization notes generated by YORA AI, following a series of tests conducted using real-world data and scenarios—such as bulk course selection, brute-force attacks, and SQL injection—that might occur in actual operational environments. </sub></p>
You can also access a sample report output <a href="https://github.com/LOPIXdev/lopix-tech-university-sis/blob/main/ltu-docs/media/notion-docs/implementation-progress.en.md#05122026-1438--yora-yora-sahne-akisi--550-users--787-operationssec--local"><ins>here</ins></a>. <br>


A dedicated mobile remote lets an operator adjust the workload from a phone while watching that desktop dashboard.

<p align="center"><img src="https://github.com/user-attachments/assets/c4d53bd8-ac11-4324-8332-ceb8f153d01c" width="86%" alt="Recording of the YORA mobile remote controlling the desktop operations dashboard"><br><sub>The mobile remote controlling the simulated workload while the desktop dashboard responds. </sub></p>

YORA measures a controlled shadow workload, not production HTTP throughput. Target user counts and operation rates are simulation settings and readings, not production traffic. The shadow model and scenario coverage differ from the normal academic execution paths, so a run does not certify those paths, and recorded runs have surfaced validity and database-comparison warnings. The report states these limits next to the numbers.

## System architecture

The application is a layered ASP.NET MVC system. Role-specific Razor views talk to controllers and authorization filters, C# domain services implement the academic rules and transactional operations, and Entity Framework maps a database-first SQL Server model. Audit records and the engineering tools extend these paths without replacing the deterministic business logic.

```mermaid
flowchart LR
    subgraph APP["Core Academic System"]
        UI["Razor UI<br/>Desktop / Mobile"]
        MVC["MVC Controllers<br/>Authorization"]
        SVC["Domain Services<br/>Rules / Transactions"]
        EF["Entity Framework 6"]
        DB[("SQL Server")]

        UI --> MVC --> SVC --> EF --> DB
    end

    subgraph TOOLS["Engineering Modules"]
        YEDA["YEDA<br/>Context & Retrieval"]
        YAZA["YAZA<br/>Configuration Control"]
        YORA["YORA<br/>Workload Analysis"]
    end

    AUD["Audit & Telemetry"]
    SH[("Shadow Tables")]
    REP["Live Reports"]

    MVC --> AUD
    SVC --> AUD
    AUD --> YEDA
    YAZA --> SVC
    YORA --> SH
    YORA --> REP
```

<sub>Logical architecture of the original application, not a deployment diagram.</sub>

| Area | Implementation |
| --- | --- |
| Application | C#, .NET Framework 4.7.2, ASP.NET MVC 5 |
| Data access | Entity Framework 6, Database First (EDMX) |
| Database | SQL Server: relational constraints, indexes and transactional operations |
| Web UI | Razor, Bootstrap, jQuery/AJAX, desktop and mobile layouts |
| Identity | Forms Authentication, session handling, role and object-level checks |
| Observability | log4net, audit history, error handling |
| Real-time updates | OWIN / SignalR where used |
| AI integration | Contextual retrieval, model providers,<br>bounded proposal and report workflows |
| Languages | English and Turkish interface |

## Engineering challenges

### The last available course seat

One of the first backend problems was the race for the last seat in a course. Two requests can both look valid if availability is checked apart from the transaction that consumes the capacity, and a warning in the browser cannot protect that.

The selection path therefore uses transactional operations, database locks and guarded capacity updates. Credit and timetable checks also have to account for overlapping requests from the same student. A historical manual test recorded a competing request being rejected once the remaining seat was taken. That documents the scenario as it was then; it does not certify every concurrent path in the current build.

### Authorization and relational integrity

Hiding a button in a role-specific interface does not protect the operation behind it, so the application checks roles and ownership on the server, with validation and audit records. Administrative changes have to respect the dependencies between academic entities, and grade finalization is a state transition, not an unrestricted update.

## Development journey

I started with SQL Server, relational database design, a C# refresher and small MVC and Entity Framework exercises. By my own estimate, around 70–80% of that foundational learning happened without coding agents. At that stage AI was a technical reference, and I made the first commits manually. The estimate covers the learning stage only, not the finished codebase.

As the application grew I relied more on coding agents for implementation, and kept the requirements, architecture, acceptance cases, debugging and manual validation myself. I did much of the extra work on the AI-related modules outside regular internship hours.

| Period | Development focus |
| --- | --- |
| **3–12 Aug 2026** | 50+ hours of foundational learning and practice applications. |
| **13–26 Aug** | Relational modeling, MVC foundation, academic roles,<br>enrollment and advisor decisions. |
| **Late Aug – early Sep** | YEDA and YAZA: contextual assistance and controlled policy experiments. |
| **Early Sep** | Expanded academic model, grading, transcripts, repeat rules, timetables<br>and YORA workload scenarios. |
| **Sep 2026** | Validation, interface work, the presentation on 9 September<br>and internship completion on 11 September. |
| **Nov 2026** | LTU portfolio identity, English interface support<br>and the separate interactive showcase. |

For a deeper look into the learning process, technical planning, implementation decisions, and validation history behind this project, explore the [Engineering Documentation](#engineering-documentation) archive, including the original Turkish technical learning notes.

<h3>Illustrated Engineering Development Journal</h3>

<p>
  A chronological engineering record covering six weeks of
  foundational learning, technical planning, implementation,
  architectural decisions, debugging, and iterative refinement.
</p>

<p align="center">
  <a href="ltu-docs/publications/engineering-development-journal.en.pdf">
    <img
      src="ltu-docs/publications/engineering-development-journal-cover.png"
      width="35%"
      alt="Illustrated Engineering Development Journal">
  </a>
</p>

<p align="center">
  <b>6 Weeks · 30 Working Days · 227 Recorded Hours</b>
  <br>
  <sub>29 pages of illustrated engineering history.</sub>
  <br><br>
  <a href="ltu-docs/publications/engineering-development-journal.en.pdf">
    <img
      src="https://img.shields.io/badge/READ_ENGINEERING_JOURNAL-PDF-991B1B?style=for-the-badge"
      alt="Read Engineering Journal PDF">
  </a>
</p>

<p align="center">
  <img src="ltu-docs/media/journey/early-sql-practice.png" width="49%" alt="Early practice database diagram with two related tables, departments and students">
  <img src="ltu-docs/media/journey/expanded-database-model.png" width="49%" alt="Excerpt of the expanded academic database model with many related tables">
  <br><sub>Historical excerpts from my learning notes. Left: the first two-table practice schema. Right: an excerpt of the expanded academic model, shown at its original, lower resolution.</sub>
</p>

**Learning → Planning → Implementation → Manual validation → Documentation → Iteration**

I treated these as one connected record rather than separate phases. The learning archive informed a phase-based roadmap, and the roadmap and architectural decisions guided what I implemented. Implementation notes and test records captured what happened, including the problems that sent me back to earlier decisions.

## Validation and documentation

Historical manual validation covered enrollment restrictions, advisor decisions, authorization, grade workflows, relational constraints and concurrent operations. Five source-history reviews then examined 183 main-system commits through the November 2026 snapshot. They provide implementation evidence, not exhaustive runtime verification or a production or security certification. The independent showcase has its own, separate validation history.

Companion write-ups are planned for the academic workflows, mobile design, architecture and database design, each engineering module, the development history and validation. They will build on the learning archive, implementation notes and test records. Until they exist, this README stands on its own.

## Interactive showcase

The separate showcase is built with Astro, Preact and TypeScript. It uses fictional data and resettable, browser-local state, so a visitor can explore selected academic workflows without an account or the original SQL Server environment. Its role chooser is part of the demo and is not authentication.

| | Original application | Interactive showcase |
| --- | --- | --- |
| Execution | ASP.NET MVC and SQL Server | Static browser application |
| Academic actions | Backend rules, authorization<br>and persistence | Selected local interactions<br>and read-only previews |
| YEDA / YAZA / YORA | Backend-integrated<br>engineering tools | Authored responses, local experiments<br>and scripted playback |
| Access | Restricted environment | No account needed |

The two applications share no database, API or authentication session. The showcase does not send real AI requests or generate workload against the original backend.

<p align="center"><img src="ltu-docs/media/demo/demo-role-selection.webp" width="62%" alt="Role selection dialog of the interactive showcase offering Administrator, Student and Instructor, with a note that all demo data is fictional"><br><sub>Interactive showcase: role chooser with fictional data and local simulation.</sub></p>

The original application and its source remain private. A technical walkthrough may be possible on request, subject to permission and to the environment being available.

---

*LTU SIS began as an internship engineering project and was later adapted for the LOPIX portfolio. LOPIX Tech University is a fictional institutional identity; this project does not represent an operating university or claim an institutional production deployment.*
