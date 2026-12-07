# Daily Planning and Schedule

# Foundational training before the project.

Learning outcomes:

•	Basic mSQL training
•	SQL/SSMS practice
•	C# refresher + basic Git
•	HTML coding and rules
•	C# and HTML integration and rules
•	MVC theory + Routing
•	EF/DbContext theory
•	Hello World + Debugging (breakpoint)
•	Scaffolding (in a sandbox)
•	Session/Authentication theory (weekend micro-learning)
•	LINQ
•	Validation/ModelState
•	ViewModel concept
+++

# WEEK 1

http://youtube.com/watch?v=UgexYAr3heQ&list=PLKnjBHu2xXNP6Qa6u8GLawPnzo1brHZPP&index=11

**Updated and Complete SQL Watchlist**
The operators in Lesson 9 (`WHERE`, `AND`, `OR`) and the `INSERT`, `UPDATE`, `DELETE` commands in Lessons 10, 11 and 12 are at the heart of database operations (CRUD). Therefore, we need to watch the first block **through Lesson 12 without skipping anything**.
**Part 1: Fundamentals and CRUD Commands (Complete)**
• **Lesson 1 – Lesson 4:** Installation, database and table creation, data types (INT, NVARCHAR, etc.).
• **Lesson 5 – Lesson 8:** Reading data with `SELECT`, sorting (`ORDER BY`) and basic filtering.
• **Lesson 9:** Operators (`WHERE` condition, `AND`, `OR`, logical comparisons).
• **Lesson 10:** The `INSERT` command (adding new records to the database).
• **Lesson 11:** The `UPDATE` command (updating an existing record).
• **Lesson 12:** The `DELETE` command (deleting records).**Status:** All videos from Lesson 1 through Lesson 12 will be watched.
**❌ SECTION TO SKIP (Lesson 13 – Lesson 22)**
• **Why are we skipping it?** We will perform mathematical and statistical calculations such as `SUM`, `AVG`, `COUNT` in C# (LINQ), rather than in the database.
**Part 2: Table Relationships (The Heart of the Project)**
• **Lesson 23:** Related tables and the logic of primary and foreign keys.
• **Lesson 24:** Linking tables using diagrams in SSMS.
• **Lesson 25:** Rules for entering data into related tables.**Status:** Only Lessons 23, 24 and 25 will be watched.
**❌ SECTION TO SKIP (Lesson 26 – Lesson 37)**
• **Why are we skipping it?** It covers detailed functions such as changing text case and formatting dates. We will handle these in our C# code.
**Part 3: Joining and Reading Related Data**
• **Lesson 38:** Using `Inner Join` (joining and reading two tables).
• **Lesson 39:** Using `Left Join`.
• **Lesson 40:** General logic of `Right Join` and `Full Join`.**Status:** Only Lessons 38, 39 and 40 will be watched.
**❌ SECTION TO SKIP (Lesson 41 – Lesson 60)**
• **Why are we skipping it?** It covers views, stored procedures and triggers. Since we will use Entity Framework (Database First), C# will automate these operations for us.
**Summary Watch Order (18 Videos in Total)**
1. **Lessons 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12**
2. **Lessons 23, 24, 25**
3. **Lessons 38, 39, 40**

---

### STAGE 1: FRIDAY (TODAY) – "Architectural Paradigm and Sandbox"

There is no real project today. The day is solely for refreshing rusty skills, exploring new concepts and using Visual Studio as a playground.

**Morning (09:00 – 12:30) | Core Building Blocks:**

- **09:00 – 09:30:** Open SSMS, create an empty database named `TestDB`, create the `Ogrenciler` and `Bolumler` tables and right-click their `Id` columns to select **Set Primary Key**.
- **09:30 – 10:00:** Open `Database Diagrams`, drag the `Bolumler.Id` column onto `Ogrenciler.BolumId` and visually observe the **Foreign Key (relationship)** connection.
- **10:00 – 10:15:** Take a screenshot of the two-table diagram and save it in Notion under *"Creating Visual Relationships in SSMS"*.
- **Block 2 (10:15 – 11:00) | C# Refresher & Basic Git:** How does C# (OOP, interfaces) work in a web environment? Refresh it with videos. Then spend 15 minutes solely on **Git** fundamentals. *"How do I save changes (commit) and undo them?"*

#### C# review

[C# YouTube Course – Getting Started](https://app.notion.com/p/C-YT-Kurs-Ba-lang-30e09e768c5a803fb1b8cc3268073f6a?pvs=21) 

[Algorithms and Programming 2 Slides → Visual Studio](https://app.notion.com/p/Algoritma-ve-Programlama-2-Slayt-VisualStudio-2ff09e768c5a80b69371dbb6c599cd5b?pvs=21) 

**Category 1: Invaluable for MVC and EF (REVIEW NOW)**
MVC architecture is built entirely on object-oriented programming (OOP) and collections. During Friday morning's work session, I want you to review **only** these topics in your own notes:
• **Classes and the Property (Get/Set) Structure:**
    ◦ *Where:* **Training 1 (Topics 50, 54, 56) (TRAINING 1: C# YOUTUBE NOTION)**
    ◦ *Why it matters:* What we call "Model" and "ViewModel" in MVC are essentially the C# classes we already know. The `Ogrenciler` database table is represented on the C# side with `{ get; set; }` blocks (properties). Remembering encapsulation is very important.
• **Lists (List) and Foreach:**
    ◦ *Where:* **Training 2 (52-List1, 53-List2) and Training 1 (38-ForEach)**
    ◦ *Why it matters:* When you retrieve a list of students from the database with Entity Framework, you get a generic `List<T>`, not a standard array (`[]`) or `ArrayList`. To display it, you will use a `foreach` loop within HTML.
• **Enums (Enumerations):**
    ◦ *Where:* **Training 2 (96-Enum)**
    ◦ *Why it matters:* Using an enum for course selection approval states (Pending, Approved, Rejected), rather than writing a string such as "Pending" into the database, is extremely helpful and professional.  
**Category 2: Needed for Algorithms and Business Rules (SAVE FOR MONDAY'S LINQ SESSION)**
You will rely heavily on these notes when implementing rules such as total credit checks and capacity limits. However, these concern the processing steps rather than the architecture, so they are not Friday's topic.  
• **Type Conversions (Your Example Code):** The `Convert.ToInt32()` calls in your `TurDonusumleri` example will be used frequently when saving string data received from the web (HTML forms) as IDs (int) in the database.
• **String Methods:** **Training 2 (05 through 19)** (especially `Contains`, `ToLower`, `Split`).
• **Control Flow:** **Training 1 (21–25, if/switch blocks)**.
**Category 3: Not Relevant to the Web Environment (MVC) (SKIP FOR NOW)**
The notes on the `Main` method in your second example are among the concepts you need to put aside temporarily when moving into web development.
• **Main Method (Training 2 – 70):** Console applications start from `static void Main(string[] args)`. In ASP.NET MVC, however, there is no entry point visible to you in that form. The system starts in the background and requests (URLs) go directly to methods in a **Controller**.
• **Console.ReadLine / WriteLine:** We no longer receive data from a console window. The user enters their email or chosen course in HTML forms (`<input>`), and we receive it as a parameter in the C# controller.
• **ArrayList (Training 1 – 62):** An older technology. It lacks type safety because it can contain both numbers and text. In web projects, `List<T>` is used instead.
• **Multidimensional and Jagged Arrays:** (Training 2 – 29, 30). You will not need them in this project.
**How Should We Proceed?**
It is now approaching 11:00. Having completed the visual SSMS exercises this morning and understood the database logic, you are in a great position to start the C# refresher block.

# WEEK 2

https://www.youtube.com/watch?v=rLYxq-g23EE&list=PLKnjBHu2xXNNRPqfdZC6hNmJKOqIIpqNj&index=3

**Task 1: Understanding MVC Architecture and Routing**

- [x]  Watch Lessons 2, 3 and 4 (View, Layout and Controller concepts).
- [x]  Watch Lesson 5 (applying a static template and HTML layout).
- [x]  Understand how controllers and views communicate.
- [x]  Read a brief explanation of routing online or from AI. (How does the address `[site.com/Ogrenci/Secim](https://site.com/Ogrenci/Secim)` work?)
- [x]  Write notes in Notion in your own words.

**Task 2: Establishing the Database Bridge (EF & DbContext)**

- [x]  Quickly review Lessons 6, 7, 8 and 9 (they create tables and relationships in SSMS; you already know this from Friday's practice, so you can watch at 2x speed).
- [x]  **Watch Lesson 10 (Creating the Model).** The most critical step: connecting the database (`.edmx`) to the project.
- [x]  Write in Notion what Entity Framework and DbContext do in theory. (Understand that they form the bridge between the database and C#.)

**Task 3: Displaying the First Data (Read) and Debugging**

- [x]  Watch Lesson 11 and take notes.
- [x]  Watch Lesson 13 in detail.
- [x]  Acquire basic HTML knowledge and take notes.
- [x]  Learn how HTML and C# connect; create a dedicated heading and take detailed notes.
- [x]  Watch Lesson 14 (listing categories and products from the database).
- [x]  Practice setting a "Breakpoint" (red dot) in Visual Studio to stop execution and inspect variables (using `F5` and `F10`). This feature will help you find your own bugs later.

**Task 4: Form Logic and Submitting Data (Very Important!)**

- [x]  Watch Lessons 15 and 16 quickly; take brief notes if anything critical comes up.
- [x]  **Watch Lesson 17 (HttpGet and HttpPost).** The most important video for understanding how forms work behind the scenes.
- [x]  Write the difference between `[HttpGet]` (initial page load) and `[HttpPost]` (submitting data by clicking a button) in your own words in Notion.

**Task 5: Remaining CRUD Operations (Create, Delete, Update)**

- [x]  Watch Lessons 18 and 19 (adding new records – Create).
- [x]  Watch Lesson 20 quickly; take brief notes if anything critical comes up.
- [x]  Watch Lessons 21, 22 and 23 (using DropdownList). This will be needed for dropdowns when choosing a department or instructor in the admin panel.
- [x]  Watch Lesson 24 quickly; take notes if anything critical comes up.
- [x]  Watch Lessons 25 and 26 (deleting records – Delete).
- [x]  Watch Lesson 27 quickly; take brief notes if anything critical comes up.
- [x]  Watch Lessons 28, 29 and 31 (skim 30, taking brief notes if anything critical comes up) (passing data between pages and updating records – Update).
- [x]  *Practice:* Run "Scaffolding" (automatic controller and view generation) in an empty project with your fictional database. Examine the CRUD code generated by Visual Studio and compare it with the videos.

**Task 6: The Project's Lifelines (Dropdown & Validation)**

- [x]  Watch Lessons 32 and 33 quickly; take notes if anything critical comes up.
- [x]  Watch Lessons 34, 35 and 36 (validation controls). Learn how attributes such as `[Required]` prevent empty form submissions.

**Task 7: Business Rules and Algorithm Preparation (External Reading)**

*(Note: These are not in the playlist; you can read brief summaries online or ask me for them.)*

- [x]  **Session & Authentication:** Read about the theory of sessions and login. (How does the system remember a logged-in administrator or student as they move between pages?)
- [x]  **LINQ Logic:** Read about the LINQ methods that let you write SQL queries in C# (`Where()`, `FirstOrDefault()`, `Any()`). They will be extremely useful for the timetable conflict and 30-credit limit algorithms.
- [x]  **ViewModel Concept:** Read about creating dedicated C# classes containing only the data a particular page needs, rather than copying a database table (e.g., designing `DersSecimViewModel` for a course selection screen with checkboxes).

---

Temporary note: a detailed preparation plan will be drafted below.

### STAGE 4: "The Real Project (KouOBS_DB) Begins"

When you sit down on Tuesday morning, you will have theoretical knowledge of architecture, debugging, database integration and algorithms (LINQ) under your belt.

**Tuesday's Schedule:**

1. **Git Init:** Initialize version control in the real project folder.
2. **Database (SSMS):** Create the `KouOBS_DB` database and the administrator, student and advisor tables.
3. **Project Integration:** Open the project in Visual Studio and connect the database using EF.
4. **Admin Panel:** Automatically generate the administrator's term, department and course definition pages with scaffolding in one hour.
5. **Login Module:** Using the session logic studied over the weekend, build a system that asks for email/password and redirects the user to the appropriate role-specific panel.

**Scope Management for the Following Days (Strategic Deferral):**
Initially, set aside the **AJAX** (saving without refreshing the page) and **log4net** (error logging) requirements in the document. Use standard form POSTs. Once the system runs without bugs, add these technologies as polish in the final 3–4 days.

# PROJECT.

## 13.08.2026

### <u>PHASE 0 — Analysis, Environment and Infrastructure Setup **[0.5 Working Days]**</u>

- [x]  0.1 Finalizing the Requirements Analysis
    - [x]  0.1.1 Check off each of the 30 page requirements in the project document; assign each a **Screen Code** (use the table in Section 7).
    - [x]  0.1.2 Resolve ambiguities in writing and record the decisions in the document. Points to decide:
        - 0.1.2.1 Can a student **select a rejected course again?** → **Decision: Yes.** Deactivate the rejected record and create a new one. (This affects unique index design → see 5.9)
        - 0.1.2.2 Can a student delete an **approved** course? → **Decision: No.** Only selections in the "Pending" state can be deleted.
        - 0.1.2.3 Does a student see only courses from **their own department**? → **Decision: Yes** (as required by the document). However, add a `Dersler.OrtakMi` flag for shared/service courses; it can be extended later.
        - 0.1.2.4 The credit limit is 30; **which course states count?** → **Decision: Pending + Approved.** Rejected courses do not count.
        - 0.1.2.5 Can an advisor later approve a course they **rejected**? → **Decision: Yes**, but the rejection reason is logged and the history remains in `IslemLoglari`.
        - 0.1.2.6 How many terms may be "active" at once? → **Decision: Only 1.** When a new term is activated, the others are automatically deactivated (in a transaction).
    - [x]  0.1.3 Freeze the out-of-scope items (Section 1.4 WON’T HAVE) in writing. You will be ready to explain why they were not implemented during the presentation.
- [x]  0.2 Development Environment Setup
    - [x]  0.2.1 Verify installation of Visual Studio 2019/2022 + ".NET Framework 4.7.2 Developer Pack".
    - [x]  0.2.2 Install SQL Server Express + **SQL Server Management Studio (SSMS)** and test the `sa` / Windows Auth connection.
    - [x]  0.2.3 Verify that **TCP/IP is enabled** for the SQL Server service (SQL Server Configuration Manager).
    - [x]  0.2.4 Verify write permissions by creating and deleting an empty test database.
- [x]  0.3 Version Control and Backup Discipline **(MANDATORY)**
    
    ~~0.3.1 Create a local Git repository (`git init`) and a **private** repository on GitHub.~~
    
    ~~0.3.2 Add a `.gitignore` file: `bin/`, `obj/`, `packages/`, `.vs/`, `.user`, `App_Data/*.log`, `.mdf`, `.ldf`.~~
    
    ~~0.3.3 Establish a commit convention: `[Faz-4] Ders CRUD listeleme eklendi` format. **At least 2 commits every day.**~~
    
    ~~0.3.4 Database backup routine: at the end of each phase, take a `.bak` backup or use `Generate Scripts` to put a schema + data script in the `db/` folder and commit it.~~
    
    ~~0.3.5 **Rule:** If the code is not on GitHub, it is considered nonexistent. If your computer fails, you lose 17 days of work.~~
    
    Due to company network restrictions, version control will be carried out through a **Local Git Repo**:
    
    - [x]  **0.3B.1 — Initialize the Local Git Repository (Local Repo):** Open a terminal/Git Bash in Visual Studio or the project folder and put the project under local version control using `git init`.
    - [x]  **0.3B.2 — Basic `.gitignore` Configuration:** Add a `.gitignore` file to the project directory to exclude temporary and build files such as `bin/`, `obj/`, `packages/`, `.vs/`, `App_Data/*.log`, `*.mdf` and `*.ldf` from tracking.
    - [x]  **0.3B.3 — Daily Local Commit Discipline:** Without connecting to the company network or the internet, make a local commit after every logical development change during the day.  
    • *Example format:* `git commit -m "[Faz-1] Veritabanı tabloları ve FK kısıtları oluşturuldu"`
    - [x]  **0.3B.4 — End-of-Phase Database Script Backup:** At the end of each phase, export the database schema and data from SSMS as a `.sql` script into the `db/` folder and commit it to the project.
    - [x]  **0.3B.5 — Transfer to Personal Environment (External Backup):** At phase boundaries, transfer a ZIP of the project folder or the `.sql` scripts to your own computer using USB/a secure personal method.
    - [x]  **0.3B.6 — End-of-Internship GitHub Showcase Repository:** At the end of the internship, create a professional GitHub portfolio repository from your home computer, including the project's architecture diagram, database ER diagram, technical notes and screenshots.
- [x]  0.4 Establishing a Work Rhythm
    - [x]  0.4.1 Divide the daily 6 hours into blocks: 2 hours + break + 2 hours + break + 2 hours.
    - [x]  0.4.2 Reserve **the final 20 minutes of each day** for: (a) commit + push, (b) daily internship journal entry, (c) writing the first task for the next day.
    - [x]  0.4.3 Create a `Bilmediklerim.md` file in the digital notebook: record every topic you get stuck on, the solution and a source link. This file is evidence for the question "How did you learn?" during the presentation.
- [x]  **DoD PHASE 0:** Git repository pushed, SQL Server connection tested, 6 ambiguities resolved and documented.

### <u>PHASE 1 — Database Design and Modeling **[1.5 Working Days]**</u>

- [x]  1.1 Conceptual Design
    - [x]  1.1.1 List the entities: User, Role, Student, Instructor, Department, Term, Course, Course Time, Course Selection, Selection Status, Log, Operation Log.
    - [x]  1.1.2 Identify relationships and cardinalities:
        - 1.1.2.1 Department (1) — (N) Student
        - 1.1.2.2 Department (1) — (N) Course
        - 1.1.2.3 Instructor (1) — (N) Student *(advising relationship)*
        - 1.1.2.4 Instructor (1) — (N) Course *(course instructor)*
        - 1.1.2.5 Term (1) — (N) Course
        - 1.1.2.6 Course (1) — (N) Course Time
        - 1.1.2.7 Student (N) — (N) Course → resolved using the **DersSecimleri** intermediate table (a full entity rather than a simple junction table because it carries additional fields).
        - 1.1.2.8 User (1) — (0..1) Student **or** (0..1) Instructor
    - [x]  1.1.3 **Critical design decision:** Keep identity information (`Kullanicilar`) separate from profile information (`Ogrenciler`, `Ogretmenler`).
        - 1.1.3.1 Rationale: Login queries a single table, roles are managed centrally, and the same person could later be both a student and an assistant.
        - 1.1.3.2 Alternative (one table with a `Rol` column + nullable fields) rejected: unnecessary nulls and loss of FK integrity.
- [x]  1.2 Physical Design (Creating Tables in SSMS)
    - [x]  1.2.1 Create the `DersSecimDB` database with collation `Turkish_CI_AS` (for Turkish character sorting).
    - [x]  1.2.2 Create tables **exactly according to the field list in Section 5**.
    - [x]  1.2.3 Creation order (due to FK dependencies): Roller → Bolumler → Donemler → Kullanicilar → Ogretmenler → Ogrenciler → Dersler → DersSaatleri → SecimDurumlari → DersSecimleri → Loglar → IslemLoglari.
    - [x]  1.2.4 Add standard fields `OlusturmaTarihi`, `GuncellemeTarihi`, `AktifMi` to each table.
    - [x]  1.2.5 For `Ogretmenler.BolumID`: the possibility of an instructor teaching in multiple departments is **out of scope**; a single department FK is sufficient.

## 14.08.2026

### <u>PHASE 1+ — Database Design and Modeling **[1 Working Day] CONTINUED**</u>

- [x]  1.3 Constraints, Indexes and Integrity
    - [x]  1.3.1 **Primary Key**: `int IDENTITY(1,1)` in all tables.
    - [x]  1.3.2 **Foreign Key**: Add FKs for all relationships.
        - 1.3.2.1 **Delete Rule = NO ACTION** (default). `CASCADE` is **never used** — this is the database-level implementation of the document's note that a student must not be deleted with one click. The DB will refuse an attempt to delete a department; that is the intended behavior.
    - [x]  1.3.3 **UNIQUE Constraint / Index:**
        - `Kullanicilar.Eposta` → UNIQUE
        - `Ogrenciler.OgrenciNo` → UNIQUE
        - `Ogrenciler.KullaniciID` → UNIQUE (guarantees a one-to-one relationship)
        - `Ogretmenler.KullaniciID` → UNIQUE
        - `Dersler.DersKodu + DonemID` → UNIQUE (prevent duplicate codes in the same term)
        - `DersSecimleri (OgrenciID, DersID, DonemID)` → **FILTERED UNIQUE INDEX** `WHERE AktifMi = 1` (database-level guarantee for BR-04 and BR-14)
    - [x]  1.3.4 **CHECK Constraint:**
        - `Dersler.Kredi BETWEEN 1 AND 15`
        - `Dersler.Kontenjan > 0`
        - `Dersler.DoluKontenjan >= 0 AND DoluKontenjan <= Kontenjan` → **last line of defense against exceeding capacity**
        - `DersSaatleri.BitisSaati > BaslangicSaati`
        - `Donemler.SecimBitisTarihi > SecimBaslangicTarihi`
    - [x]  1.3.5 **Performance Indexes (non-clustered):**
        - `DersSecimleri.OgrenciID`, `DersSecimleri.DersID`, `DersSecimleri.DurumID`
        - `Dersler.BolumID`, `Dersler.DonemID`
        - `Ogrenciler.DanismanID`, `Ogrenciler.BolumID`
    - [x]  1.3.6 Add a `RowVersion` (timestamp) column to the `Dersler` table → optimistic concurrency fallback.
- [x]  1.4 Inserting Reference (Lookup) Data
    - [x]  1.4.1 Insert 3 records in the `Roller` table: 1-Admin, 2-Ogretmen(Danisman), 3-Ogrenci.
    - [x]  1.4.2 Insert 3 records in the `SecimDurumlari` table: 1-Bekliyor (Pending), 2-Onaylandı (Approved), 3-Reddedildi (Rejected).
    - [x]  1.4.3 Write **enum equivalents** of these IDs in C# (`RolTipi`, `SecimDurumu`). Never write `if (durumID == 2)` in code; write `if (durum == SecimDurumu.Onaylandi)`. *(This is the project application of the enum topic in the training notes — emphasize it during the presentation.)*
    - [x]  1.4.4 Insert the first administrator manually, with a **hashed** password (generate the hash using a small console application or temporary page).
- [x]  1.5 Diagram and Verification
    - [x]  1.5.1 Create a Database Diagram in SSMS and visually verify relationships.
    - [x]  1.5.2 Capture a screenshot of the diagram → **save it for the presentation slides and internship journal.**
    - [x]  1.5.3 Test the FKs by manually inserting 3–5 sample records; deliberately try an invalid record and verify that the DB rejects it.
- [x]  1.6 Generating the Entity Framework Model
    - [x]  1.6.1 Create an MVC 5 project in Visual Studio (Empty + MVC references or MVC template).
    - [x]  1.6.2 `ADO.NET Entity Data Model` → `EF Designer from database` → establish the connection and select tables.
    - [x]  1.6.3 Check generated entity names (keep pluralization disabled to avoid confusion between `Ogrenci` and `Ogrenciler`).
    - [x]  1.6.4 Verify the connection string in `web.config` and back it up as **`db/connectionstring.txt`**.
    - [x]  1.6.5 Verify the connection end to end by reading data from a table and displaying it via a simple test action.
    - [x]  1.6.6 **Commit the initial EDMX** (recovery point).
- [x]  **DoD PHASE 1:** All tables, FK/UNIQUE/CHECK constraints and indexes created; EDMX generated; data read from the application; diagram screenshot taken; `.bak` backup and script committed.

## 17.08.2026.

## PHASE 2 — Project Skeleton, Layers and Layout **[1.0 Working Day]**

- [x]  2.1 Establishing the Folder Structure and Helper Classes
    - [x]  2.1.1 Create the folder structure in Section 2.1.
    - [x]  2.1.2 **Write the `SonucModel` class:** `Basarili` (bool), `Mesaj` (string), `HataKodu` (string), `Veri` (object).
        - 2.1.2.1 Rationale: All service methods return this type. The same business logic can thus be used for both classic POST and AJAX (converted to JSON). **This is the single decision that allows Phase 7 to be completed in one day.**
    - [x]  2.1.3 **Write `SessionHelper`:** Type-safe access to Session (KullaniciID, RolID, AdSoyad, OgrenciID, OgretmenID, AktifDonemID). Raw `Session["x"]` access is not written anywhere in the code.
    - [x]  2.1.4 **Write `SifreHelper`:** Salt generation, hashing and verification methods (ADR 2.4).
    - [x]  2.1.5 **Write `LogHelper`:** A single entry point wrapping log4net (`LogHelper.Hata(...)`, `LogHelper.Islem(...)`).
- [x]  2.2 Minimum log4net Setup (Early Setup, Details in Phase 8)
    - [x]  2.2.1 Add the log4net package from NuGet.
    - [x]  2.2.2 Configure `configSections` and a basic `RollingFileAppender` in `web.config` (output: `App_Data/Logs/`).
    - [x]  2.2.3 Load the log4net configuration in `Global.asax` `Application_Start`.
    - [x]  2.2.4 Write a single test log entry and verify that the file is created.
    - [x]  2.2.5 **Note:** The purpose here is not to finish setup, but to incorporate `LogHelper` calls **from the beginning** when writing code. Phase 8 will only extend appenders and log levels.
- [x]  2.3 UI Infrastructure
    - [x]  2.3.1 Add Bootstrap and jQuery via NuGet/CDN and configure `BundleConfig`.
    - [x]  2.3.2 **Create `_Layout.cshtml`:** responsive navbar, `@RenderBody()`, footer, `@RenderSection("Scripts", required: false)`.
    - [x]  2.3.3 Make the navbar **dynamic according to role**:
        - 2.3.3.1 In `_NavbarPartial.cshtml`, render menu items according to the role in Session.
        - 2.3.3.2 **Warning:** Hiding the menu is not authorization. The actual barrier is established with the filter in Phase 3. (BR-13)
    - [x]  2.3.4 Create `_MesajPartial.cshtml`: display success/error/warning notifications from TempData as Bootstrap alerts.
    - [x]  2.3.5 Create `_OnayModal.cshtml`: a shared Bootstrap modal for deletion/approval operations.
    - [x]  2.3.6 Basic institutional styling in `site.css`: color palette, card structure, table styles. Keep it **simple and consistent**; do not waste time looking for elaborate themes.
- [x]  2.4 Routing and Error Pages
    - [x]  2.4.1 Set the default route in `RouteConfig` to `Hesap/Giris`.
    - [x]  2.4.2 Enable `customErrors` in `web.config`; define custom 404 and 500 pages.
    - [x]  2.4.3 Create `HataController` and `SayfaBulunamadi.cshtml`, `SunucuHatasi.cshtml`, `YetkisizErisim.cshtml` under `Views/Hata/`.
- [x]  2.5 Shared Constants and Enums
    - [x]  2.5.1 `Sabitler` class: `MAKSIMUM_KREDI = 30`, message texts, session key names.
    - [x]  2.5.2 `RolTipi` and `SecimDurumu` enums (1.4.3).
    - [x]  2.5.3 `HaftaninGunu` enum (Monday=1 … Friday=5). **Rationale:** String comparisons for days ("Pazartesi" vs "pazartesi") would cause serious problems in the conflict algorithm.
- [x]  **DoD PHASE 2:** Responsive layout works; role-specific navbar skeleton ready; `SonucModel`, `SessionHelper`, `SifreHelper`, `LogHelper` written; log file generated; custom error pages enabled.

---

## 18.08.2026

## PHASE 3 — Authentication, Session and Authorization **[1.5 Working Days]**

- [x]  3.1 Login Screen — *Document items 1–4*
    - [x]  3.1.1 Write `GirisViewModel`: Eposta (Required + EmailAddress), Parola (Required + DataType.Password), BeniHatirla (bool).
    - [x]  3.1.2 Create `Views/Hesap/Giris.cshtml`: centered Bootstrap card, institutional logo/title, validation summary.
    - [x]  3.1.3 `HesapController.Giris` **GET** action: if the user is already logged in, redirect directly to the role-specific panel.
    - [x]  3.1.4 `HesapController.Giris` **POST** action steps:
        - 3.1.4.1 Check `ModelState.IsValid`.
        - 3.1.4.2 Retrieve user by email (with `AktifMi = true` filter).
        - 3.1.4.3 If the user does not exist → **generic message**: "Incorrect email or password." *(Never say "This user does not exist" — user enumeration vulnerability. The evaluation panel may ask about it.)*
        - 3.1.4.4 Check whether the account is locked (reject if `KilitBitisTarihi > şimdi`).
        - 3.1.4.5 Verify the password with `SifreHelper`.
        - 3.1.4.6 On failure: increment `BasarisizGirisSayisi`; lock the account for 15 minutes if it reaches 5; record the event in `IslemLoglari`.
        - 3.1.4.7 On success: reset `BasarisizGirisSayisi`, update `SonGirisTarihi`.
        - 3.1.4.8 Retrieve the profile record based on role (for a student, `OgrenciID` + `BolumID` + `DanismanID`; for an instructor, `OgretmenID`).
        - 3.1.4.9 Populate Session (`SessionHelper`), generate a Forms Authentication ticket and write the cookie.
        - 3.1.4.10 Query the active term and store it in Session (to avoid querying again on every page).
        - 3.1.4.11 Redirect by role: Admin → `Admin/Index`, Instructor → `Danisman/Index`, Student → `Ogrenci/Index`.
        - 3.1.4.12 Record successful login in `IslemLoglari` (user, IP, date).
    - [x]  3.1.5 Add an **anti-forgery token** to the form and validate it in the action.
- [x]  3.2 Logout — *The "out key" note in the document*
    - [x]  3.2.1 `HesapController.Cikis` action: `Session.Clear()` → `Session.Abandon()` → `FormsAuthentication.SignOut()` → remove the auth cookie from the browser by setting its expiration to the past.
    - [x]  3.2.2 Log the logout event.
    - [x]  3.2.3 Redirect to the login page and **test that the panel cannot be reached using the back button**.
    - [x]  3.2.4 Disable browser caching on panel pages (`OutputCache` no-store) → definitive solution to the back-button trap.
- [x]  3.3 Session Continuity (Implementation of the Session Note in the Document)
    - [x]  3.3.1 If "Remember me" is selected, generate a persistent cookie; otherwise, a session cookie.
    - [x]  3.3.2 Enable sliding expiration → the session is extended while the user is active. *(Implements the requirement "continue where they left off as long as they have not logged out".)*
    - [x]  3.3.3 **Session reconstruction mechanism:** If the cookie is valid but Session is empty (app pool restart), `BaseController` reconstructs Session from the DB using the user ID in the cookie. This is the most robust solution to the requirement.
    - [x]  3.3.4 Before the presentation, switch `sessionState` mode to `StateServer`/`SQLServer` (ADR 2.2) — so a session is not lost in the middle of the demo even if IIS restarts.
- [x]  3.4 Authorization Barrier — *The "set up barriers by role" note in the document*
    - [x]  3.4.1 **Write `BaseController`;** all panel controllers derive from it.
        - 3.4.1.1 Check the session in `OnActionExecuting`.
        - 3.4.1.2 If no session exists: redirect normal requests to Login; for **AJAX requests**, return `401` + `{oturumBitti: true}` JSON.
    - [x]  3.4.2 Write **`RolYetkiAttribute`** (a custom `AuthorizeAttribute` derivative): used as `[RolYetki(RolTipi.Admin, RolTipi.Ogretmen)]`.
        - 3.4.2.1 If the role does not match, redirect to `Hata/YetkisizErisim` and log the event at **ERROR level** (an unauthorized access attempt is a security event).
    - [x]  3.4.3 Apply the filter **to every controller and to actions where necessary**. No panel action remains unprotected.
    - [x]  3.4.4 **IDOR (Unauthorized Object Access) Protection — the most frequently overlooked vulnerability in the project:**
        - 3.4.4.1 Rule: never trust any ID received from a URL/form.
        - 3.4.4.2 When an advisor calls `Onay/Detay?ogrenciId=55`, check whether the `DanismanID` of student 55 **matches** the `OgretmenID` in Session; if not, deny access.
        - 3.4.4.3 For a student's course deletion request, the `OgrenciID` of the selection record being deleted must match the one in Session.
        - 3.4.4.4 Perform this check in the Service layer rather than the Controller (reducing the risk of forgetting it).
        - 3.4.4.5 **Demonstrate this in the presentation:** Manually changing an ID in the URL and showing that access is denied is among the most effective 30 seconds for the evaluation panel.
- [x]  3.5 Verification and Testing
    - [x]  3.5.1 Log in with 3 different roles and verify redirection to the correct panel.
    - [x]  3.5.2 Manually enter an Admin URL with a student account → verify access is blocked.
    - [x]  3.5.3 Enter an incorrect password 5 times → verify the lockout.
    - [x]  3.5.4 Try the back button after logout → verify the panel cannot be reached.
- [x]  **DoD PHASE 3:** All 3 roles log in successfully; role barriers work at both menu and action levels; IDOR protection active; clean logout; passwords hashed; login/logout events logged.

## 19.08.2026

## PHASE 4 — Admin Panel and Definition Modules (CRUD) **[3.0 Working Days]**

> **Strategy:** Implement modules in **dependency order**: Department → Term → Instructor → Student → Course. Apply the same five-step template to each module. The first module (Department) takes longer (~3 hours), and subsequent modules become faster (~2 hours).
> 
- [x]  4.0 Shared CRUD Template (Skeleton to Repeat in Every Module)
    - [x]  4.0.1 Write the ViewModel (separate or shared for the list and Add/Edit form).
    - [x]  4.0.2 Write the Service class: `Listele`, `GetirById`, `Ekle`, `Guncelle`, `Pasiflestir`, `Aktiflestir` — all return `SonucModel`.
    - [x]  4.0.3 Controller actions: `Index` (GET), `Ekle` (GET/POST), `Duzenle` (GET/POST), `Durum` (POST, soft delete/restore).
    - [x]  4.0.4 Views: `Index.cshtml` (table + search + pagination + status filter), `Ekle.cshtml`, `Duzenle.cshtml`.
    - [x]  4.0.5 Shared rules:
        - 4.0.5.1 `[ValidateAntiForgeryToken]` on all POST actions.
        - 4.0.5.2 Server-side validation is **mandatory** (never trust client-side checks).
        - 4.0.5.3 Pass success/error messages via `TempData`; display through `_MesajPartial`.
        - 4.0.5.4 Record each add/update/deactivate operation in `IslemLoglari` (who, when, which record).
        - 4.0.5.5 Deletion is **always** deactivation (ADR 2.5).
- [x]  4.1 Admin Dashboard — *Document items 20–21* **[0.3 days]**
    - [x]  4.1.1 `AdminController.Index`: summary cards (total active students, instructors, courses, active term name, **number of pending selections**).
    - [x]  4.1.2 If there is no active term, display a red warning banner → "No active term defined; course selection is closed."
    - [x]  4.1.3 List of selections awaiting approval (document item 21: administrators can approve/reject like advisors) → reuse the `OnayPaneli` component to be developed in Phase 6.
    - [x]  4.1.4 Quick access buttons (Add Student, Add Course, Open Term).
- [x]  4.2 Department Definitions — *Document item 30* **[0.3 days]**
    - [x]  4.2.1 Fields: BolumAd, BolumKodu, AktifMi.
    - [x]  4.2.2 Rule: an active department with the same name cannot be added (application + DB unique constraint).
    - [x]  4.2.3 Rule: when deactivating a department, check whether **active students/courses are linked**; if so, block the operation and state the number of records in the message. **(BR-11)**
    - [x]  4.2.4 This module is the **pilot module**: establish the shared template here and copy it for subsequent modules.
- [x]  CHECKPOINT + FIX
    - [x]  `SifreHelper.Hashle` → switch to PBKDF2, regenerate the root administrator hash, update the DB, correct the incorrect hash in Notion.
    - [x]  Remove the **dead static fields** `SifreHelper.kntDeneme` and `LogHelper.kntLogYolu` (shared variable in a static class = evaluation panel question).
    - [x]  Add the 2 missing FKs → update EDMX once.
    - [x]  Verify the 3 UNIQUE constraints and the `Roller` table.
    - [x]  Merge the `Business/` and `Services/` folders; consolidate enums in one location.
    - [x]  `web.config` → `globalization culture="tr-TR"`.
    - [x]  The `sa` account and plaintext password in `web.config` have been committed — add this to the Phase 9.4 security list; switch to a separate restricted-privilege DB user if possible.
    - [x]  Commit + Notion backup.
- [x]  4.3 Term Definitions — *Document items 28–29* **[0.5 days]**
    - [x]  4.3.1 Fields: DonemAd (e.g. "2026-2027 Fall"), AkademikYil, DonemTipi (Fall/Spring/Summer), BaslangicTarihi, BitisTarihi, **SecimBaslangicTarihi**, **SecimBitisTarihi**, AktifMi.
    - [x]  4.3.2 **Single active term rule (BR-10):** When activating a term, deactivate all other terms **in the same transaction**.
    - [x]  4.3.3 Date validation: SecimBitis > SecimBaslangic; the selection interval must be within the term interval.
    - [x]  4.3.4 Display a **"Course Selection Status"** badge: OPEN (green) / CLOSED (red) / NOT YET STARTED (gray) — calculated using the current date.
    - [x]  LIVE TEST
        - [x]  **1. Date Validation and Creation Test (4.3.1, 4.3.3)**
        • **Invalid Date Attempt:** Go to the "Define New Term" page. Try to save with an end date earlier than the start date. Verify that the server refuses to save the form and displays the warning `"Dönem bitiş tarihi, dönem başlangıç tarihinden sonraki bir tarih olmalıdır."`  
        • **Successful Record:** Create a term with valid dates (e.g. `2026-2027 Güz`). Ensure the selection start and end dates include today (19.08.2026).
        - [x]  **2. Badge (4.3.4) and Manual Selection Toggle (4.3.5) Test**
        • Click the **"Activate"** button next to the term you added.
        • Verify that the **Term Status** field in the table changes to a green `"AKTİF DÖNEM"` badge and the **Course Selection Status** to a green **`"AÇIK"`** badge.  
        • Click the **"Stop Selection"** button. Confirm that the badge immediately changes to red **`"MANUEL KAPALI"`**, and becomes green **`"AÇIK"`** again when the **"Open Selection"** button is clicked.
        - [x]  **3. BR-10 Single Active Term Transaction Test**
        • Define a second term (e.g. `2026-2027 Bahar`).  
        • Click **"Activate"** next to the newly added Spring term.  
        • Verify that the Spring term becomes `"AKTİF DÖNEM"` and the previous Fall term automatically becomes `"Pasif"` in a single operation.
        - [x]  **4. Dashboard Integration Test**
        • Go to `/Admin/Index` (Admin Panel).  
        • Confirm that the red *"No Active Term Defined!"* warning banner at the top disappears and the active term name is displayed correctly.
    - [x]  4.3.5 **Key presentation feature:** Add a "Manually Open/Close Selection Window" button for Admin. During the demo, you can close selection without changing dates and demonstrate that students are blocked.
    - [x]  4.3.6 Date format pitfall: set `globalization culture="tr-TR"` in `web.config`; the datepicker and server parsing format must **match exactly** (see Section 11.6).
- [x]  4.4 Instructor / Advisor Definitions — *Document items 24–25* **[0.6 days]**
    - [x]  4.4.1 Fields: Ad, Soyad, SicilNo, Unvan, BolumID, Eposta, Parola (only during creation), AktifMi.
    - [x]  4.4.2 **Writing to two tables (transaction mandatory):** First `Kullanicilar` (role=Instructor, hashed password), then `Ogretmenler` (KullaniciID FK). Both in one transaction; if one fails, both are rolled back.
    - [x]  4.4.3 If the password field is left blank during an update, the password is unchanged.
    - [x]  4.4.4 When deactivating an instructor: if they have **active advisees** or **courses they teach in the active term**, block the operation and require reassignment first. **(BR-11)**
    - [x]  4.4.5 List the instructor's advisees and courses taught on the detail page.
    - [x]  LIVE TEST the changes.

## 20.08.2026

- [x]  4.5 Student Definitions — *Document items 22–23* **[0.7 days]**
    - [x]  4.5.1 Fields: OgrenciNo, Ad, Soyad, BolumID, **DanismanID**, KayitYili, Sinif, Eposta, Parola, AktifMi.
    - [x]  4.5.2 Same two-table transaction pattern as for instructors.
    - [x]  4.5.3 **Advisor assignment rule:** Filter the advisor dropdown by the selected department (no advisor selection before a department is chosen). *(This is the project application of "Dropdownlist Usage" in the training notes.)*
    - [x]  4.5.4 **Deletion protection — implementation of the most critical note in the document:**
        - 4.5.4.1 Label the delete button **"Deactivate"**.
        - 4.5.4.2 Warning text in the confirmation modal: "The student will be deactivated; course selection history will be preserved."
        - 4.5.4.3 The student's `DersSecimleri` records **are not modified.**
        - 4.5.4.4 Record the operation in `IslemLoglari` with who/when information.
        - 4.5.4.5 The record can be restored using the "Inactive Students" filter + "Restore" button.
        - 4.5.4.6 **Do not add** bulk deletion. (Risk of mass data loss with a single click)
    - [x]  4.5.5 Student detail screen: personal information + selected courses in the active term + total credits + approval statuses.
    - [x]  4.5.6 Search/filter: OgrenciNo, full name, department, advisor, active status.
    - [x]  4.5.7 List pagination (20 records per page) — listing 60 dummy students on one page looks poor.
- [x]  LIVE TEST
    - [x]  **1. Dynamic Advisor AJAX Test (4.5.3)**
        - [x]  Go to `/AdminOgrenci/Ekle`.
        - [x]  Verify that the advisor dropdown is initially **disabled** and displays *"--- Select a Department First ---"*.
        - [x]  Select a department (e.g. *Information Systems Engineering*); observe that the advisor dropdown immediately enables and retrieves only instructors in that department.
        - [x]  Return the department selection to *"--- Select Department ---"*; verify the advisor dropdown becomes disabled again.
    - [x]  **2. Two-Table Record and Transaction Test (4.5.1 & 4.5.2)**
        - [x]  Fill in the form completely (Student No: `2026101001`, First Name: `Ahmet`, Last Name: `Yılmaz`, Year: `1`, Enrollment Year: `2026`, Email: `ahmet.yilmaz@ogr.edu.tr`, Password: `123456`).
        - [x]  Click **Save Student**; check that you are redirected to `/AdminOgrenci/Index` with a green success message.
        - [x]  *Uniqueness Check:* Return to `/AdminOgrenci/Ekle` and attempt a new record using the **same student number or email**; verify the system displays a red warning and blocks the record.
    - [x]  **3. Detail Screen and Active Term Check (4.5.5)**
        - [x]  Click **Details** next to the student you added in the list.
        - [x]  Check that the personal information in the left panel is correct.
        - [x]  Observe the active term information in the right panel, total credits of `0` and the overall approval badge *"No Courses Selected"*.
    - [x]  **4. Soft Delete (Deactivation) and Restoration Test (4.5.4)**
        - [x]  Return to the list and click the red **Deactivate** button on the student's row.
        - [x]  Verify that the JavaScript confirmation box displays exactly *"The student will be deactivated; course selection history will be preserved."* and confirm.
        - [x]  Verify that the status in the table becomes **Inactive** and the button becomes the green **Restore** button.
        - [x]  Click **Restore**; observe that the record becomes **Active** again without problems.
    - [x]  **5. Dynamic Filtering and Search Test (4.5.6)**
        - [x]  Enter `2026` in the Student No field or `Ahmet` in the Name field of the search panel and click **Apply Filters**; check that the correct results appear and the entered text remains in the form fields.
        - [x]  Choose **Inactive Students** from the status filter and apply it; verify inactive students are listed correctly.
        - [x]  Click **Clear** and observe that the list resets to all records.
    - [x]  **6. Pagination and URL State Test (4.5.7)**
        - [x]  Verify that the total number of records and displayed range are shown below the page.
        - [x]  Confirm that clicking page numbers (or setting `?sayfa=2` in the URL) changes pages without losing existing filters.
    - [x]  **7. Log File Verification**
        - [x]  Open `App_Data/Logs/[GununTarihi].txt`.
        - [x]  Verify that the log entries `[4.5.2] Yeni Öğrenci eklendi...` and `[4.5.4] Öğrenci pasife alındı...` have been successfully recorded at the bottom along with the administrator's KullaniciID.
    - [x]  MISSING PHASE: Student editing
- [x]  4.6 Course Definitions — *Document items 26–27* **[0.6 days]**
    - [x]  4.6.1 Fields: DersKodu, DersAd, Kredi, Kontenjan, DoluKontenjan (read-only), OgretmenID, BolumID, DonemID, Sinif, ZorunluMu, AktifMi.
    - [x]  4.6.2 **Course Times subform (UI implementation of ADR 2.6):**
        - 4.6.2.1 Add dynamic rows with "Add Time" on the same screen: Day (enum dropdown), Start, End, Classroom.
        - 4.6.2.2 A course's own time blocks **must not overlap** → validate before saving.
        - 4.6.2.3 The same **instructor** cannot have another course at the same day/time → validate. **(BR-12)**
        - 4.6.2.4 (Optional/COULD) The same **classroom** cannot host two courses at the same time.
        - 4.6.2.5 Course times can also be managed on a separate subpage; if time is limited, a second screen such as "Course Details → Times" is safer and faster.
    - [x]  4.6.3 Capacity update rule: the new capacity cannot be lower than the current `DoluKontenjan`.
    - [x]  4.6.4 When deactivating a course, warn if it has been selected in the active term; block if it has approved selections. **(BR-11)**
    - [x]  4.6.5 "Occupancy" column in the course list: `12/30` format + Bootstrap progress bar → looks very good in the presentation.
- [x]  **DoD PHASE 4:** All 5 definition modules support create/list/update/deactivate/restore; all forms have server validation and anti-forgery; department/term/instructor/course dependency checks work; no physical DELETE anywhere; all operations logged.
- [x]  LIVE TEST

---

## 21.08.2026

- [x]  ADDITIONAL BLOCK 0:
    - [x]  **1. One-Time Bulk EDMX Update and SSMS Script (Coordination Step)[cite: 2]:**
        - **Action:** Add all missing columns, such as `Donemler.KapatildiMi` for Phase 6 and `DersSecimleri.BirakmaTarihi` for Phase 5, to the database in one SQL script[cite: 2].
        - **Why:** Updating EDMX separately in Phases 5 and 6 would reset the entity classes and cost another compilation cycle. All schema preparation will be handled at once using "Update Model from Database".
    - [x]  **2. Database-Level Double-Click Protection (Filtered Unique Index)[cite: 1, 2]:**
        - **Action:** In the same SSMS session as item 1, create a conditional index on `(OgrenciID, DersID, DonemID)` in `DersSecimleri` with the condition `AktifMi = 1`[cite: 1, 2].
    - [x]  **3. Correcting the `SecimDurumu` Enum Mismatch[cite: 1]:**
        - **Action:** Set the statuses in `Enums.cs` to `Bekliyor = 1, Onaylandi = 2, Reddedildi = 3` to match the database, and replace bare numeric values with enums[cite: 1].
    - [x]  **4. Removing a Critical Security Vulnerability[cite: 1]:**
        - **Action:** Remove the `HesapController.SifreSifirla` method entirely[cite: 1].
    - [x]  **5. Concurrency (Deadlock) and Retry Infrastructure[cite: 2]:**
        - **Action:** Write the `IslemCalistirici` wrapper class to prevent conflicts between `OBSbbsRetryStrategy` and EF6[cite: 2].
    - [x]  **6. `Session["Rol"]` and Navbar Fix (BUL-21)[cite: 1]:**
        - **Action:** Add SessionRolID assignment in `HesapController.Giris` and `BaseController.OturumuCerezdenKurtar`, and convert comparisons to enums[cite: 1].
        - **Why:** If this is not done, the student will not see the "Course Selection" link when the student panel is introduced in Phase 5, because the menu will not render[cite: 1].
    - [x]  **7. Establishing the `DenetimHelper` Class Skeleton (BUL-27)[cite: 1]:**
        - **Action:** Create the class now, but leave its body calling only `LogHelper.Islem` instead of writing to the database[cite: 1].
        - **Why:** We will call this method directly at 24 different locations when coding Phases 5 and 6. In Phase 8, only this class's body will need to be filled in, so there will be no need to revisit all services.

---

- [x]  HANDOFF GEMINI

---

## PHASE 5 — Student Panel and Business Rules Engine **[3.5 Working Days]**

> **This phase is the heart of the project.** The code quality here will determine the evaluation panel's assessment of the project. Do not rush; build the rules engine properly.
> 
- [x]  5.1 Student Dashboard — *Document items 5–6* **[0.4 days]**
    - [x]  5.1.1 Greeting: full name, student number, department, year of study.
    - [x]  5.1.2 Advisor information card: advisor's name, title and email.
    - [x]  5.1.3 Active term card: term name + **selection window status and remaining time** ("3 days and 4 hours until course selection").
    - [x]  5.1.4 Summary cards: number of selected courses, total credits (`18 / 30` indicator + progress bar), approval status distribution (Pending/Approved/Rejected counts).
    - [x]  5.1.5 Display an informational banner if there is no active term or the selection window is closed.
- [x]  LIVE TEST
    - [x]  **Test 1: Standard Student Greeting and Advisor Card (5.1.1 & 5.1.2)**
        - [x]  **Action:** Log in to the system (`/Hesap/Giris`) with a registered student account that has an assigned advisor and department.
    - [x]  **Test 2: Active Term and Time Calculator (5.1.3)**
        - [x]  **Action:** Verify from the admin panel that an active term with valid selection dates (start in the past, end in the future) is configured, then return to the student panel.
    - [x]  **Test 3: Manually Closed Selection Window (5.1.5 & 4.3.5)**
        - [x]  **Action:** Log in as Admin in another browser/tab, click the active term's **"Stop Selection"** (Manual Close) button on `AdminDonem/Index`, then refresh the student screen.
    - [x]  **Test 4: No Active Term (5.1.5)**
        - [x]  **Action:** Deactivate the active term from the admin panel (no term has `AktifMi = true`) and refresh the student screen.
    - [x]  **Test 5: Credit Calculation and Progress Bar Color Scale (5.1.4 & BR-06)**
        - [x]  **Action:** Observe the student's selected course counters and credit bar.
    - [x]  **Test 6: Student Without an Advisor (Edge Case / Null Check)**
        - [x]  **Action:** Set a student's `DanismanID` to `NULL` through SSMS or the admin panel and open the dashboard with that student account.
    - [x]  **Test 7: Authorization Barrier Verification (3.4 & BR-13)**
        - [x]  **Action:** While logged in as a student, try entering `/Admin/Index` or `/AdminOgrenci/Index` in the browser's address bar.
- [x]  5.2 Business Rules Engine — `DersSecimServisi` **[1.2 days]**
    - [x]  Write this service **completely independently of the Controller**. Input: OgrenciID, DersID. Output: `SonucModel`. The same engine can therefore work with classic POST, AJAX and eventually an API.
    - [x]  5.2.1 Validation Chain (order matters — inexpensive checks first)
        - [x]  5.2.1.1 **Step 1 — Session and identity verification:** Does the OgrenciID in the request match the one in the session? (IDOR — BR-13)
        - [x]  5.2.1.2 **Step 2 — Is there an active term?** If not: "No active term found." (BR-01)
        - [x]  5.2.1.3 **Step 3 — Is the selection window open?** Is `şimdi` (now) between `SecimBaslangic` and `SecimBitis`? (BR-02)
        - [x]  5.2.1.4 **Step 4 — Is the student active and assigned an advisor?** (BR-03)
        - [x]  5.2.1.5 **Step 5 — Is the course valid?** Is it active, does it belong to the active term, and does it belong to the student's department? (BR-05)
        - [x]  5.2.1.6 **Step 6 — Has the same course already been selected?** Reject if an active (Pending/Approved) record exists. (BR-04)
        - [x]  5.2.1.7 **Step 7 — Is the credit limit exceeded?** Current total (Pending + Approved) credits + credits for the new course ≤ 30. (BR-06)
        - [x]  5.2.1.8 **Step 8 — Is there a timetable conflict?** (BR-07 — details in 5.2.2)
        - [x]  5.2.1.9 **Step 9 — Is capacity available, and can the record be written atomically?** (BR-08 — to be hardened with a transaction in Phase 9)
        - [x]  5.2.1.10 On each failure, return a **clear Turkish message** and an error code (e.g. `BR-07: "MAT101 dersi ile Pazartesi 09:00–11:00 saatlerinde çakışıyor."`).
            - **Note:** Including the conflicting course name and time in the message conveys that the user experience has been considered. The evaluation panel will notice this.
    - [x]  5.2.2 Timetable Conflict Algorithm (Detailed)
        - [x]  5.2.2.1 Collect all `DersSaatleri` records for the student's existing selections (Pending + Approved) in the active term into one list.
        - [x]  5.2.2.2 Retrieve all time blocks for the course being selected.
        - [x]  5.2.2.3 When comparing two blocks, **check day equality first**; if the days differ, there is no conflict (inexpensive elimination).
        - [x]  5.2.2.4 If on the same day, apply the **interval intersection test**:
            - **Conflict exists ⇔ (NewStart < ExistingEnd) AND (ExistingStart < NewEnd)**
            - 5.2.2.4.1 This formula **handles the boundary case correctly**: 09:00–11:00 and 11:00–13:00 **do not overlap** (end = start). Using `<=` would produce a false conflict.
            - 5.2.2.4.2 Confusing the directions of `>` and `<` is a common mistake; test this with 6 different scenarios (T-14).
        - [x]  5.2.2.5 Break the loop at the first conflict and include **which course, which day and which time** in the message.
        - [x]  5.2.2.6 Use `TimeSpan` as the time type (not string or DateTime). **Rationale:** This is the appropriate type for day-independent time comparisons; you will be ready if the evaluation panel asks "Why TimeSpan?"
        - [x]  5.2.2.7 Perform the comparison **in memory (LINQ to Objects)**; retrieve the data using `.ToList()` first. *(EF may encounter problems translating `TimeSpan` comparisons into SQL.)*
    - [x]  5.2.3 Credit Calculation Rules
        - [x]  5.2.3.1 Counted statuses: Pending + Approved. Rejected and deactivated selections are not counted.
        - [x]  5.2.3.2 Recalculate **from the database on every request**; **never** trust a total stored in Session (the two-open-tabs scenario).
        - [x]  5.2.3.3 Boundary case: exactly 30 credits **is allowed**; 31 is not (check `> 30`, not `>= 30`).
    - [x]  5.3 Course Selection Screen — *Document items 7–11* **[1.0 day]**
        - [x]  5.3.1 Design `DersSecimViewModel`: SeçilebilirDersler list, MevcutToplamKredi, KalanKredi, DönemBilgisi, SeçimAçıkMı.
        - [x]  5.3.2 Display for each course row: Course Code, Course Name, Instructor, Credits, **Day/Time blocks**, Capacity (`Dolu/Toplam`), status badge.
        - [x]  5.3.3 Listing filter: student's department + active term + `AktifMi = true`.
            - 5.3.3.1 **Design decision:** Courses at capacity are **not removed** from the list; display them with a "COURSE FULL" badge and disabled checkbox. This is actual SIS behavior and provides a better user experience. (We interpret document item 7 this way — explain the rationale in the presentation.)
            - 5.3.3.2 Display already-selected courses with a "SELECTED" badge and disable them.
        - [x]  5.3.4 Multiple selection with checkboxes (document item 8) + real-time client-side credit counter ("Selected: 21 / 30").
        - [x]  5.3.5 Client-side preliminary warnings (for UX only; **the server always makes the decision**): credit limit warning, full courses cannot be selected.
        - [x]  5.3.6 **Bulk Save** flow:
            - 5.3.6.1 Send the selected course IDs to the server.
            - 5.3.6.2 The server runs the rules chain **individually for each course**.
            - 5.3.6.3 **Decision: Partial success model.** Save successful selections and report failures with their reasons. The user does not lose four of five courses.
            - 5.3.6.4 Results screen: "4 courses added. 1 course could not be added: FIZ102 — conflicts with MAT101 on Tuesday 13:00–15:00."
            - 5.3.6.5 Refresh the list and credit counter when the operation is complete.
        - [x]  5.3.7 In Phase 5, this screen uses **classic POST**. It will be upgraded to AJAX in Phase 7 (as required by Note 1). Establish the screen's HTML structure from the start to facilitate the AJAX upgrade (with row-level `data-ders-id` attributes).
        - [x]  5.3.8 If the selection window is closed: disable all checkboxes and buttons and display an explanatory banner at the top. **Block the operation on the server as well** (hiding the button is insufficient).
    - [x]  Additions During Phase 5.3+ (Course Selection)
        - [x]  **Double-Click Exception Handling (BR-04)[cite: 1, 2]:** When the filtered unique index created in Block 0 takes effect, catch SQL errors 2601/2627 (`DbUpdateException`) inside `KontenjanliKaydet` and convert them into the message "You have already selected this course" (the student will not see a 500 error).
        - [x]  **Shared Conflict Helper[cite: 1]:** Apply BR-07 using the pure function `SaatCakismaHelper.CakisiyorMu`[cite: 1].
        - [x]  **Single Credit Calculator[cite: 1, 2]:** Centralize credit counting by using only `DersSecimServisi.KrediHesapla`[cite: 1, 2].
        - [x]  **Atomic Capacity Update[cite: 1, 2]:** Increment capacity usage through SQL using `UPDATE ... WHERE DoluKontenjan < Kontenjan` (ADR 2.7)[cite: 1, 2].
    - [x]  LIVE TEST
        - [x]  **Test 1: Basic UI and Dynamic Credit Counter (Client-Side)
        Preparation:** Enter the student panel and click "Course Selection" (`/OgrenciDers/Sec`) in the left menu/navbar.
        **Action:** Select the checkboxes next to several courses so that their total credits do not exceed 30, then deselect some of them.
        **Expected Result:**
        - The "Credits Used" counter at the upper right should increase instantly as you select checkboxes and decrease as you deselect them.
        - Course times (e.g. "Monday 09:00-11:00") and Capacity (e.g. "0 / 50") columns should appear in a readable format.
        - [x]  **Test 2: Client-Side (UI) Credit Limit Prevention (BR-06)
        Action:** Continue selecting courses until the total would exceed 30. (For example, if your current credits are 24, try selecting a 7-credit course.)
        **Expected Result:**
            - As soon as the limit is exceeded, a JavaScript `alert` should display the warning *"You are exceeding the credit limit (30)!"*
            - When you dismiss the warning, the last checkbox you clicked should automatically be deselected and the credit counter should turn red.
        - [x]  **Test 3: Partial Success and Timetable Conflict Verification (BR-07 & 5.3.6)
        Preparation:** Define two different courses in the admin panel (or SSMS) at **the same day and time** (e.g. Tuesday 13:00-15:00).
        **Action:** Select these two conflicting courses and a **third** non-conflicting course, then click "Save Selected".
        **Expected Result:**
            - The form is submitted, the operation finishes, and a yellow `TempData["Uyari"]` message appears.
            - The message says *"1 course added, but some courses could not be added:"* and directly below it displays *"Timetable Conflict: Course 'X' conflicts with course 'Y' on Tuesday"*.
            - This test demonstrates that rather than canceling all three courses, the system saves the one error-free course and rejects the problematic one (Partial Success).
        - [x]  **Test 4: Duplicate Operation and Capacity Prevention (BR-04 & BR-08)
        Preparation:** Look at the course successfully saved in the previous test and another course at full capacity (e.g. 50 / 50). (If necessary, set a course's `DoluKontenjan` to its `Kontenjan` value in SSMS.)
        **Expected Result:**
            - The row for the previously selected course should be green (success), with a **"SELECTED"** badge on the right.
            - The full course's row should be red (danger), with a **"COURSE FULL"** badge on the right.
            - The checkboxes on the left of both courses should be disabled, so neither can be selected again.
        - [x]  **Test 5: Manual Selection Window Lock (BR-02)
        Action:** In another tab, open the admin panel, click the active term's "Stop Selection" toggle, then return to the student course selection page and refresh (F5).
        **Expected Result:**
            - A red warning at the top of the page should read *"WARNING: Selection operations have been temporarily suspended by the administration."*
            - The entire list should remain visible, but **all checkboxes** and the **"Save Selected" button at the bottom should be disabled**.
    - [x]  5.4 Selected Courses Screen — *Document items 12–13* **[0.5 days]**
        - [x]  5.4.1 Display active-term selections as a table: Course Code, Name, Instructor, Credits, Day/Time, Selection Date, **Status**.
        - [x]  5.4.2 Display status with colored badges: Pending (yellow), Approved (green), Rejected (red).
        - [x]  5.4.3 Display the **rejection reason** for rejected courses (explanation written by the advisor).
        - [x]  5.4.4 Subtotal row: total credits (Pending + Approved only), course count.
        - [x]  5.4.5 **Drop Selection (Delete) operation:**
            - 5.4.5.1 Only selections in the "Pending" state can be deleted, and only while the selection window is **open**. (BR-09)
            - 5.4.5.2 Deletion = soft delete (`AktifMi=false`) + **decrement `DoluKontenjan` by 1 within the transaction**.
            - 5.4.5.3 Obtain confirmation with a modal.
            - 5.4.5.4 Log the operation.
        - [x]  5.4.6 **Previous Terms tab (COULD):** List selections from previous terms as read-only. A low-effort, impressive feature.
        - [x]  5.4.7 **Weekly Timetable view (COULD, strongly recommended):** A simple grid placing approved + pending courses into a day/time table. This is **visual evidence** of the conflict check working correctly and makes a difference in the presentation by itself. If time remains, implement it during the Phase 11 buffer.
    - [x]  LIVE TEST
        - [x]  Test 1: Visual Verification and Subtotals (5.4.1, 5.4.2, 5.4.4)
            - [x]  **Preparation:** If your basket is empty, select and save 2–3 random courses from `/OgrenciDers/Sec`.
            - [x]  **Action:** Navigate to `/OgrenciDers/Secilenler` from the menu.
            - [x]  **Expected Result:**
                - All selected courses should be listed in the table.
                - The Status column should contain a yellow **"Pending"** badge.
                - In the gray band at the bottom of the table, the total course count and total credits (e.g. "12 / 30") should be calculated exactly correctly.
        - [x]  Test 2: Safe Course Withdrawal Flow (5.4.5.3)
            - [x]  **Action:** Click the red **"Drop"** button next to a course in the table.
            - [x]  **Expected Result:**
                - The page should not refresh immediately; the browser should open a confirmation window (confirm) saying "Are you sure you want to drop this course? (The seat will be released)".
                - If you select "Cancel", nothing should happen.
                - When you select "OK", the button text should change to "Processing..." (double-click protection).
        - [x]  Test 3: Credit and Capacity Release Verification (BR-09, 5.4.5.2)
            - [x]  **Action:** Select "OK" in the window from Test 2 and wait for the operation to finish.
            - [x]  **Expected Result:**
                - When the page refreshes, a green success message should appear and the course should disappear from the list.
                - The "Total Credits" at the bottom should decrease immediately.
                - **Most Critical Step:** Return to `/OgrenciDers/Sec` (Course Selection). The "SELECTED" text next to the dropped course should be gone, its occupied capacity should have decreased by 1 (a seat released), and it should become selectable again (unlocked)!
        - [x]  Test 4: Selection Window Lock (Unauthorized Deletion Protection)
            - [x]  **Action:** Lock the system by setting the active term's `SecimManuelKapali` to `1` (True) from the database (or admin panel). Then refresh `/OgrenciDers/Secilenler` (F5).
            - [x]  **Expected Result:**
                - A yellow warning banner should appear at the top of the page: "Because the course selection period is closed..."
                - All red **"Drop"** buttons in the table should disappear completely (replaced by "-"). This prevents the student from getting into the system and deleting courses after selection ends.
                - *(Remember to reset `SecimManuelKapali` to `0` after finishing the test.)*
    - [x]  5.5 Student Module Verification **[0.4 days]**
        - [x]  5.5.1 Manually run all test scenarios T-06 … T-18 in Section 8.
        - [x]  5.5.2 Pay special attention to boundary cases: exactly 30 credits, end time = start time, last available seat.
        - [x]  5.5.3 Open two browser tabs and attempt "selecting a second time from a stale page" → verify that the server rejects it.
    - [x]  **DoD PHASE 5:** The eight-rule validation chain works in the Service layer; the conflict algorithm handles 6 boundary scenarios correctly; the credit limit is calculated from the DB; partial success reporting works; students can drop selections and capacity is returned correctly.
    - [x]  BEFORE and During Phase 6 (Advisor Approval Flow)
        - [x]  **Downgrade to Bootstrap 4.6.2 (BEFORE Phase 6)[cite: 1]:** Downgrade using `Uninstall-Package bootstrap` and `Install-Package bootstrap -Version 4.6.2`[cite: 1].
        - *Why:* The rejection reason modal (BR-15) in Phase 6.3.5.1 is incompatible with BS5[cite: 1]. Phase 6 cannot be written without the modal, so this cannot be deferred to Phase 11.
        - [x]  **Term Sealing Protection[cite: 2]:** Block approval/rejection/editing for past terms with `Donemler.KapatildiMi = true` (BR-20)[cite: 2].

## 24.08.2026

## OPUS CHECKPOINT

- [x]  Step 1: Quick Code Cleanup (O-1, O-2, O-4, K-3)
    - [x]  **1. `Ortak/Enums.cs`**
    Open the file and remove the entire dead `HaftaninGunu` enum block.
    - [x]  **2. `Ortak/EnumUzantilari.cs`** Make the `ToRozetCss` method compatible with Bootstrap 4:
    - [x]  **3. `Filters/RolYetkiAttribute.cs`** Remove type conversion and raw Session reads.
    - [x]  **4. `Controllers/OgrenciDersController.cs` (K-3)** Convert HTML tags in the TopluSec method into plain text.
- [x]  Step 2: View Synchronization (O-1)
    - [x]  **`Views/OgrenciDers/Secilenler.cshtml`**
    Remove the `if/else` chain determining badge color and call `ToRozetCss()` directly instead. Update the relevant table cell as follows.
- [x]  Step 3: Database and EDMX Integrity (D-1, D-2)
    - [x]  **1. SQL to Run in SSMS (D-1):**
    Add the missing FK constraints for Phase 6 referential integrity:
    - [x]  **2. EDMX Update (D-2):**
        - [x]  Open `Model1.edmx`, right-click the empty space and complete the operation using **Update Model from Database**.
        - [x]  Click the `Dersler` entity, select its `RowVersion` property, press F4 (Properties), and set **Concurrency Mode** to `Fixed`.
- [x]  Step 4: Hardening the Business Rules Engine (K-1, K-2)
    - [x]  **`Services/DersSecimServisi.cs`**
    In this step, close the TOCTOU vulnerability (K-1), move the validation chain inside `DersSec` into a transaction and acquire a row lock (UPDLOCK) for credit calculation. Convert capacity release in `DersBirak` to an atomic operation (K-2) as well.
    - [x]  Correct the `DurumMetni` assignment in the `GetirSecilenDersler` method:
    - [x]  Replace the capacity update code in `DersBirak` with an `UPDATE` query:
    - [x]  Delete the entire `DersSec` method and replace it with the following safe version:,
- [x]  Build

## PHASE 6 — Advisor Panel and Approval Mechanism **[1.5 Working Days]**

- [x]  6.1 Advisor Dashboard / Student List — *Document items 14–15* **[0.4 days]**
    - [x]  6.1.1 Summary cards: number of advisees, number of selections awaiting approval, approved/rejected counts for this term.
    - [x]  6.1.2 **Clarify the distinction between the two separate lists in the document (items 15 and 16):**
        - 6.1.2.1 **List A — "Students Enrolled in My Courses"** (item 15): all students registered in the courses the advisor **teaches** (they may be students of other advisors). This list is **read-only**; approval/rejection is not possible. Purpose: knowing "who enrolled in my course?"
        - 6.1.2.2 **List B — "My Advisees"** (item 16): students for whom `Ogrenciler.DanismanID = oturumdaki öğretmen` (the instructor in the session). Approval/rejection is performed **only here**.
        - 6.1.2.3 Make this distinction clear on the screen using headings and short explanations. **The evaluation panel will ask "Why are these two different?"; be ready with a clear answer.** (BR-13)
    - [x]  6.1.3 List A columns: Course, Student No, Full Name, Department, Selection Status, Selection Date. Filter by course.
- [x]  LIVE TEST
    - [x]  Test 1: Security and Authorization (IDOR Protection)
        - [x]  **Preparation:** Log out if a session is already active.
        - [x]  **Action:** Log in with a **Student** account and manually enter `/Ogretmen/Index` or `/Ogretmen` in the browser's address bar.
        - [x]  **Expected Result:** The system must not grant access and should redirect you to the unauthorized access page or home page (demonstrates that the `[RolYetki]` attribute works).
    - [x]  Test 2: Dashboard Summary Cards (6.1.1)
        - [x]  **Action:** Log out and log in this time as an **Instructor** (Advisor).
        - [x]  **Expected Result:**
            - 4 colored cards (Blue, Yellow, Green, Red) should appear correctly at the top.
            - **Total Advisees:** Should accurately display only the number of students you advise.
            - **Pending/Approved/Rejected:** Should calculate the counts of course selections precisely, limited to the *active term* and *your own advisees* (matching the database state).
    - [x]  Test 3: UX/UI and List Distinction (6.1.2.3 — Evaluation Panel Question)
        - [x]  **Action:** Examine the blue alert box in the middle of the page.
        - [x]  **Expected Result:**
            - The distinction between List A and List B should be clearly explained on the screen.
            - Clicking the **"Go to List B (My Advisees)"** button in the box should attempt to navigate to `/Ogretmen/Danisanlarim` in the address bar. *(A 404 Page Not Found error is normal at this point because we have not implemented 6.2 yet; we are only verifying that the route is correct.)* Return to the panel using the back button.
    - [x]  Test 4: List A Data Integrity and Read-Only Structure (6.1.3)
        - [x]  **Action:** Examine the **"List A: Students Enrolled in My Courses"** table at the bottom of the page.
        - [x]  **Expected Result:**
            - The table should list only students who selected **courses you teach** (they may not be your advisees; that is fine and is the purpose of List A).
            - The text in the "Status" column (Pending, Approved, etc.) should appear with the correct colored badges (Yellow, Green, Red) (this tests whether `ToRozetCss`, centralized in Phase 5, works).
            - **Most Critical Part:** The table must **NOT** contain Approve/Reject buttons. It must be read-only.
            - Typing a course code or student name in the "Search" box above the table should trigger instant filtering in DataTables.
- [x]  6.2 Advisee List — *Document item 16* **[0.3 days]**
    - [x]  6.2.1 Columns: Student No, Full Name, Year of Study, Number of Selected Courses, Total Credits, **Pending Approval Count**, Action.
    - [x]  6.2.2 Visually highlight rows with pending approvals (warning color / badge).
    - [x]  6.2.3 The "Approval Panel" button redirects to 6.3 (with the student ID parameter).
    - [x]  6.2.4 Filter: only those with pending selections / all. Search: full name, number.
- [x]  Short LIVE TEST
- [x]  6.3 Approval Panel — *Document items 17–19* **[0.8 days]**
    - [x]  6.3.1 **Authorization check (first line, without exception):** Is the advisor for the incoming `ogrenciId` the instructor in the session? If not, return `YetkisizErisim` + ERROR log. (BR-13, IDOR)
    - [x]  6.3.2 Header panel: student identity details, active term, **total credits**, course count.
    - [x]  6.3.3 Selection table: Course Code, Name, Credits, Day/Time, Selection Date, Status, **Approve / Reject** buttons.
    - [x]  6.3.4 **Approval flow:**
        - 6.3.4.1 Find the selection record and verify its status is "Pending" (duplicate operation protection).
        - 6.3.4.2 Set status to "Approved"; write `OnaylayanKullaniciID` and `OnayTarihi`.
        - 6.3.4.3 Record the operation in `IslemLoglari`.
        - 6.3.4.4 Update the row and counters on the page.
    - [x]  6.3.5 **Rejection flow:**
        - 6.3.5.1 Open a modal and require a **rejection reason** (min. 10 characters).
        - 6.3.5.2 Set status to "Rejected"; save the reason and date.
        - 6.3.5.3 **Critical decision:** When a course is rejected, **decrement `DoluKontenjan` by 1** (within the transaction). Rationale: a rejected course should no longer occupy a seat; otherwise capacity leaks and the course eventually appears full while seats remain available. **Recognizing this detail earns significant credit with the evaluation panel.**
        - 6.3.5.4 Subtract it from the student's total credits (automatically, because the calculation is based on the status filter).
        - 6.3.5.5 Log the operation.
    - [x]  6.3.6 **Bulk Operation (COULD):** "Approve All" button — works in a single transaction and reports partial success.
    - [x]  6.3.7 Buttons use classic POST in Phase 6; upgrade to AJAX in Phase 7 (document item 19).
    - [x]  6.3.8 **Admin using the same panel (item 21):** Share the approval panel view and service method; the only difference is the authorization check — skip the "own student?" check for Admin. Avoid duplicating code; use a single service with parameterized authorization checks.
- [x]  LIVE TEST
    - [x]  Test 1: Hacker Test (BR-13 IDOR Protection)
        - [x]  **Action:** Log in with an Advisor (Instructor) account.
        - [x]  **Scenario:** Enter `/Ogretmen/OnayPaneli?ogrenciId=X` in the address bar. (Replace X with the ID of a student who **is NOT your advisee**. For example, if their ID is 5.)
        - [x]  **Expected Result:** The system must not open the panel! It should redirect to the list with a red error *"Unauthorized operation: You can only approve courses for your own advisees"* (a security step that will earn considerable credit with the evaluation panel).
    - [x]  Test 2: Individual Approval and Duplicate Operation Protection
        - [x]  **Action:** Open the Approval Panel for one of your own advisees. Click the green **Approve** button for a course in the yellow (Pending) state.
        - [x]  **Expected Result:**
            - A form confirmation screen ("Are you sure?") should appear.
            - After confirmation, the page should refresh and the badge should become green **"Approved"**.
            - The **number should not change** in the *"Approved/Pending Credits"* counter at the top (pending credits were already counted; we decided this rule before Phase 6).
            - The green (Approve) and red (Reject) buttons should disappear (replaced by "-").
    - [x]  Test 3: Critical Capacity Release and Rejection Reason Modal (K-2)
        - [x]  **Preparation:** Note the `DoluKontenjan` count in the database for another pending course (e.g. *Software Engineering Fundamentals*) (for example, 15).
        - [x]  **Action:** Click the red **Reject** button for that course.
            - When the modal opens, try saving with an empty rejection reason or with 3 characters. (The system should stop you with HTML/JS.)
            - Now enter a valid reason (e.g. "Timetable conflict") and click "Reject and Release Seat".
        - [x]  **Expected Result:**
            - The badge should become red **"Rejected"**, and the reason you entered should appear below it.
            - The student's **Total Credits MUST DECREASE immediately** (because the rejected course no longer counts toward credits).
            - Check the database (SSMS) and confirm that the course's `DoluKontenjan` has decreased by 1 (from 15 to 14). *(This is the "Capacity Leak Prevention" that will impress the evaluation panel.)*.
    - [x]  Test 4: Bulk Approval and Partial Success
        - [x]  **Action:** For the remaining courses in the "Pending" state, click the **"Approve All Pending"** button at the top of the table.
        - [x]  **Expected Result:** All pending courses for that student should become green "Approved" in one transaction, and a green success message should appear.
- [x]  **DoD PHASE 6:** The advisor sees both lists; can approve only their own advisees; cannot access another advisor's student through the URL; rejection reason mandatory; capacity released upon rejection; Admin can use the same panel with full authority.

## PHASE 7 — jQuery / AJAX Integration (Polish Phase) **[1.0 Working Day]**

- [x]  **Implementation of Note 1.** This phase is a separate module after the skeleton is complete. Because the `SonucModel` pattern was established in Phase 2, **the business logic is not touched here**; only the transport layer changes.
- [x]  7.1 Shared AJAX Infrastructure
    - [x]  7.1.1 Write a central `ajaxGonder(url, veri, basariliCallback)` function in `site.js`.
    - [x]  7.1.2 **Sending the anti-forgery token with AJAX:**
        - 7.1.2.1 Render a hidden token field on the page; JS reads this value and adds it to the request body/header.
        - 7.1.2.2 **If this step is skipped, all AJAX POSTs return a 500 error** — a common AJAX pitfall.
    - [x]  7.1.3 Shared error handling:
        - 7.1.3.1 HTTP 401 / `oturumBitti: true` → "Your session has expired" warning + redirect to Login. **(A classic AJAX error is the login page's HTML appearing inside a div; this check prevents it.)**
        - 7.1.3.2 HTTP 500 → generic error message, details in the console, server-side log4net entry.
    - [x]  7.1.4 **Double-click protection:** Disable the button and display a spinner when a request begins; re-enable it when the response arrives. *(This is the first UI-side line of defense against the concurrency issue in Note 2.)*
    - [x]  7.1.5 Toast/alert notification component (Bootstrap alert) — display all AJAX results through it.
- [x]  LIVE TEST
    - [x]  **Test 1: Global CSRF Token and DOM Verification (7.1.2)**
        - [x]  **Action:** Press `F12` on any page and open the **Console** tab.
        - [x]  **Command:** `$('#global-csrf-token input[name="__RequestVerificationToken"]').val();`
        - [x]  **Expected Result:** A long encrypted token string is printed in the console (the value must not be `undefined` or empty).
    - [x]  **Test 2: Notification Component and Automatic Dismissal (7.1.5)**
        - [x]  **Action:** Paste the following commands into the console in order and press `Enter`:
            - `App.bildirimGoster("İşlem başarıyla tamamlandı!", "success");`
            - `App.bildirimGoster("Saat çakışması tespit edildi!", "warning");`
            - `App.bildirimGoster("Sunucu ile bağlantı koptu!", "danger");`
        - [x]  **Expected Result:** Shadowed, colored Bootstrap boxes with icons appear at the upper right of the screen and automatically disappear after 4 seconds.
    - [x]  **Test 3: Double-Click Protection and AJAX Request Verification (7.1.4)**
        - [x]  **Action:** Run the following code in the console:
            - `App.ajaxGonder("/Home/Index", {}, null, function(res){ console.log("AJAX Yanıtı Alındı:", res); });`
        - [x]  **Expected Result:** In the **Network** tab, observe that the request's `Headers` include the `__RequestVerificationToken` header and that the request returns `200 OK`.
- [x]  7.2 Upgrading the Course Selection Screen to AJAX — *Document item 11*
    - [x]  7.2.1 Use `DersSecimServisi` **without any changes**; add a new action returning `JsonResult` to the Controller.
    - [x]  7.2.2 Send the "Select" operation in the course row via AJAX; the page does not refresh.
    - [x]  7.2.3 Based on the returned result: update row status, increment the capacity counter, update the credit counter and display a message.
    - [x]  7.2.4 For bulk selection, show a separate result row for each course (partial success report).
    - [x]  7.2.5 In case of an error, return the row to its previous state (prevent the UI from diverging from the server).
    - [x]  7.2.6 **Critical rule:** Client-side calculated credit/capacity values are for display only. Overwrite them with the actual server values in each AJAX response.
- [x]  LIVE TEST
    - [x]  Test 1: Individual Selection and Instant UI Update
    - [x]  Test 2: Business Rule Error Handling (e.g. Conflict)
    - [x]  Test 3: Partially Successful Bulk Selection (Partial Success)
    - [x]  Test 4: Live Polling (Stale Data) Test
- [x]  7.3 Upgrading the Approval Panel to AJAX — *Document item 19*
    - [x]  7.3.1 Convert Approve/Reject buttons to AJAX.
    - [x]  7.3.2 Validate the reason field in the rejection modal on both client and server.
    - [x]  7.3.3 After the operation, update the row badge, top counters and total credits instantly.
- [x]  LIVE TEST
    - [x]  Test 1: Individual Approval and Instant DOM Update
    - [x]  Test 2: Client-Side Modal Validation
    - [x]  Test 3: Rejection with Reason and Instant Credit Reduction (Evaluation Panel Showcase)
    - [x]  Test 4: Bulk Approval Animation
- [x]  7.4 Auxiliary AJAX Improvements (If Time Permits)
    - [x]  7.4.1 Populate the advisor/course dropdown via AJAX when a department is selected (cascading dropdown).
    - [x]  7.4.2 Live search in the student list.
    - [x]  7.4.3 Perform deletion/deactivation operations using AJAX + modal.
    - [x]  7.4.4 Check course code/email uniqueness via AJAX before submitting the form.
- [x]  LIVE TEST
    - [x]  Test 1: Live Uniqueness Check on the Form (7.4.4)
    - [x]  Test 2: Instant Deactivation Without Page Refresh (7.4.3)
    - [x]  Test 3: Instant Live Search (7.4.2)
- [x]  **DoD PHASE 7:** Course selection and approval/rejection work without page refresh; anti-forgery token is validated in AJAX; session expiration is handled correctly in AJAX; double-clicking is prevented; no errors in the JavaScript console.
- [x]  Additions During Phase 7 (AJAX and Frontend)
    - [x]  **AJAX CSRF Security Filter[cite: 2]:** Write the `[AjaxValidateAntiForgeryToken]` filter to validate JSON requests and run it through the HTTP header[cite: 2].
    - [x]  **Stale Data Polling[cite: 2]:** Update course capacity via JS every 25 seconds[cite: 2].

## UX PHASE

- [x]  15+ operations carried out

## 25.08.2026

- [x]  **PACKAGE 1**
- [x]  Content\Site.css
- [x]  Scripts\site.js
- [x]  Views\Shared_Layout.cshtml
- [x]  Views\Shared_NavbarPartial.cshtml
- [x]  Views\Shared_MesajPartial.cshtml
- [x]  Views\Shared_OnayModal.cshtml
- [x]  **PACKAGE 2**
- [x]  7. Views\Hesap\Giris.cshtml
- [x]  8. Views\Home\Index.cshtml
- [x]  9. Views\Home\About.cshtml
- [x]  10. Views\Home\Contact.cshtml
- [x]  11. Views\Hata\YetkisizErisim.cshtml
- [x]  12. Views\Hata\SayfaBulunamadi.cshtml
- [x]  13. Views\Hata\SunucuHatasi.cshtml
- [x]  **PACKAGE 3**
- [x]  14. Views\Ogrenci\Index.cshtml
- [x]  15. Views\OgrenciDers\Sec.cshtml
- [x]  16. Views\OgrenciDers\Secilenler.cshtml
- [x]  **PACKAGE 4**
- [x]  17. Views\Ogretmen\Index.cshtml
- [x]  18. Views\Ogretmen\Danisanlarim.cshtml
- [x]  19. Views\Ogretmen\OnayPaneli.cshtml
- [x]  **PACKAGE 5**
- [x]  20. Views\Admin\Index.cshtml
- [x]  21. Views\AdminDonem\Index.cshtml
- [x]  22. Views\AdminDonem\Ekle.cshtml
- [x]  23. Views\AdminDonem\Duzenle.cshtml
- [x]  24. Views\AdminBolum\Index.cshtml
- [x]  25. Views\AdminBolum\Ekle.cshtml
- [x]  26. Views\AdminBolum\Duzenle.cshtml
- [x]  27. Views\AdminOgretmen\Index.cshtml
- [x]  28. Views\AdminOgretmen\Ekle.cshtml
- [x]  29. Views\AdminOgretmen\Duzenle.cshtml
- [x]  30. Views\AdminOgretmen\Detay.cshtml
- [x]  31. Views\AdminOgrenci\Index.cshtml
- [x]  32. Views\AdminOgrenci\Ekle.cshtml
- [x]  33. Views\AdminOgrenci\Duzenle.cshtml
- [x]  34. Views\AdminOgrenci\Detay.cshtml
- [x]  35. Views\AdminDers\Index.cshtml
- [x]  36. Views\AdminDers\Ekle.cshtml
- [x]  37. Views\AdminDers\Duzenle.cshtml
- [x]  38. Views\Ogretmen\OnayPaneli.cshtml *(Package 5 correction — same file as #19, overwritten again)*
- [x]  On the admin panel's new student definition page, clicking Save Student with all fields empty throws an error.
 	[System.InvalidOperationException not handled by user code]
- [x]  Remove the dropdownlist for Admin in the login section.
- [x]  Fix errors in new student and instructor creation.
- [x]  On Define New Department, trying to create a department with empty fields shows an empty red box at the top; partially fix it.
- [x]  When adding/editing a term, course selection can be scheduled after the term dates. Investigate the logic carefully; I do not think this should be possible.
- [x]  There are too many colors; it is tiring.
- [x]  The **Your Two Different Roles in the System** text should not appear on the home page of someone who is not an advisor.
- [x]  Look closely at approved/pending credits in the advisor panel and test thoroughly. It did not seem logical that the value does not change upon approval and pending credits remain at 30.
- [x]  The basket section in the student panel makes little sense; make it more professional.
- [x]  Remove the text at the bottom saying this is Berk's internship project.
- [x]  Substantial UX improvements are needed.
- [x]  The home page will change substantially.

## 26.08.2026

## PHASE 8 — log4net and Global Error Handling **[0.5 Working Days]**

- [x]  8.1 Completing log4net Configuration
    - [x]  8.1.1 Configure **AdoNetAppender** for the `Loglar` table (Date, Thread, Level, Logger, Message, Exception, KullaniciID, Url, IP fields).
    - [x]  8.1.2 Retain **RollingFileAppender** (so logs are not lost when the DB is unavailable — dual channel).
    - [x]  8.1.3 Set log levels: DEBUG during development, INFO for presentation/delivery.
    - [x]  8.1.4 Consider keeping the configuration in a separate `log4net.config` file instead of `web.config` (changing web.config restarts the application; a separate file is cleaner).
    - [x]  8.1.5 Deliberately generate an error and verify it is written to both the table and the file.
- [x]  LIVE TEST
- [x]  8.2 Global Error Handling Chain
    - [x]  8.2.1 **Layer 1 — `HataYakalaAttribute`** (custom `HandleErrorAttribute`): catches and logs errors in Controller actions and displays a user-friendly error page.
    - [x]  8.2.2 **Layer 2 — `Global.asax` `Application_Error`:** catches errors outside the filter (routing, view rendering).
    - [x]  8.2.3 **Layer 3 — AJAX errors:** return errors in JSON format, not an HTML error page.
    - [x]  8.2.4 Context to log: date, user ID/role, request URL, HTTP method, IP, exception type, message, **stack trace**, inner exception.
    - [x]  8.2.5 **Never show a stack trace to the user** — it is information leakage. The ideal solution is to display an "Error Reference No." and make the log searchable by that number (small effort, big impact).
    - [x]  8.2.6 Set `customErrors mode="On"` and verify that the Yellow Screen of Death (YSOD) does not appear.
- [x]  LIVE TEST
    - [x]  Test 1: Global Error Page and Reference Code (YSOD Prevention)
    - [x]  Test 2: JSON Error Contract for AJAX Requests
    - [x]  Test 3: 404 (Page Not Found) Handling
- [x]  8.3 Operation/Audit Log
    - [x]  8.3.1 Events to record in `IslemLoglari`: login, logout, failed login, course selection, course withdrawal, approval, rejection, all CRUD operations, deactivation/restoration, unauthorized access attempt.
    - [x]  8.3.2 Fields: KullaniciID, Rol, IslemTipi, TabloAdi, KayitID, Aciklama, EskiDeger, YeniDeger, IP, Tarih.
    - [x]  8.3.3 (COULD) Add a read-only "System Records" screen to the admin panel: filters + pagination. **Opening and showing the screen in the presentation is ten times more effective than saying "there is logging".**
- [x]  LIVE TEST
    - [x]  Step 1: Trigger the Log
    - [x]  Step 2: SQL Table Check (Persistent Data)
- [x]  **8.4 Hidden Developer Sandbox (Shadow Environment) and AI Analysis Screen**
    - [x]  **8.4.1 Hidden Controller (`DevSandboxController`):** Create an isolated controller with no link in any Layout menu, accessible only by entering `/DevSandbox` in the browser.
    - [x]  **8.4.2 Read-Only AI Feed:** This page does not query the database; it only reads the in-memory `AiLogDispatcher.GetRecentLogsForAi()` queue established in Phase 8.3 to display the last 10 operations.
    - [x]  **8.4.3 "Simulate (Dry Run)" Architecture:** Correction suggestions generated by AI or settings you change in the panel never issue `UPDATE/INSERT` to SQL. They are applied virtually only in `Session` or `TempData` and displayed to you as "This would be the result" (complete sandbox isolation).
    - [x]  **8.4.4 Hacker/Dev UI Design:** Unlike the classic SIS UI, design a special single-page interface with a black/dark theme (Dark Mode), a console-like feel and AI chat/analysis.
- [x]  LIVE TEST
- [x]  **DoD PHASE 8:** A deliberately generated error appears in both the file and DB; the user does not see the stack trace; critical business events appear in the audit log.

## PHASE 9 — Concurrency, Transactions and Security Hardening **[1.0 Working Day]**

**Implementation of Note 2 and the evaluation panel's favorite section.** These 6 hours are the cost of being able to answer the most difficult question in the presentation.

- [x]  9.1 Defining the Race Condition Problem
    - [x]  9.1.1 Scenario: two students click "Select" at the same time for a course with one seat remaining.
    - [x]  9.1.2 Why the naive solution fails: in the microseconds between checking with `SELECT COUNT` and performing `INSERT`, the other request passes the same check → **capacity is exceeded (31/30)**.
    - [x]  9.1.3 Add a written analysis of this scenario to the document and include it on a presentation slide (with a diagram/drawing).
- [x]  9.2 Implementing the Solution (ADR 2.7)
    - [x]  9.2.1 **Step 1 — Begin a transaction** (`TransactionScope` or EF `Database.BeginTransaction`). The `ReadCommitted` isolation level is sufficient because the critical check has been moved into an atomic UPDATE.
    - [x]  9.2.2 **Step 2 — Atomic conditional update:** Increment capacity usage in a single operation by putting the `DoluKontenjan < Kontenjan` condition **in the UPDATE statement's WHERE clause**.
    - [x]  9.2.3 **Step 3 — Check the number of affected rows.** If 0: capacity has been filled → roll back the transaction and return the message "The course just reached capacity."
    - [x]  9.2.4 **Step 4 — If 1:** INSERT the `DersSecimleri` record.
    - [x]  9.2.5 **Step 5 — Commit.** If any step fails, **rollback** (the capacity increment is also undone).
    - [x]  9.2.6 **Step 6 — Catch unique index violations:** If the same student-course-term record is submitted a second time, the DB throws an error; catch this exception specifically and convert it to "You have already selected this course." Never show raw SQL errors to the user.
    - [x]  9.2.7 **Step 7 — Implement course withdrawal and rejection operations with the same transaction discipline** (capacity decrement + status update must be atomic).
- [x]  9.3 Verification (Producing Evidence)
    - [x]  9.3.1 Create a test course with a capacity of 1.
    - [x]  9.3.2 Log in as two students in different browsers (or normal + incognito window) and attempt to select the course at the same time.
    - [x]  9.3.3 Expected result: one succeeds, the other receives a "course full" message. `DoluKontenjan` must **never** exceed `Kontenjan`.
    - [x]  9.3.4 **Record/capture the screen for this test** → play it during the presentation. Showing instead of just describing provides a clear advantage.
    - [x]  9.3.5 (Advanced, if time permits) Send 20 concurrent requests with a simple load test script and verify data consistency.
- [x]  REMOVE LOGIN DROPDOWN FIRST
- [x]  9.4 General Security Hardening Checklist
    - [x]  9.4.1 **SQL Injection:** All data access through EF/LINQ; if raw SQL is used, it must **always be parameterized**. Query construction by string concatenation is **prohibited**.
    - [x]  9.4.2 **XSS:** Razor encodes by default. Scan `@Html.Raw` usage and remove it unless necessary.
    - [x]  9.4.3 **CSRF:** Verify individually that all POST actions have `[ValidateAntiForgeryToken]` (including AJAX).
    - [x]  9.4.4 **IDOR:** Scan all actions receiving ID parameters; add ownership checks if missing.
    - [x]  9.4.5 **Over-posting (Mass Assignment):** Verify that views do not bind directly to entities; bind only ViewModels.
    - [x]  9.4.6 **Password policy:** Minimum 6–8 characters, hashed storage, no passwords written to logs.
    - [x]  9.4.7 **HTTP security headers (low-effort gain):** Add `X-Frame-Options`, `X-Content-Type-Options`; hide `X-AspNet-Version` and `Server` headers.
    - [x]  9.4.8 **Authorization matrix test:** Create a table of 3 roles × all main actions; manually test each cell and mark the result (Section 8, T-19).
    - [x]  9.4.9 **File/config:** `customErrors="On"`, `debug="false"` (before delivery), no unnecessary privileges in the connection string.
- [x]  LIVE TEST
    - [x]  1. Browser Cache & Secure Logout Test (NoCache & Session Fixation)
    - [x]  2. HTTP Security Headers Test (DevTools)
    - [x]  3. Information Leakage & Error Hiding Test (CustomErrors)
- [x]  **DoD PHASE 9:** Concurrent selection test does not exceed capacity and evidence screenshot captured; CSRF protection on all POSTs; authorization matrix entirely green; no raw SQL/`Html.Raw` usage.
- [x]  🗄️ SECTION 3: ITEMS DEFERRED TO PHASES 8, 9 AND 11 (UX, SECURITY AND DOCUMENTATION)
    - [x]  A. Security, Auditing and Error Handling (Phases 8 and 9)
        - [x]  **Complete the Audit Engine[cite: 1]:** Fill in the `DenetimHelper` class created in Block 0 so it writes records to the database (`IslemLoglari`)[cite: 1].
        - [x]  **Session Fixation Protection[cite: 2]:** Regenerate the Session ID immediately after login[cite: 2].
        - [x]  **Web.config Cleanup & Cache Protection[cite: 1]:** `debug="false"`, enable `customErrors` and add the `[NoCache]` filter to all Controllers[cite: 1].

#### OPUS CHECKPOINT → OVER TOKEN X continue next day

## UX Mobile Integration

- [x]  **Stage 0: Institutional and Mobile-Focused Login Architecture**
- [x]  **Stage 1: Core Skeleton and Mobile Menu (Drawer / Off-Canvas) Repair**
- [x]  **Stage 2: Adapting the Topbar and Header Layout for Mobile**
- [x]  **Stage 3: Tables and Data Lists (Most Critical SIS Problem)**
- [ ]  **Stage 4: Filter Bars, Search Boxes and Modals**
- [ ]  **Stage 5: Improvements to Role-Specific Screens**

## 27.08.2026

## *OPUS CHECKPOINT 4*

### PHASE C4: Retrospective Architecture and Security Improvements (Opus Refactoring)

- [x]  C4.1 Repairing the Audit and Logging Engine
    - [x]  **C4.1.1 Ensuring Session Role Synchronization**
        - C4.1.1.1 In `HesapController` and `BaseController`, add not only "RolID" but also the "Rol" key as a byte to Session during login.
        - C4.1.1.2 Remove the complex role-reading logic in the `DenetimHelper` method and switch to safe direct reading through `SessionHelper.RolID`.
    - [x]  **C4.1.2 Operation Logs Table and EDMX Update**
        - C4.1.2.1 In SQL Server, temporarily update the `KullaniciID` and `RolID` columns of the `IslemLoglari` table to allow "NULL" values (so anonymous errors can be logged).
        - C4.1.2.2 Refresh the `.edmx` (Entity Framework) model in Visual Studio using "Update Model from Database".
    - [x]  **C4.1.3 Independent Logging and Operation Type Corrections**
        - C4.1.3.1 Add the `DenetimHelper.YazBagimsiz` method to IDOR (Unauthorized Access) and Business Rule (BR) violations outside the transaction block (to prevent logs from being removed by rollback).
        - C4.1.3.2 Move the `AiLogDispatcher.EnqueueLog` code that feeds the AI RAM queue exclusively into the independent method that writes a persistent record.
        - C4.1.3.3 Replace incorrect log naming (such as labeling a logout log "Add") with the correct names in the Enum (IslemTipi.Cikis, etc.).
- [x]  LIVE TEST
    - [x]  1. Anonymous Failed Login & NULL Column Test (K-2 / C4.1.2)
    - [x]  2. Secure Login & RolID Synchronization Test (C4.1.1)
    - [x]  3. Logout Operation Enum & Naming Test (O-1 / C4.1.3)
    - [x]  4. IDOR Attempt & Independent Logging Test (Y-8 / C4.1.3)
- [x]  C4.2 Security and Session Hardening
    - [x]  **C4.2.1 Isolated Developer Panel (DevSandbox) Security**
        - C4.2.1.1 Add `[RolYetki(RolTipi.Admin)]` and `BaseController` inheritance to `DevSandboxController` (to block anonymous access).
        - C4.2.1.2 Add `[AjaxValidateAntiForgeryToken]` to the method performing POST operations.
    - [x]  **C4.2.2 Full Session Fixation (Session Hijacking) Protection**
        - C4.2.2.1 Remove the incorrect `Abandon()` operation from `HesapController.Giris` and instead use `SessionIDManager` to generate a genuine new Session ID at the ASP.NET level.
    - [x]  **C4.2.3 Brute Force, IP Restriction and Active Status Protection**
        - C4.2.3.1 Write a simple IP-based rate limiter running in RAM (e.g. 15 attempts in 5 minutes).
        - C4.2.3.2 Add a "Lock End Date" condition to the cookie restoration method so locked accounts cannot bypass the system with a "Remember Me" cookie.
        - C4.2.3.3 Add an active-status check to `BaseController` that runs every 60 seconds (so someone deactivated by an administrator while they have an active session is removed from the system promptly).
- [x]  LIVE TEST
    - [x]  1. DevSandbox Authorization Barrier Test (C4.2.1)
    - [x]  2. Session Fixation (Session ID Rotation) Test (C4.2.2)
    - [x]  3. IP-Based Brute Force Protection Test (C4.2.3.1)
    - [x]  4. Immediate Session Termination (Real-Time Active Status) Test (C4.2.3.3)
- [x]  C4.3 Business Logic and Data Integrity
    - [x]  **C4.3.1 Cleaning Up Ghost Capacity Usage (Deactivation Operations)**
        - C4.3.1.1 When a student is deactivated, cancel only their unapproved courses in the "Pending" state and atomically release the occupied seats (DoluKontenjan - 1) in the database.
        - C4.3.1.2 When deactivating a course, introduce the restriction "A course with pending selections cannot be deactivated".
    - [x]  **C4.3.2 Credit and Active Selection Locks**
        - C4.3.2.1 Prevent subsequent changes to the "Term" and "Department" of a course that contains active course selections.
        - C4.3.2.2 When increasing the Credit/ECTS value of a course with active selections, test whether existing students taking the course would exceed the 30-credit ceiling.
    - [x]  **C4.3.3 Reintroducing the Term Sealing (BR-20) Rule**
        - C4.3.3.1 Add a check called "DönemİşlemeAçıkMı" to `OnayServisi` (to prevent manipulation of past terms during course approval or rejection).
        - C4.3.3.2 Write the "Close/Seal" method in the admin panel that completely closes a term. *(Note: It will be written but not used during testing.)*
    - [x]  **C4.3.4 Advisor and Department Integrity**
        - C4.3.4.1 When adding or editing a student, verify on the server that the selected instructor actually belongs to that department.
    - [x]  **C4.3.5 UPDLOCK Symmetry for Course Withdrawal**
        - C4.3.5.1 Add the same `UPDLOCK, HOLDLOCK` row lock used to prevent conflicts in the Course Selection method to the Course Withdrawal method.
- [x]  LIVE TEST
    - [x]  1. Ghost Capacity and Atomic Release During Deactivation Test (C4.3.1.1)
    - [x]  2. Restriction on Deactivating a Course with Pending Selections Test (C4.3.1.2 / BR-11)
    - [x]  3. Locking Identifying Fields of a Course with Active Selections Test (C4.3.2.1 / BR-05)
    - [x]  4. Advisor–Department Matching Server-Side Security Test (C4.3.4)
    - [x]  5. Course Withdrawal Symmetry & Row-Lock Verification (C4.3.5)
- [x]  C4.4 Code Cleanup, Error Handling and UX
    - [x]  **C4.4.1 Eliminating Swallowed Errors (Blind Catch) and Leaks**
        - C4.4.1.1 Convert blocks without an exception variable (`catch (Exception)`) to `catch (Exception ex)` and write errors to files with LogHelper.
        - C4.4.1.2 Replace the leaking try-catch in `DonemServisi`, which fails and prints raw SQL table names to the UI, with a generic message (e.g. An unexpected error occurred).
    - [x]  **C4.4.2 Layer Violations and LINQ Translation Fixes**
        - C4.4.2.1 Remove the `StringComparison` matching in `BolumServisi` that SQL cannot understand, and convert it to a simple `==` comparison.
        - C4.4.2.2 Remove the AJAX deactivation method in `AdminOgrenciController` and delegate the work directly to `OgrenciServisi`.
    - [x]  **C4.4.3 User Experience (UX) and Visual Improvements**
        - C4.4.3.1 Fix colorless badges by updating badge types in `EnumUzantilari` from Bootstrap 4 (`badge-warning`) to the Bootstrap 5 format (`bg-warning`) used by the project.
        - C4.4.3.2 Fix the error that displays failures in bulk course selection using HTML tags such as `<strong>` by converting them to plain text.
        - C4.4.3.3 Hide dates such as "01.01.0001" appearing in the UI due to invalid empty date values / handle nulls.
    - [x]  **C4.4.4 Dead Code and Template Cleanup**
        - C4.4.4.1 Completely remove the unnecessary `HomeController` and Home view folder containing English content left over from the default Visual Studio setup.
        - C4.4.4.2 Remove the unnecessary Claim Type definition (`Global.asax`) and the duplicate `HandleErrorAttribute` line (`FilterConfig`).
- [x]  LIVE TEST
    - [x]  1. Department Creation and Duplicate Record LINQ Verification (C4.4.2.1 / K-4)
    - [x]  2. Bootstrap 5 Status Badge Color Verification (C4.4.3.1 / O-6)
    - [x]  3. Bulk Course Selection HTML Tag Cleanup (C4.4.3.2 / O-7)
    - [x]  4. Term Date 01.01.0001 Overflow Check (C4.4.3.3 / O-3)
    - [x]  5. Leftover Template Route Check (C4.4.4.1)

### PHASE 10 — Realistic Data Simulation and Demo Setup (Using SQL Scripts)

- [x]  10.1 Database Cleanup and Shared Identity Generation
    - [x]  10.1.1 **Table Cleanup (Truncate/Delete):** Ask AI for an SQL block that clears all `DersSecimleri`, `DersSaatleri`, `Dersler`, `Ogrenciler`, `Ogretmenler`, `Kullanicilar`, `Donemler` and `Bolumler` tables in the existing database in hierarchical order, preserves the `Roller` and `SecimDurumlari` constants and resets `IDENTITY` counters.
    - [x]  10.1.2 **Universal Password Constants:** Ask AI to generate a valid hash and salt for the password `ydcu1234`. Use these values in INSERT operations for the demo administrator, all instructors and 500+ students.
- [x]  10.2 Establishing the Institutional Skeleton (Departments and Terms)
    - [x]  10.2.1 **Departments (10):** Ask AI to generate 10 realistic departments suited to the YDÇÜ theme and faculties (e.g. Computer Engineering, Software Engineering, Industrial Engineering, Mechanical Engineering, Metallurgical and Materials Engineering, Electrical and Electronics Engineering, Environmental Engineering, Business Engineering, Mechatronics Engineering, Chemical Engineering).
    - [x]  10.2.2 **Terms (3):** Ask AI to generate 3 term records, 2 sealed past terms (2025-2026 Fall, 2025-2026 Spring) and 1 active term "currently in course selection week" (2026-2027 Fall).
- [x]  10.3 Establishing the Academic Staff (Instructors)
    - [x]  10.3.1 **Instructors (50):** Ask AI to generate data for 50 academic staff members, 5 per department, with titles such as Professor, Associate Professor and Assistant Professor, email format `ad.soyad@ydcu.edu.tr` and five-digit staff numbers (10001 - 10050).
    - [x]  **10.3.2 Advisor Role Distinction:** Of the 5 instructors per department, designate only **3 as advisors** (30 advisor instructors in total). The remaining **2 instructors (20 in total)** will only teach courses and have 0 advisees. This also tests the empty-state UX in the panel of instructors without advisees.
- [x]  🛑 **LIVE TEST 1:** Import departments (10), terms (3) and instructors (50) through SQL. Log in as Admin in the UI and check lists, pagination and filtering behavior.
- [x]  10.4 Establishing the Student Pool
    - [x]  10.4.1 **Students (500+):** A total of **500 students**, 50 per department across 10 departments (evenly distributed across years 1, 2, 3 and 4; enrollment years 2023, 2024, 2025 and 2026).
    - [x]  10.4.2 **Student Number Format:** Generate seven-digit numbers according to the YDÇÜ standard (Enrollment Year [2 digits] + Department ID [2 digits] + Sequence No. [3 digits] -> e.g. `2401001` - `2410050`) and institutional emails in the format `ogrno@ogr.ydcu.edu.tr`.
    - [x]  **10.4.3 Advisor Matching:** Assign the 50 students in each department only to that department's designated **3 advisors** (e.g. 20 to advisor 1, 20 to advisor 2, 10 to advisor 3). Fully apply BR-13 and data integrity rules by not assigning instructors outside the student's department.
- [x]  🛑 **LIVE TEST 2:** Import 500 students through SQL. Confirm that advisor instructors see advisee lists of 10–20 students, and that **instructors who are not advisors see an empty list without system errors**. Run pagination and search tests in the admin panel.

## 28.08.2026

- [x]  10.5 Course Catalog and Weekly Timetable
    - [x]  10.5.1 **Courses (200):** A total of **200 courses**, 20 per department across 10 departments (including shared service courses and required/elective departmental courses). Credits between 2 and 6, capacities between 30 and 80. Define realistic course codes (BLM101, YZM202, END301, MAT101, etc.).
    - [x]  10.5.2 **Course Times (Blocks):** Ask AI to add one or two time blocks to each course (Monday-Friday 09:00-17:00, including classroom codes).
    - [x]  10.5.3 **Instructor Timetable Check:** Enforce the requirement that AI must not assign two different courses to the same instructor at the same time (BR-12) and construct a weekly timetable without classroom or instructor conflicts.
- [x]  🛑 **LIVE TEST 3:** Import 200 courses and time blocks through SQL. Check course lists, department-based filters and capacity bars in the UI.
- [x]  10.6 Realistic SIS Scenarios (Golden Scenario Matrix)
    - [x]  10.6.1 **Preparing Evaluation Panel Test Scenarios (Special Data):** Ask AI to create `DersSecimleri` and `Dersler` records simulating the following specific scenarios:
        - **Scenario 1 (Race Condition):** A critical last-seat course with capacity 50 and occupied capacity 49 (e.g. `BLM401`).
        - **Scenario 2 (Full Course):** A course at full capacity 40/40 and closed to selection.
        - **Scenario 3 (Conflict):** Two courses deliberately scheduled at the same day/time (to show the BR-07 conflict warning in the student UI).
        - **Scenario 4 (Boundary Case — Consecutive Times):** Two consecutive courses, one 09:00-11:00 and the other 11:00-13:00 (to demonstrate that the timetable conflict algorithm is precise and error-free).
        - **Scenario 5 (Credit Limit Exceeded — BR-06):** The demo student (`2401001@ogr.ydcu.edu.tr`) will already have 27 credits of "Approved" courses. Attempting to add a 4-credit course will result in a 30-credit limit error.
    - [x]  10.6.2 **Populating the System (Large-Volume Simulation):** Generate course selections for 500 students in active and past terms (Pending, Approved, Rejected) so that advisor approval queues, course occupancy rates and admin statistics panels appear fully populated.
- [x]  🛑 **LIVE TEST 4 (FINAL):** Import scenario data. Log in with demo student, demo advisor and administrator accounts and test that the statistics for 500+ students, pending advisor approvals and golden scenario restrictions work flawlessly.

- [x]  PROJECT EXTENSIONS PLANNED.
- [x]  Adjustments made
- [x]  UX tasks identified
- [x]  2 independent FX changes made

++++