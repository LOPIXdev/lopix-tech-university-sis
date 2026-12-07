# Progress

---

# <u>CORE PHASE (FC)</u>

# FC 0 — Analysis, Environment and Infrastructure Setup

- Each screen will have a code. No need to memorize them for now; use this table when you encounter one:

| Screen Code | Screen | Document item | Controller | Main Actions | Role |
| --- | --- | --- | --- | --- | --- |
| E-01 | Login | 1–4 | Hesap | Giris (GET/POST), Cikis | Everyone |
| E-02 | Student Dashboard | 5–6 | Ogrenci | Index | Student |
| E-03 | Course Selection | 7–11 | OgrenciDers | Sec (GET), DersSec (POST/JSON), TopluSec | Student |
| E-04 | Selected Courses | 12–13 | OgrenciDers | Secilenler, SecimBirak (POST) | Student |
| E-05 | Advisor Panel / Students Taking My Courses | 14–15 | Danisman | Index, DersimiSecenler | Instructor |
| E-06 | Advisee List | 16 | Danisman | Danisanlarim | Instructor |
| E-07 | Approval Panel | 17–19 | Onay | Panel, Onayla (POST/JSON), Reddet (POST/JSON) | Instructor, Admin |
| E-08 | Admin Dashboard | 20–21 | Admin | Index, BekleyenOnaylar | Admin |
| E-09 | Student Management | 22–23 | AdminOgrenci | Index, Ekle, Duzenle, Durum, Detay | Admin |
| E-10 | Instructor Management | 24–25 | AdminOgretmen | Index, Ekle, Duzenle, Durum | Admin |
| E-11 | Course Management | 26–27 | AdminDers | Index, Ekle, Duzenle, Durum, Saatler | Admin |
| E-12 | Academic Term Management | 28–29 | AdminDonem | Index, Ekle, Duzenle, Aktiflestir, SecimAcKapat | Admin |
| E-13 | Department Management | 30 | AdminBolum | Index, Ekle, Duzenle, Durum | Admin |
| E-14 | Error Pages | — | Hata | SayfaBulunamadi, SunucuHatasi, YetkisizErisim | Everyone |
| E-15 | System Records *(COULD)* | — | AdminLog | Index | Admin |

**Note: Total:** 14 mandatory screen groups, ~45 actions. This is feasible in 17 days — **but only if you stick to the shared CRUD template in Phase 4.** If you design each module from scratch, you will not finish in time.

- Scenario notes
    - 0.1.2.1 Can a student **select a rejected course again?** → **Decision: Yes.** The rejected record is deactivated and a new record is created. (This affects unique index design → see 5.9)
    - 0.1.2.2 Can a student remove an **approved** course? → **Decision: No.** Only selections with the “Pending” status can be removed.
    - 0.1.2.3 Does the student see only courses from **their own department**? → **Decision: Yes** (as required by the document). However, add the `Dersler.OrtakMi` flag for shared/service courses; this can be extended later.
    - 0.1.2.4 The credit limit is 30; **which course statuses count?** → **Decision: Pending + Approved.** Rejected courses do not count. A GPA-based credit limit was noted as a possible extension if time remained at the end of the project.
    - 0.1.2.5 Can an advisor later approve a course they **rejected**? → **Decision: Yes**, but the rejection reason is logged and the history remains in `IslemLoglari`.
    - 0.1.2.6 How many terms can be “active” at once? → **Decision: Only 1.** When a new term is activated, the others are automatically deactivated (within a transaction).
- **Out of Scope (WON'T HAVE) Decision List:**
• Transcript / Grade Entry / GPA Calculation  
• Email (SMTP) Notifications  
• Course Prerequisites  
• Multilingual Support  
*Rationale:* These features were excluded to focus on system security, timetable conflict algorithms and concurrency solutions during the 17-day development period.
- **0.3 Plan B — Offline (Local) Version Control:**
    - Due to company network restrictions, version control will be maintained through a **local Git repository**.
    - Daily commit discipline will continue locally; `.sql` and code backups will be securely transferred to a personal environment at the end of each phase.
    - A local repository was created:
        
        ![image.png](image.png)
        
    - The local Phase 0 repository was created; from now on, it will be updated at the end of every phase.

# FC 1 — Database Design and Modeling

## <u>1.1 Conceptual Design</u>

- 1.1.1 List the entities: Kullanıcı (User), Rol (Role), Öğrenci (Student), Öğretmen (Instructor), Bölüm (Department), Dönem (Term), Ders (Course), DersSaati (Course Time), DersSeçimi (Course Selection), SeçimDurumu (Selection Status), Log, İşlemLogu (Operation Log). The number of entities is more than sufficient for the project.
- 1.1.2 Relationships and cardinalities were established:
    - Department (1) — (N) Student
    - Department (1) — (N) Course
    - Instructor (1) — (N) Student *(advising relationship)*
    - Instructor (1) — (N) Course *(course instructor)*
    - Term (1) — (N) Course
    - Course (1) — (N) Course Time
    - Student (N) — (N) Course → resolved through the **DersSecimleri** intermediary table (it is a full entity, not just a junction, because it carries additional fields)
    - User (1) — (0..1) Student **or** (0..1) Instructor

## <u>1.2 Physical Design (Creating Tables in SSMS)</u>

- The `XXXMASKEDXXXX` database was created using SSMS.
- All tables were created as planned, in accordance with the rules. Example table:


---

<u>*1.3+ HandBook:*</u>

[Phase 1.3 — Constraints, Indexes and Integrity Handbook](FAZ_1_3_Kisitlar_Indeksler_Butunluk_ElKitabi.md)

## <u>1.3 Constraints, Indexes and Integrity</u>

- First, extensive research was conducted and detailed learning notes were prepared, covering concepts, manual implementation and coding step by step. A few items were then implemented manually, and AI was used to speed up the remaining work.
         

## <u>1.4 Inserting Reference (Lookup) Data</u>

*At this stage, we will import the **"fixed data" (seed data)** required for the system's basic operation.*

- Basic role and selection status data was added to the Roller and SecimDurumlari tables in SQL.
    
    
- An enum folder was created in Visual Studio, and the RolTipi.cs and SecimDurumu.cs classes were created and populated.
    - The first admin password was set: **`*`**
    - C# hash generator code was written in the Sifreleyici class. Code details and notes are in the training archive:
    [C# Hash Generator Code:](https://app.notion.com/p/C-Hash-retici-Kodu-3bc09e768c5a80b195e0f43c9ad080c7?pvs=21)
        - `Adm......3*` — SHA-256 hash output:
        
        ```sql
        240be518fabd272............
        ```
        
- We added the first root admin account through SSMS.
    - To log in for the first time and initiate administrative operations, we inserted the initial founding admin user directly into the database with a securely hashed password.
    - Admin details:
        - **Email:** `adm**********r`
        - **Raw Password:** `Ad***********`
        - **Password Hash:** `240******4c720a9`
        - **Password Salt:** `******`
        - **Role:** `1 (Admin)`
        - **Full Name:** Sistem Yoneticisi

## <u>1.5 Diagram and Verification</u>

- The FK configuration had already been completed. We simply created a new diagram in SSMS. All tables were added to the diagram:


- The FKs were tested by inserting 3–5 sample records; deliberately invalid records were attempted, and the database was confirmed to reject them. The diagram was saved as OBSdiagram.

## <u>1.6 Generating the Entity Framework Model</u>

- Visual Studio was connected to the database. The steps are the same as in the pre-project training:

- MTFS was installed as an alternative to GitHub, and the repository was connected:

- The required installations (Entity Framework) were completed and errors resolved.
- The connection was verified end to end by reading data from a table with a simple test action and displaying it on screen.

<aside>
🏁

**DoD PHASE 1:** All tables, FK/UNIQUE/CHECK constraints and indexes were created; EDMX was generated; data was read from the application; a diagram screenshot was taken; the `.bak` backup and script were committed.

</aside>

# FC 2 — Project Skeleton, Layers and Layout

## <u>2.1 Establishing the Folder Structure and Helper Classes</u>

- To keep the growing project organized and prevent spaghetti code, we prepared the **layered architecture folders** in the Visual Studio project tree. Folder structure:
    
    ```csharp
    OBSbbs (Project Root Directory)
    ├── Business/            --> All business rules and service classes (e.g., DersSecimService, KullaniciService)
    ├── Helpers/             --> Utility classes (SessionHelper, SifreHelper, LogHelper)
    ├── Models/
    │   ├── Entity/          --> (Already created) .edmx and database classes
    │   ├── ViewModels/      --> Page-specific model classes (GirisViewModel, DersSecimViewModel)
    │   └── Enums/           --> Fixed enum definitions (RolTipi, SecimDurumu, HaftaninGunu)
    ├── Filters/             --> Authorization and role validation filters (AuthFilter, RolFilter)
    └── App_Data/
        └── Logs/            --> Location for daily (.log) files generated by log4net
    ```
    
- We added the SonucModel.cs class under the ViewModels folder.

<aside>
📢

> **UPDATE: From now on, for parts you code or implement using existing knowledge rather than newly learned material, cite that prior knowledge below the code.**
> 
</aside>

![*We created several functions using the class data structures and encapsulation you already knew from C# lessons. Think of them as a precaution to help us recover if errors arise or the project becomes spaghetti code as it grows.*](image%205.png)

*We created several functions using the class data structures and encapsulation you already knew from C# lessons. Think of them as a precaution to help us recover if errors arise or the project becomes spaghetti code as it grows.*

- SessionHelper.cs was written in the helper folder. Previous topics were reviewed and referenced, new concepts were recorded in the training archive, and the code was completed by adding new concepts despite already knowing most of the material. Think of this class as a safeguard to prevent the system from crashing when fields that should not be empty are missing.
 [We needed to use new ASP.NET concepts in the SessionHelper if blocks. Details:](https://app.notion.com/p/SessionHelpers-if-bloklar-nda-yeni-ASP-net-kavramlar-kullanmam-z-gerekti-Detaylar-3bf09e768c5a80658567f93ff8553d8c?pvs=21)  *NEW*
[Classes – Objects 2](https://app.notion.com/p/S-n-flar-Nesneler-2-30e09e768c5a808abb87c0e83370169f?pvs=21) *REF*
    
        
- We added the SifreHelpers.cs class to the Helpers folder. Main purpose:
To provide **complete protection against database leaks** by not storing user passwords in plain text in the database. Learning outcomes and references were added to the training archive.
    
        
- We also added the LogHelper.cs class to the Helpers folder. Main purpose:
To **manage all error and operation logs in the system from a single central point**.
   
        
    - The log4net package was installed via NuGet so the library could work. Detailed notes on all code fragments were added to the training archive.

## <u>2.2 Minimum log4net Setup</u>

- A *configSections* declaration and a basic *RollingFileAppender* were configured in *web.config*.
    - Purpose: Add the required XML settings to the main project configuration file so log4net can automatically write log records as text files (`.log` or `.txt`) under `App_Data/Logs/`.
    CONTENT:
    - We added the `<configSections>` declaration in `Web.config`.
        
            
    - We added the `<log4net>` configuration block to the same file.
        
            
- The log4net configuration was loaded in `Application_Start` in `Global.asax`.
    
        
- A single-line test log was written to verify that the file was created.

## <u>2.3 Interface Infrastructure</u>

- The presence of Bootstrap and jQuery was confirmed, and `BundleConfig` was updated.
- The layout file was updated. You can access the code details below:
[UPDATED CODE](https://app.notion.com/p/DUZENLENMIS-KOD-3bf09e768c5a80459dc5d5f18605cce7?pvs=21)
Temp view:
    
    
- _NavbarPartial.cshtml was created under Shared; the navbar was made **dynamic by role**.
    - The RNGCryptoServiceProvider class was used as-is, since studying it at that point was not an efficient use of time. You can review its details in the training archive when needed.
- `_MesajPartial.cshtml` was created to display success/error/warning notifications from TempData as Bootstrap alerts. Its purpose and code are in the training archive.
- `_OnayModal.cshtml` was created: a shared Bootstrap modal for deletion/approval operations. Code and details are in the training archive.
- The basic institutional look was established in `site.css`: color palette, card structure and table styles. We aimed for a **simple and consistent** appearance.

## <u>2.4 Routing and Error Pages</u>

- The default route in `RouteConfig` was set to `Hesap/Giris`.
- `customErrors` was enabled in `web.config`; custom pages were defined for 404 and 500 errors.
- `HataController` and `SayfaBulunamadi.cshtml`, `SunucuHatasi.cshtml`, `YetkisizErisim.cshtml` under `Views/Hata/` were created.
    
    Since these were view changes, they were not examined line by line or word by word; the necessary details can still be found in the training archive.
    

## <u>2.5 Shared Constants and Enums</u>

- The `Ortak` folder was created.
- Sabitler.cs was added under Ortak. The constants were populated:
[CODE](https://app.notion.com/p/KOD-3bf09e768c5a80808306cdd4d898c4d5?pvs=21)
- The enum.cs class was added to the Ortak folder.
[CODE](https://app.notion.com/p/KOD-3bf09e768c5a80f5b6f0cfd6d8f368b9?pvs=21)

<aside>
🏁

The layout works responsively; the role-dependent navbar skeleton is ready; `SonucModel`, `SessionHelper`, `SifreHelper`, `LogHelper` were written; the log file is being created; custom error pages are active.

</aside>

# FC 3 — Authentication, Session and Authorization

## <u>3.1 Login Screen</u>

- `GirisViewModel` was written: Eposta (Required + EmailAddress), Parola (Required + DataType.Password), BeniHatirla (bool).
- `Views/Hesap/Giris.cshtml` was created: centered Bootstrap card, institutional logo/title and validation summary. The basic login view was completed.
    - Visually, I used several universities as references and added my own interpretation. The source code was obtained externally.
- HesapController.cs was created under the Controllers folder and coded using previously learned structures.
- We implemented the project's most critical security barrier (authentication and brute-force protection).
Steps for the `HesapController.Giris` **POST** action:
    - We updated HesapController.cs. Details are in the training archive.
    - We added the `IslemYaz` method to `LogHelper.cs`.
    - The necessary adjustments were made.
- An **anti-forgery token** was added to the form and validated in the action.

## <u>3.2 Logout</u>

- `HesapController.Cikis` action: `Session.Clear()` → `Session.Abandon()` → `FormsAuthentication.SignOut()` → expire the auth cookie to remove it from the browser.
    - This was implemented by adding a logout code block to Controllers/HesapController.cs.
- The logout event was logged. Login was tested, and it was confirmed that logging out redirects to the login screen.
- Browser caching was disabled on panel pages (`OutputCache` no-store) → the definitive solution to the back-button trap.
    - We added `NoCacheAttribute.cs` to the `Filters` folder. Code is in the training archive.

## <u>3.3 Session Continuity</u>

- If “Remember me” is selected, a persistent cookie is issued; otherwise, a session cookie is issued. For this:
    - Forms Authentication was configured in `Web.config`.
    - Secure auth ticket generation was implemented in `HesapController.cs`.
- **Session reconstruction mechanism:** If the cookie is valid but Session is empty (app pool restart), `BaseController` repopulates Session from the database using the user ID in the cookie. This is the most robust solution to the requirement.
    - We added `BaseController.cs` to the `Controllers` folder.

## <u>3.4 Authorization Barrier</u>

- **`BaseController`** was written (updated from scratch);
    - All panel controllers inherit from it. AJAX logic and steps are explained in detail in the training archive.
- **`RolYetkiAttribute`** (a custom derivative of `AuthorizeAttribute`) was written and used as `[RolYetki(RolTipi.Admin, RolTipi.Ogretmen)]`.
    - Filters/RolYetkiAttribute.cs was created.
    - The `YetkisizErisim` action had already been added to `HataController.cs` for this step.
- A **class (controller)-level protection** strategy was implemented:
    - The **Authorization and Protection Map** was added to the training archive as a table.
    - No panel action should remain unprotected. This will be handled when the relevant controllers are added later.
- **IDOR (Insecure Direct Object Reference) protection** was added.
    - We added a custom exception under `Ortak` to be thrown upon unauthorized data access (GuvenlikException.cs).
    - The relevant checks will be integrated into the services we write in subsequent phases when needed.

## <u>3.5 Verification and Testing</u>

- A routing error occurred. After considerable effort, the root cause was identified: the user ID/role mapping in SSMS and Visual Studio was reversed. It was corrected.
- CSRF worked, even if accidentally 😃
    - To prevent the [ASP.NET](http://asp.net/) AntiForgery mechanism from failing in such conflicts because it is tightly bound to user email/username fields by default, we added AntiForgery identity configuration to `Global.asax.cs`.
- As a result of testing, we decided to remove Advisor as a separate user role.
- Unauthorized login could not yet be tested because role-specific controllers were not available, but brute-force protection was tested with 5 incorrect password attempts; the 15-minute lockout works.
- Other tests will be performed when appropriate. A commit was made. Notion was backed up.
- The university name was changed and adjustments were made.
- The login screen was redesigned.

## *OPUS CHAT CHECKPOINT 1: Fixes & Precautions F4.2+*

This includes verification of changes made through Phase 4.3, corrections and precautions for future phases. The aim is to avoid building on errors, prevent the project from turning into spaghetti code and minimize the margin of error.

[OPUS Checkpoint 1 (F4.2+)](https://app.notion.com/p/OPUS-Checkpint-1-F4-2-3c109e768c5a80f4ab5acb4640d0aca4?pvs=21)

- Folder cleanup (preventing spaghetti code)
    - The project had both `Business` and `Services` folders: the `Business` folder was deleted entirely. (We write everything in `Services`.)
    - Enums existed in both `Models/Enums/` and `Ortak/`: the `Models/Enums` folder was deleted.
    - The `Controllers/db` folder was unnecessary and was deleted. It should contain only .cs files.
    - The `Views/Base` folder: `BaseController` is an abstract (base) class and has no view of its own. It was deleted.
    - The `Views/Controllers` folder: this view location does not exist in the MVC template. It was deleted.
- The date format was corrected.
    - A small update was made to `web.config` in the project root (not the one in Views!).
- SifreHelper updated: password security fixed.
    - The `Hashle` method in `Helpers/SifreHelper.cs` was updated.
- Missing database relationships were established.
- All precautions and their summary were transferred to the training archive. The AI was provided with context. You can check them.
- After completing the fixes, the system was tested quickly before continuing the phase.
    - Passwords changed after the fix. We temporarily reset the passwords to  .

# FC 4 — Admin Panel and Management Modules (CRUD)

## <u>4.0 Shared CRUD Template and Implementation</u>

- Models/ViewModels/BolumViewModel.cs was created.
*To obtain a data carrier, break up the view and make it easier to control.*
- The Services folder was created in the root directory, along with Services/BolumServisi.cs.
*To separate logs and queries from the controller and centralize them independently.*
    - A chain of errors occurred; the necessary adjustments were made and the errors resolved. See the training archive for details and solutions.
        - `SonucModel.cs` was updated.
        - `LogHelper.cs` was updated.
        - Library declarations in `BolumServisi.cs` were updated.
- Controllers/AdminBolumController.cs was added.
*To centralize the CRUD structure in one place (the controller).*
- Views/AdminBolum/Index.cshtml & Views/AdminBolum/Ekle.cshtml & Views/AdminBolum/Duzenle.cshtml were created.
*To display the data flow from the controller and service to the user (UX/front end) and manage operations such as adding and editing.*
    - Created using partials and linked to _Layout.cshtml.
    - Logged in as admin and tested /AdminBolum/Index.
        - Adding a department, the error when adding the same code, editing the added department, and deactivating and reactivating it were tested successfully.

## <u>4.1 Admin Dashboard</u>

- We created Models/ViewModels/AdminDashboardViewModel.cs & Services/AdminServisi.cs & Controllers/AdminController.cs & Views/Admin/Index.cshtml.
*To show the admin the current system status, courses awaiting approval and active term status — FRONT END + BACK END.*
    - Some errors were resolved.
    - Tested:
        - Confirmed that card counters (students, instructors, courses) on /Admin/Index were correct and the top banner rendered according to term status.

## <u>**4.2 Department Management**</u>

- While setting up the **4.0 Shared CRUD Template**, we had already implemented and tested **Department Management (`BolumViewModel`, `BolumServisi`, `AdminBolumController` and `Views/AdminBolum/`)** end to end as the pilot module. 4.2 Department Management is therefore 100% complete!

## <u>4.3 Academic Term Management</u>

- Models/ViewModels/DonemViewModel.cs was created.
*All term module fields, including term and selection dates, were collected in one model; date inconsistencies were also guarded against on the server side.*
- Services/DonemServisi.cs was created.
*To deactivate the previously active term when another term is activated (ensuring that only one term is active in the academic calendar at a time).*
    - Errors in the file were resolved.
- Controllers/AdminDonemController.cs & Views/AdminDonem/Index.cshtml & Views/AdminDonem/Ekle.cshtml & Views/AdminDonem/Duzenle.cshtml were created.
*We put the dynamic badge logic written in DonemViewModel into use.*
- Live testing was performed.
    - The error displayed for inconsistent term start/end dates was verified.
    - An incorrect calculation and warning in the course selection date range were fixed.
    - An error was displayed even when dates were valid; fixed.
    - The added term was activated and deactivated without issue.
    - A code error occurred when adding a second term; fixed.
    - With one term active and another inactive, activating the latter automatically deactivated the former.

## <u>4.4 Instructor / Advisor Management</u>

- Models/ViewModels/OgretmenViewModel.cs was added.
*To combine fields from both the Kullanicilar and Ogretmenler tables into a single ViewModel for instructor creation and editing screens.*
- Services/OgretmenServisi.cs was created.
*To ensure that both identity/login data and academic profile data are written to the database simultaneously and atomically when an instructor is added.*
- Controllers/AdminOgretmenController.cs & Views/AdminOgretmen/Duzenle.cshtml were created.
*Make the password field optional on the instructor edit form; when the administrator leaves it blank, preserve the existing `ParolaHash` and `ParolaSalt` values in the database.*
- Views/AdminOgretmen/Index.cshtml & Views/AdminOgretmen/Ekle.cshtml were created.
*Connect action buttons, active advisee/course counters and listing screens (`Index.cshtml` and `Ekle.cshtml`) to the system.*
- Views/AdminOgretmen/Detay.cshtml was created.
*To view an instructor's academic responsibilities in one place, listing their advisees and courses.*
- Live testing was performed.
    - Adding a new instructor from /AdminOgretmen/Index in the admin panel produced an error; fixed.
        - The IDs in the instructor and user tables were set to identity 1 in SSMS.
        - The add method in Services/OgretmenServisi.cs was updated.
    - Editing the added instructor's name while leaving the password blank updated successfully.
    - The detail screen works.
    - The added instructor can be deactivated, but there was no activation button when inactive:
        - `OgretmenServisi.cs` & `AdminOgretmenController.cs` & `Views/AdminOgretmen/Index.cshtml` were updated. Fixed.

## <u>4.5 Student Management</u>

- Models/ViewModels/OgrenciViewModel.cs was created.
*To combine the student's system login details and academic identity details under one ViewModel.*
- Services/OgrenciServisi.cs was created.
*To manage student creation and editing safely across the `Kullanicilar` (identity) and `Ogrenciler` (academic) tables using a **transaction** (all or nothing).*
- Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml were created.
*Prevent assigning an instructor from another department as the student's advisor directly in the UI layer to ensure academic data integrity; accelerate the admin panel through optimization and enable the dropdown.*
- Controllers/AdminOgrenciController.cs was updated & Views/AdminOgrenci/Index.cshtml was created.
Deactivation was used as a precaution against deleting historical data or accidentally deleting students.
- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs were updated && Views/AdminOgrenci/Detay.cshtml was created.
*The student's detail screen was consolidated; the student can select courses only in the active term.*
- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Index.cshtml were updated.
*Filtering was added to the listing infrastructure to make records easier to find. A search function was added.*
- Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Index.cshtml were updated.
*To optimize records crowded onto a single page, lists of 20 and additional pages were introduced.*
- LIVE TEST
    - The student creation panel at /AdminOgrenci/Ekle was verified.
        - The advisor instructor field was locked in all scenarios — fixed.
        - The email suffix @..edu.tr was embedded in the textbox. The subsequent database error was fixed.
        - Attempted to add a student with an existing number or email; it produces an error as expected.
            - A duplicate number produced the appropriate error, but a duplicate email caused a database error; fixed.
        - Checked the detail panel; no issue observed.
        - Student deactivation/reactivation was tested without issue.
        - The page size was temporarily reduced from 20 to 2 for testing. It was also made visible even when there are fewer than 20 records.
        - Confirmed that additions were recorded in the logs.
- A missing phase item was identified: Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs were updated, and Views/AdminOgrenci/Duzenle.cshtml was created.
*We created the student editing panel.*

## <u>4.6 Course Management</u>

- Models/ViewModels/DersViewModel.cs was created.
*Build the `ViewModel` skeleton that allows the course entity to communicate safely with the UI and business layer.*
- Ortak/Enums.cs & Models/ViewModels/DersViewModel.cs were updated; Models/ViewModels/DersSaatiViewModel.cs & Services/DersServisi.cs were added; the conflict validation algorithm was checked.
*Prevents a course's own times from overlapping, the same instructor being assigned to two different courses at the same time (BR-12), and the same classroom being used by two different courses simultaneously.*
    - The types of Kredi, Kontenjan and DoluKontenjan in `Models/ViewModels/DersViewModel.cs` were changed to **`int`**.
- Controllers/AdminDersController.cs & Views/AdminDers/Index.cshtml & Views/AdminDers/Ekle.cshtml & Views/AdminDers/Duzenle.cshtml were created, and Views/Shared/_NavbarPartial.cshtml was updated.
*Allow the administrator to see at a glance which courses are full or have available capacity, and complete the UI (Controller, Index, Ekle, Duzenle) of the 4.6 Course Management module.*
- LIVE TEST
    - Adding course times on the same day at the same time produces the expected conflict error.
    - Since students could not yet select courses, we filled a test course to capacity in SSMS and attempted to reduce its capacity below occupancy through editing. The expected error occurred.
    - For testing, we added approved students to the course in SSMS and tried to deactivate it; it produced the correct error.
    - The occupancy indicator bar was fixed.

## *OPUS CHAT CHECKPOINT 2: Review & Full-Check Scenario and Precautions F5*

- The database was updated through SSMS.
*By adding all missing columns needed for Phases 5 and 6 (KapatildiMi, BirakmaTarihi, RowVersion, etc.) to the database in one pass and updating the model, we avoided repeatedly refreshing EDMX and losing build cycles in later phases.*
    - EDMX synchronization was performed in Visual Studio.
- The SecimDurumu enum block in Ortak/Enums.cs & Services/AdminServisi.cs & Services/DersServisi.cs & Services/OgrenciServisi.cs were updated && Ortak/EnumUzantilari.cs was created.
*By adding a unique index filtered on AktifMi = 1 to DersSecimleri, we prevented students from registering for the same course twice (BR-04) directly at the database layer during concurrent requests or rapid double-clicks. & By aligning enum definitions with actual database IDs (1=Bekliyor, 2=Onaylandi, 3=Reddedildi), we prevented silent inaccuracies in credit calculations, approval status and dashboard counters in Phases 5 and 6.*
- Critical security vulnerability removed (HesapController.SifreSifirla).
*By removing the unauthorized backdoor that reset every user password in the system to  with a single GET URL request, we eliminated the risk of complete system takeover.*
- Ortak/OBSbbsRetryStrategy.cs & Ortak/OBSbbsDbConfiguration.cs & Helpers/IslemCalistirici.cs were created.
*We worked around Entity Framework 6's default lack of support for combining transactions and retry strategies, allowing an operation to be automatically retried from the beginning three times during SQL Server deadlocks at peak course selection times.*
- Helpers/SessionHelper.cs & Ortak/Sabitler.cs & Controllers/HesapController.cs & Controllers/BaseController.cs & Views/Shared/_NavbarPartial.cshtml were updated.
*By connecting session-reading logic to the RolTipi enum and integrating it into login and cookie recovery, we ensured that menus would render fully and correctly when the student panel became available in Phase 5.*
- Ortak/Enums.cs was updated & Helpers/DenetimHelper.cs was created.
*We created a central method for all audit-trail calls to be written during Phases 5 and 6, so database logging could be activated in one place in Phase 8 without revisiting all services.*

# FC 5 — Student Panel and Business Rules Engine.

## <u>5.1 Student Dashboard</u>

- Models/ViewModels/OgrenciDashboardViewModel.cs & Controllers/OgrenciController.cs & Views/Ogrenci/Index.cshtml were created && Services/OgrenciServisi.cs was updated.
*Display a new controller and view (interface) dedicated to the student role.*
- LIVE TEST
    - Logged in using a registered student's details. No issue observed on the Index page.
    - I set the course selection date range to include today in the admin panel; the remaining time until the end of course selection appeared on the student index.
    - When active selection was paused in the admin panel, the student index displayed a temporary suspension message as expected.
    - When the active term was deactivated from the admin panel, the student index showed the expected red warning that no term was active.
    - Since the student course selection index was not yet ready, temporary test courses were added in SSMS and bar colors, etc. were tested.
    - When the student's advisor was set to null in SSMS, the student index displayed “No advisor assigned” rather than an error.
    - Attempting to access the admin panel by URL while in the student panel returned 403 unauthorized access, as expected.

## <u>5.2 Business Rules Engine</u>

- Helpers/SaatCakismaHelper.cs & Services/DersSecimServisi.cs were created. (5.2.2–5.2.3)
*Prepare the pure mathematical and database query tools used for credit limit and timetable conflict checks in isolation beforehand.*
- Services/DersSecimServisi.cs was updated. (5.2.1)
*Integrate the business rule chain (BR-01 through BR-08) and the atomic database write logic that prevents capacity overflow during concurrent requests.*

## <u>5.3 Course Selection Screen</u>

- Models/ViewModels/DersSecimViewModel.cs was created & Services/DersSecimServisi.cs was updated (5.3.1–5.3.3).
 *Carry data for the “Available Courses” table shown to students and present the business rules (filters 5.3.1, 5.3.2, 5.3.3) ready for the UI.*
    - A build error occurred and was corrected in four places.
- Controllers/OgrenciDersController.cs & Views/OgrenciDers/Sec.cshtml were created (5.3.4–5.3).
*Create a screen where students can see active-term courses, select them in accordance with the rules and submit them to the server (Bulk Save), along with the controller receiving this data.*
- LIVE TEST
    - Test courses and their times were added through SSMS; the Used Credits counter and course times were verified on the course selection screen.
    - Selecting more than 30 credits produces a warning as expected.
    - Selecting a course and clicking Add produced a warning that courses could only be added on one's own behalf; fixed.
        - DersSecimServisi.cs was updated.
    - Several courses with overlapping times were added via SQL and tested. The correct warning appeared, but only the first course was added. What was the goal here?
        - To improve user experience and prevent capacity loss, we implemented the 5.3.6.3 Partial Success model. This was for speed within the limited time.
    - Full courses and already selected courses correctly appear unavailable for selection.
    - When term course selection was paused from the admin panel, the student panel displayed the pause message as expected.

## <u>5.4 Selected Courses Screen</u>

- Models/ViewModels/SecilenDerslerViewModel.cs was created & Services/DersSecimServisi.cs was updated. Minor DB–VS fixes were made. (back end)
*List the student's active-term selected courses with current status badges and advisor rejection reasons; allow cancellation of courses with “Pending” status using a confirmation modal while the selection window is open.*
- Controllers/OgrenciDersController.cs was updated & Views/OgrenciDers/Secilenler.cshtml was created. (front end)
- 5.4.6–5.4.7 were deferred to UX Phase 11.
- LIVE TEST
    - The selected courses screen displayed the pending status; no issue observed.
    - The withdrawal option and double-click prevention work: after one click, “Processing” is displayed until the operation finishes.
    - Confirmed that withdrawn courses were subtracted from the credit and course counts on the student index.
    - After pausing course selection in the admin panel, the appropriate warning appeared in the student's selected courses section.

## <u>5.5 Student Module Verification</u>

- LIVE TEST
    - Selected courses totaling exactly 30 credits and confirmed that no further courses could be selected at the limit (boundary test).
    - Confirmed that adjacent course times could be selected without issue (Wednesday 09:00–11:50 and Wednesday 11:50–14:50 could both be selected and saved).
    - One place was opened in a full course in SSMS and verified as selectable.
    - The two-tab test was successful. Two tabs of the same course selection screen were opened; courses filling the credit limit were added in one, then the other tab was immediately used without refreshing to select a course whose credits would otherwise have been accepted. The expected credit-limit error occurred.
- Bootstrap was downgraded.
*The rejection reason modal (BR-15) in Phase 6.3.5.1 is incompatible with BS5; for maximum stability.*

## *OPUS CHAT CHECKPOINT 3: Fixes & Optimization*

- An unnecessary code block was removed from Ortak/Enums.cs.
- Ortak/EnumUzantilari.cs was updated.
- Filters/RolYetkiAttribute.cs was updated.
- Controllers/OgrenciDersController.cs was updated.
- Views/OgrenciDers/Secilenler.cshtml was updated.
- Small changes and optimizations were made in SSMS.
- A small change was made to one EDMX table in Visual Studio.
- Services/DersSecimServisi.cs was revised.

# FC 6 — Advisor Panel and Approval Mechanism.

## <u>6.1 Advisor Dashboard / Student List</u>

- Services/OgretmenServisi.cs was updated && ViewModels/OgretmenDashboardViewModel.cs & Models/ViewModels/OgretmenDashboardViewModel.cs were created. (Back end)
*An instructor both teaches and advises; I separated these two responsibilities on screen.*
- Controllers/OgretmenController.cs & Views/Ogretmen/Index.cshtml were created.
- LIVE TEST
    - Tried to access the instructor index by URL from the student panel; the expected unauthorized access error occurred.
    - Accessed the advisor panel and performed the necessary checks.
        - New advisors were created in SSMS and existing ones updated.
    - Confirmed that the advisor screen, unlike the ordinary instructor screen, has a **“Your Two Different Roles in the System”** section and link.
    - Verified the table of students whose courses were awaiting approval or selected.
        - Search and filtering were fixed.

## <u>6.2 Advisee List</u>

- Models/ViewModels/DanisanOgrenciViewModel.cs & Views/Ogretmen/Danisanlarim.cshtml were created && Services/OgretmenServisi.cs & Controllers/OgretmenController.cs were updated.
*Create a screen listing only the students under the advisor's responsibility, summarizing each student's active-term course status and directing the advisor to the “Approval Panel” where actions are performed.*
- Short LIVE TEST
    - The advisee list panel appears to work correctly after the changes.

## <u>6.3 Approval Panel</u>

- Models/ViewModels/OnayPaneliViewModel.cs & Services/OnayServisi.cs were created (back end).
*Establish approval infrastructure and a UI in which an advisor (or authorized admin) can view a responsible student's active-term selections with identity and credit details, and manage individual approvals, reasoned rejections and bulk approvals.*
- Controllers/OgretmenController.cs was updated & Views/Ogretmen/OnayPaneli.cshtml was created (front end).
- Views/Ogretmen/OnayPaneli.cshtml & Controllers/AdminOgrenciController.cs were updated.
- LIVE TEST
    - From an advisor account, navigating by URL to the approval screen for a student who was not our advisee (/Ogretmen/OnayPaneli?ogrenciId=X) produced the expected warning.
    - Approval operations were tested on the advisor's course approval panel for the student; no issue observed.
        - Test data (courses and students awaiting approval) was added.
    - Rejecting a student's pending course was tested successfully.
        - The minimum rejection reason length of 10 characters works.
        - Upon rejection, the student's credits decreased and the course's occupied capacity decreased by 1.
    - Bulk approval was tested and works.
    

# FC 7 — jQuery / AJAX Integration

## <u>7.1 Shared AJAX Infrastructure</u>

- Filters/AjaxValidateAntiForgeryTokenAttribute.cs & Scripts/site.js were created && Views/Shared/_Layout.cshtml was updated.
*To speed up data exchange without reloading the page, we established a secure JavaScript/AJAX infrastructure that centrally prevents CSRF vulnerabilities, expired-session errors and repeated clicks.*
- LIVE TEST
    - Entering specific code in the console on any page returned the expected message.
        - **Purpose:** When `App.ajaxGonder` sends data to the server through AJAX (for example, selecting or approving a course), the server looks for a security key (`__RequestVerificationToken`) to verify that the request comes from a legitimate user. We tested this.
    - Notifications were tested via the console; notification boxes work.
    - A request was sent via the console and verified.
        - **JavaScript engine recognized:** We confirmed that `site.js` loaded without error and the browser successfully recognized the `App.ajaxGonder` function.
        - **Communication without page reload:** We observed that the browser could reach the server (`/Home/Index`) in the background and receive a response without refreshing the page.
        - **Security token added automatically:** We confirmed that the CSRF token tested earlier was automatically added to the request header and the server accepted the request without rejection.
        - **Callback worked:** We confirmed that the response returned by the server was successfully captured and processed in JavaScript (the data cycle was completed).

## <u>7.2 Upgrading the Course Selection Screen to AJAX</u>

- Controllers/OgrenciDersController.cs & Views/OgrenciDers/Sec.cshtml were updated.
*Turn the main course selection screen into a no-page-refresh (SPA) structure, manage “Select” and “Bulk Select” in the background, and update course capacity live through polling every 25 seconds.*
- LIVE TEST
    - Student course status data was temporarily changed via SQL in SSMS for testing.
    - Selecting a course did not refresh the page; the operation took place on the same screen and the expected results were obtained.
    - A conflicting course was selected, and the expected current warnings appeared.
    - Three courses were selected in bulk: two valid and one conflicting. As expected, the valid ones were added and the conflicting last course was not.
    - A course's occupied capacity was temporarily increased via SQL in SSMS. Its occupancy on the selection screen changed automatically within 10 seconds without any page reload.

## <u>7.3 Upgrading the Approval Panel to AJAX</u>

- Controllers/OgretmenController.cs & Controllers/OgretmenController.cs & Views/Ogretmen/OnayPaneli.cshtml were updated.
*Move individual approval, reasoned rejection and bulk approval operations in the advisor (and admin) panel to a modern structure that works without page reloads (SPA) and updates the DOM immediately.*
- LIVE TEST
    - When an advisor approved a student's pending course, it was approved without a page reload as expected.
    - When rejected, the pending course's rejection reason appeared below and data updated without refreshing the page.
    - The optimized Approve All Pending function was tested without issue.

## <u>7.4 Supporting AJAX Improvements</u>

- Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml & Views/AdminOgrenci/Index.cshtml were updated.
*Check student number availability immediately before submitting the student creation form in the admin panel, and allow one-click student deletion/deactivation from the list without reloading.*
- LIVE TEST
    - Tested that entering an existing student number on the admin creation screen immediately displays a warning without submitting a POST. Number availability is also shown.
        - The “Select a department first” message appeared even when a department was selected; fixed.
        - The warning system without a POST was not working; fixed.
    - Confirmed that deactivating a student from the admin panel took place without page reload and was reflected in the database.

### <u>ADDITION</u>

- Selecting one course and using bulk approval produced an error; fixed.

## UX PHASE — CHECK-UP FIX

- The front end was updated end to end in five packages.
    - **PACKAGE 1**
        
        1. Content\Site.css 2. Scripts\site.js 3. Views\Shared_Layout.cshtml 4. Views\Shared_NavbarPartial.cshtml 5. Views\Shared_MesajPartial.cshtml 6. Views\Shared_OnayModal.cshtml
        
    - **PACKAGE 2**
        
        7. Views\Hesap\Giris.cshtml 8. Views\Home\Index.cshtml 9. Views\Home\About.cshtml 10. Views\Home\Contact.cshtml 11. Views\Hata\YetkisizErisim.cshtml 12. Views\Hata\SayfaBulunamadi.cshtml 13. Views\Hata\SunucuHatasi.cshtml
        
    - **PACKAGE 3**
        
        14. Views\Ogrenci\Index.cshtml 15. Views\OgrenciDers\Sec.cshtml 16. Views\OgrenciDers\Secilenler.cshtml
        
    - **PACKAGE 4**
        
        17. Views\Ogretmen\Index.cshtml 18. Views\Ogretmen\Danisanlarim.cshtml 19. Views\Ogretmen\OnayPaneli.cshtml
        
    - **PACKAGE 5**
        
        20. Views\Admin\Index.cshtml 21. Views\AdminDonem\Index.cshtml 22. Views\AdminDonem\Ekle.cshtml 23. Views\AdminDonem\Duzenle.cshtml 24. Views\AdminBolum\Index.cshtml 25. Views\AdminBolum\Ekle.cshtml 26. Views\AdminBolum\Duzenle.cshtml 27. Views\AdminOgretmen\Index.cshtml 28. Views\AdminOgretmen\Ekle.cshtml 29. Views\AdminOgretmen\Duzenle.cshtml 30. Views\AdminOgretmen\Detay.cshtml 31. Views\AdminOgrenci\Index.cshtml 32. Views\AdminOgrenci\Ekle.cshtml 33. Views\AdminOgrenci\Duzenle.cshtml 34. Views\AdminOgrenci\Detay.cshtml 35. Views\AdminDers\Index.cshtml 36. Views\AdminDers\Ekle.cshtml 37. Views\AdminDers\Duzenle.cshtml 38. Views\Ogretmen\OnayPaneli.cshtml *(Package 5 correction — same file as #19, overwritten again)*
        
- FIX - UPDATE
    - A separate dropdown item for admin on the login screen was removed.
        - Views/Hesap/Giris.cshtml was revised.
    - Adding a new student in the admin panel with blank or invalid input threw an error; fixed.
        - Views/AdminOgrenci/Ekle.cshtml & Controllers/AdminOgrenciController.cs were revised.
    - Numerous serious visual issues in the admin student creation area were fixed.
        - Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml were revised.
    - Numerous serious visual issues in the admin instructor creation area were fixed.
        - Models/ViewModels/OgretmenViewModel.cs & Services/OgretmenServisi.cs & Views/AdminOgretmen/Ekle.cshtml were revised.
    - All filtering systems in the admin panel were improved.
    - AJAX was applied to all admin panel filtering systems.
    - Back-end errors in the admin panel filtering systems were resolved.
    - The left menu was made collapsible (toggle) and improved.
    - In admin term creation/editing, course selection dates were set to precede the term start date; fixed.
    - Global color adjustments and simplifications were made.
    - Logo and sidebar were revised.
    - The pending/approved credit calculation error on the advisor approval screen was fixed.
    - The two-role panel that also appeared for non-advising instructors was removed. It now appears only for instructors with advisees.
    - Minor UX adjustments were made; detailed ones were deferred to the end.

# FC 8 — log4net and Global Error Handling

## <u>8.1 Completing the log4net Configuration</u>

- The log table was prepared via SQL in SSMS & log4net.config was created in the root && Properties/AssemblyInfo.cs & Helpers/LogHelper.cs were updated (temporary changes to controllers, etc. were reverted at the end of the step).
*Establish professional, dual-channel logging infrastructure that simultaneously records critical system errors and information in the database (table) and on the server disk (file).*
- LIVE TEST
    - A TEMPORARY log method was created in Controllers/HomeController.cs and triggered using /Home/LogTest; logging succeeded.

## <u>8.2 Global Error-Catching Chain</u>

- Filters/HataYakalaAttribute.cs was created && Global.asax.cs & App_Start/FilterConfig.cs & web.config were revised.
*Ensure that no system error is presented to the user as a “Yellow Screen of Death (YSOD)” or a complex stack trace.*
- LIVE TEST
    - A temporary test method in a controller was triggered; the system error was confirmed to be displayed in a UX-compatible form and recorded in the logs.
    - The same error was tested by triggering it from the console on an arbitrary screen using a small code snippet.
    - The 404 error and its log were tested by navigating to a random URL.

## <u>8.3 Operation / Audit Log</u>

- The IslemLoglari table was created in SSMS & Services/AiLogDispatcher.cs was created & Helpers/DenetimHelper.cs was updated.
*Record critical user actions and domain events (login, course selection, approval/rejection, unauthorized access attempts) as meaningful structured payloads in the database and an in-memory buffer.*
- New values were added to IslemLoglari through SSMS & Helpers/DenetimHelper.cs was updated &
- LIVE TEST
    - (FIX) HesapController.cs & enums.cs were updated.
    - The updated SQL table values were tested when an incorrect password was attempted.

## <u>8.4 Updated Architecture: Hidden Developer Sandbox & AI Console</u>

- Controllers/DevSandboxController & Views/DevSandbox/Index.cshtml were created.
*Surprise reader role.*
- LIVE TEST
    - Navigated to the URL; both files work in their basic form.

# FC 9 — Concurrency, Transactions and Security Hardening

## <u>9.1–9.2 Implementing the Race Condition Problem</u>

- Services/DersSecimServisi.cs was updated.
*Identify the capacity-overflow vulnerability (race condition) that may occur when two different students attempt to select a course with only one place remaining within milliseconds of each other, and establish the architectural solution plan.*
- LIVE TEST: 9.3

## <u>9.3 Verification (Producing Evidence)</u>

- LIVE TEST
    - The course with ID 0 was updated for testing.
    - Two different students were opened in two different browsers.
    - The same course was selected in both within less than one second.
        - Result: the first was added; the second immediately received the expected error (just filled up).
    - An SQL query was executed; occupied capacity increased by 1 as expected. Test successful.

## <u>9.4 General Security Hardening Checklist</u>

- Web.config & Controllers/HesapController.cs were updated.
*Bring HTTP headers, session management (session fixation) and caching mechanisms into line with security standards (OWASP); prevent information about system architecture (stack traces) from leaking by hiding error pages (customErrors).*
- LIVE TEST
    - After logging out, pressing Back returned the user to the panel; fixed, at least on the front end (it may be visible for a split second, but it now redirects to login even if Back is pressed).
        - App_Start/FilterConfig.cs & _Layout.cshtml were updated.
    - HTTP security headers were tested and appeared secure. We verified the invisible security layer transmitted by the server to the browser (HTTP response headers).
        - login → F12 → network + refresh page (F5) → localhost → headers:
            - `X-Frame-Options: SAMEORIGIN` appeared. OK.
            - `X-Content-Type-Options: nosniff` appeared. OK.
            - `X-Powered-By: ASP.NET` was hidden and did not appear. OK.
    - URL test performed without issue.

## <u>9.5 ITEMS DEFERRED TO PHASES 8, 9 AND 11 (UX, SECURITY AND DOCUMENTATION)</u>

- Controllers/HesapController.cs was updated.
*Ensure that the session ID is regenerated with an entirely new ID at the ASP.NET level upon login, instead of simply clearing the session contents.*

## *OPUS CHAT CHECKPOINT 4: Retrospective Check-Up and Scenario Tests.*

## <u>C4.1 Repairing the Audit and Logging Engine</u>

- Controllers/HesapController.cs (x2) & Controllers/BaseController.cs & Helpers/DenetimHelper.cs (x2) & SSMS + .edmx VS & Services/DersSecimServisi.cs were updated.
*Restore logging infrastructure; permanently resolve incorrect redirects, inconsistent RAM/DB records and swallowed security alerts.*
- LIVE TEST
    - Logged in with an incorrect username and password and queried IslemLoglari via SQL. User ID and role ID were null as expected and the description was correct.
    - Logged in with the correct user and queried IslemLoglari via SQL. Role ID and user ID were correct and the description was sufficient.
    - Logged out and queried IslemLoglari via SQL without issue.
    - A student withdrew a course awaiting approval; queried IslemLoglari via SQL without issue.

## <u>C4.2 Security and Session Hardening</u>

- Controllers/DevSandboxController.cs & Controllers/HesapController.cs & Controllers/BaseController.cs were updated && Helpers/GirisHizSiniri.cs was created.
*Protect the system against unauthorized access, session hijacking (session fixation) and brute-force attacks to industry standards; terminate sessions of locked or deactivated accounts immediately.*
- LIVE TEST
    - After the sandbox test, login was not possible until recompilation; fixed (HesapController.cs updated).
    - Checked the [ASP.NET](http://asp.net) ID change on the login screen and after login through console → Applications → Cookies; no issue.
    - Brute-force testing confirmed that the initially configured 15-minute lockout after 5 attempts works, and a log was also recorded.
    - Two browsers were open, one admin and one student. The admin deactivated that student; the student panel had no activity for 60 seconds, and clicking any button redirected to login. IslemLoglari stated “The active session of the deactivated user was terminated.”
    *PURPOSE: Prevent a deactivated student from acting as an active student.*
        - The deactivated student could not log in until reactivated, but the error said incorrect username/password; fixed. A deactivated user now receives a warning that their account has been deactivated.

## <u>C4.3 Business Logic and Data Integrity</u>

- Services/OgrenciServisi.cs & Services/DersServisi.cs & Services/OnayServisi.cs & Services/DonemServisi.cs & Controllers/AdminDonemController.cs & Services/DersSecimServisi.cs were updated.
*Make the business rules at the heart of the system resistant to manipulation and retroactive changes.*
- LIVE TEST
    - **When an active student selected a course, its occupied capacity increased by 1. When the admin deactivated the student who selected it, that place should be released. Occupancy in courses of deactivated students should decrease by the corresponding number of students. Fixed.
        - Controllers/AdminOgrenciController.cs → PasiflestirAjax was updated.
    - When a student selects a course and it remains unapproved, even if there is only one pending and no approved student, attempting to deactivate the course as admin produces a specific warning and prevents deactivation.
    - Confirmed that the department and term of courses with active approved or pending students cannot be changed and that a specific error is displayed.
    - Confirmed that a student withdrawing a pending course does so immediately with no delay; checked the log.

## <u>C4.4 Code Cleanup, Error Handling and UX</u>

- Controllers/HesapController.cs & Services/DonemServisi.cs & Services/BolumServisi.cs & Ortak/EnumUzantilari.cs & Controllers/OgrenciDersController.cs & Global.asax.cs & App_Start/FilterConfig.cs were updated && Controllers/HomeController.cs & Views/Home were deleted.
*Remove hidden errors, dead (unused) code and poor UX from the project to achieve a clean, error-free, enterprise-grade codebase.*
- LIVE TEST
    - Confirmed the error when adding a term with an existing term code in the admin panel.
    - Confirmed that students who selected courses have colors corresponding to their statuses in the instructor panel.
    - Accessing deleted pages by URL returns 404 as expected.

# FC 10 — TEMP Dummy Data Generation

- Test data was carefully cleared through SQL in SSMS. ALL passwords were changed to  (GLOBAL).
- Ten departments and three terms were added through SSMS.
- Fifty instructors were added through SSMS, five per department.
- Five hundred students were added through SSMS in three batches, fifty students per department.
- Two hundred courses were added through SSMS in two batches, averaging 20–25 courses per department.
- Data was adjusted from round numbers to less regular values to make the system appear more natural.
- Data was checked from the panels.
- DATA will be reset at the end of the project and replaced with much better, realistic data through planning.

---

# <u>EXTRA BACKEND PHASE (FXB) {In Priority Order}</u>

### *INDEPENDENT*

- Services/OgrenciServisi.cs & Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml were updated && SQL code run.
*Integrate logic for determining the class advisor (coordinator) by department and year level (years 1, 2, 3, 4) into the service and controller layers without changing the database schema.*
    - LIVE TEST: An SQL query was performed, and the student creation panel showed the admin which year each advisor was responsible for.
- Models/ViewModels/OgrenciViewModel.cs & Controllers/AdminOgrenciController.cs & Views/AdminOgrenci/Ekle.cshtml were updated.
*Rules were introduced for entering student numbers in the student creation area.*
    - LIVE TEST: Verified the panel's correctness and its specific error message.
- 

## FXB 0: **Admin “System Records” (Audit Log) Screen**

- Models/ViewModels/DenetimLogViewModel.cs & Services/DenetimLogServisi.cs & Controllers/AdminLogController.cs & Views/AdminLog/Index.cshtml were created && Views/Shared/_NavbarPartial.cshtml & Yeda/Core/FazHaritasi.cs & OBSbbs.csproj were updated.
*A “System Records” screen was established to display `IslemLoglari` audit records to the admin in a filtered, paginated, read-only format; old/new value differences are shown in a modal with XSS escaping, and the 8.3 mapping was added to the YEDA phase map.*
- LIVE TEST
    - /AdminLog/Index opens and existing IslemLoglari records are visible (the system has already been writing logs for months, so the table should be populated).
    - The operation-type dropdown displays the 14 values in Ortak/Enums.cs.
    - The date range filter works.
    - Pagination works; when there are more than 50 records, the second page can be reached.
    - Find a record with EskiDeger/YeniDeger populated (there should be one among student update records); the [Details] modal displays old/new values side by side.
    - I navigated to /AdminLog/Index by URL using a student account → 403 / unauthorized access was returned.
    - I tried the same using an instructor account → 403 returned.
    - XSS: I created a record containing `<img src=x onerror=alert(1)>` in the Aciklama or YeniDeger field (you can manually insert a row in SSMS) → it appeared as text in the modal; no alert was displayed.

## FXB 1: Faculty Hierarchy

### <u>**1.1 — Database Script: Fakulteler Table and Bolumler Relationship**</u>

- DbScripts/FXB1_Fakulteler.sql was created.
*Produce an idempotent SQL script establishing the `Fakulteler` table and `Bolumler.FakulteID` column to connect departments to a faculty hierarchy.*
- LIVE TEST
    - The Fakulteler table is visible in SSMS and contains one row.
    - All departments have a populated FakulteID value (NULL count = 0).
    - Models/Entity/Fakulteler.cs (or the name assigned by EF) has been generated.
    - Models/Entity/Bolumler.cs contains the FakulteID property and Fakulteler navigation property.
    - YazaAyar / YazaIslemGecmisi are absent from EDMX. (Right-click Model1.edmx > Open With > XML Editor and search to verify.)
    - The project builds.

### <u>1.2 — **Faculty Service, ViewModel and Enum**</u>

- Models/ViewModels/FakulteViewModel.cs & Services/FakulteServisi.cs were created && Ortak/Enums.cs was updated.
*Establish faculty CRUD + soft-delete business rules using the new service pattern.
Departments will be linked to a faculty; the faculty layer must be auditable and transaction-safe.*
- LIVE TEST
    - The project builds.
    - FakulteServisi's write methods are inside TransactionIle.
    - Ortak/Enums.cs contains the FakulteTipi enum; the other 4 enums are unchanged (check with git diff).
    - There is no screen yet, so no UI test is performed at this step.

### <u>**1.3 — Faculty Management Screens**</u>

- Controllers/AdminFakulteController.cs & Views/AdminFakulte/Index,Ekle,Duzenle.cshtml were created && Views/Shared/_NavbarPartial.cshtml & Yeda/Core/FazHaritasi.cs & Models/ViewModels/FakulteViewModel.cs were updated.
*Admin CRUD screens for faculty management were established by closely following the existing AdminBölüm/AdminDers pattern; a “Faculties” link was added to the sidebar and the YEDA phase map was updated.*
- LIVE TEST
    - The faculty list opens; the “Faculty of Engineering” added in FXB 1.1 is visible, Active Departments = 10.
    - Add a new faculty (e.g., FEF / “Faculty of Arts and Sciences” / Type: Faculty) → it is added, appears in the list, Active Departments = 0.
    - Edit → name changes.
    - Try adding a second faculty with the same code → blocked, with a Turkish error message.
    - Deactivate the empty faculty (FEF) → successful.
    - Try deactivating the Faculty of Engineering → BLOCKED; the message “There are 10 active departments” appears. *This is the most important business rule test of this phase.*
    - The faculty type dropdown has 4 options.
    - Student account accessing /AdminFakulte/Index → 403.
    - Instructor account → 403.
    - Open the System Records screen established in FXB 0.2 → the Add/Update/Deactivate operations you just performed are logged with the Fakulteler table name. The [Details] modal for an update record displays old/new values.

### <u>1.4 — **Faculty Integration into Department CRUD**</u>

- Models/ViewModels/BolumViewModel.cs & Services/BolumServisi.cs & Controllers/AdminBolumController.cs & Views/AdminBolum/Index,Ekle,Duzenle.cshtml were updated.
*A faculty field was added to the existing department management workflow; BolumServisi's tested previous pattern and AJAX filtering infrastructure were preserved, with only FakulteID reading/writing and a single dropdown filter added.*
- LIVE TEST
    - The department list has a Faculty column; all 10 departments display “Faculty of Engineering”.
    - The faculty filter works; selecting “Arts and Sciences” empties the list.
    - Add a new department and select a faculty → saved and displayed with the correct faculty.
    - Edit an existing department, change its faculty → saved.
    - Add a department without selecting a faculty → accepted (optional field), displayed as “—” in the list.
    - Try adding a department with the same code/name → still blocked. (PHASE 4 validation was not broken.)
    - Existing AJAX filtering (code/name search, status filter) still works. (UX PHASE behavior was not broken.)
    - Department deactivation/reactivation works.
    - Trigger a validation error (leave the department name blank) → when returning to the form, the faculty dropdown is populated rather than empty.
    - Student account → course selection screen works as before. Advisor approval panel → works as before. *(Bolumler is a table on which the whole system depends; if these two flows pass, the connection is sound.)*

## FXB 3: **Grade System Data Infrastructure and Letter Grade Thresholds (FXB2 Deferred)**

### <u>3.1 — **Grade System Database Schema**</u>

- OBSbbs/DbScripts/FXB3_NotAltyapisi.sql was created.
*One SQL script: 6 new tables + 2 nullable columns in Donemler + reference data (14 letter grades, 8 assessment types).*
- LIVE TEST
    - All 6 tables are present in SSMS.
    - HarfNotlari has 14 rows; 3 rows with GnoyaKatilirMi = 0 (MU, W, I); 2 rows with KosulluMu = 1 (DC, DD).
    - Threshold ranges are continuous: 0–39.99, 40–49.99, 50–57.99, 58–64.99, 65–74.99, 75–79.99, 80–84.99, 85–89.99, 90–100. No gap or overlap.
    - SinavTipleri has 8 rows.
    - Notlar.Puan accepts NULL (a test row with a NULL score can be inserted and deleted).
    - DersNotSonuclari.IsSealed defaults to 0.
    - Donemler has 2 new columns, NULL in existing records.
    - Donemler.SecimManuelKapali and SecimBitisTarihi are unchanged (columns written by YAZA).
    - YazaAyar / YazaIslemGecmisi are absent from EDMX.
    - The project builds.
    - Regression (mandatory because EDMX updates overwrite entity classes): students can select courses, credit limit works, timetable conflicts are detected, advisors can approve, admin screens open.

### <u>**3.2 — Enums, Constants and Read-Only Service Skeleton**</u>

- OBSbbs\Ortak\Enums.cs & OBSbbs\Ortak\Sabitler.cs were updated && OBSbbs\Models\ViewModels\NotSistemiViewModels.cs & OBSbbs\Services\NotServisi.cs were created.
*Only the read side and constants of the back end. No calculation logic.*
- LIVE TEST
    - The project builds.
    - SinavTipi enum values match the IDs in the SinavTipleri table exactly.
    - The IslemTipi enum has 18 values; the names and order of the first 14 are unchanged (verify with git diff Ortak/Enums.cs).
    - NotServisi.cs contains exactly 3 methods; none performs calculations.
    - UYARI_KREDI_ASIMI in Sabitler.cs still reads Ayarlar.MaksimumKredi.
    - Regression: course selection and approval flows work (mandatory at each step that touches the enum).

### <u>**3.3 — Assessment Component Definition and Grade Entry Date Screens**</u>

- Services/DersServisi.cs & Controllers/AdminDersController.cs & Views/AdminDers/Index.cshtml & Models/ViewModels/DonemViewModel.cs & Services/DonemServisi.cs & Views/AdminDonem/Ekle.cshtml were updated && Views/AdminDers/Sinavlar.cshtml was created.
*Two independent management screens — both small, both prerequisites for FXB4:
Course assessment components: the admin defines a course's assessment structure (Midterm 40%, Final 60%).
The business rule requiring a total weight of 100 is validated here. (b) Term grade entry dates: form fields for the two columns added to Donemler.*
- LIVE TEST
    - A course's Assessment Components screen opens; the assessment type dropdown contains 8 options.
    - Enter Midterm 40% + Final 60% → green total **100**, Save enabled, saves successfully.
    - Enter Midterm 40% + Final 50% → red total **90**, Save button **disabled.**
    - **Server-side validation:** Force-enable the Save button from the browser console (`$('#kaydet').prop('disabled', false)`) and submit with a total of 90 → **the server must reject it with `[BR-24]`.** *Client-side validation is not a business rule; do not skip this test.*
    - Try selecting the same assessment type in two rows → blocked.
    - Reopen the screen → saved components are loaded.
    - **UNIQUE trap test:** Delete the Final component and save (Midterm 100%). Then add Final again (Midterm 40% + Final 60%) and save → **must not produce an error.** *This measures whether reactivating a passive record works correctly.*
    - SSMS: `SELECT * FROM Sinavlar WHERE DersID = X` → expected rows, inactive ones have `AktifMi = 0`.
    - The term edit screen displays two new date fields.
    - Enter an end date before the start date → **blocked** (both client and server).
    - Leave both blank → **accepted.**
    - Saved dates are correct in SSMS.
    - A record with the `Sinavlar` table name exists in System Records; the [Details] modal displays the old/new component distribution as JSON.
    - Course creation/editing/deactivation works as before; course credit update validation was not broken.
    - Term activation and term sealing (`KapatildiMi`) work.
    - **YAZA test:** `/yaza-konsol` → “set the course selection end date to tomorrow” → sandbox → live. `Donemler.SecimBitisTarihi` is updated and the new value is visible on the admin term screen. *This measures whether form binding was broken while adding grade entry date fields.*
    - Student course selection and advisor approval work.

## **FXB 4: Grade Entry Screen and Raw Score Collection.**

### <u>**4.1 — Grade Service: Authorization Chain and Raw Score Persistence**</u>

- Services/NotServisi.cs was updated & Models/ViewModels/NotGirisViewModel.cs was created.
*Retrieve the student list for a course with component columns and atomically write raw assessment scores entered by the instructor to the Notlar table.*
- LIVE TEST
    - The project builds.
    - NotServisi.cs contains no letter-grade / GPA / sealing method.
    - There are no writes to DersNotSonuclari anywhere (only IsSealed reads).
    - No UI test at this step because there is no screen.

### <u>4.2 **— Grade Entry Controller and “My Courses” Screen**</u>

- Models/ViewModels/NotGirisDersViewModel.cs & Controllers/NotGirisController.cs & Views/NotGiris/Derslerim.cshtml were created && Views/Shared/_NavbarPartial.cshtml & Yeda/Core/FazHaritasi.cs & Services/OgretmenServisi.cs were updated.
*Without expanding OgretmenController's tested role barrier, a separate NotGirisController accessible to both admins and instructors was used to establish the “My Courses” screen listing courses for which an instructor can enter grades (with colored badges based on component/seal/date status); a sidebar link and YEDA phase map entry were added.*
- LIVE TEST
    - Log in as an instructor → “Grade Entry” is in the sidebar; clicking it lists only their own courses.
    - Log in as admin → the same screen opens, all courses are visible.
    - Student account accessing /NotGiris/Derslerim → 403.
    - On the course whose components you defined in FXB 4.1, the status badge is green and the [Grade Entry] button is enabled.
    - For a course without components, the button is disabled and the tooltip explains why.
    - The term dropdown works; a term with no courses displays an empty-state message without throwing an error.
    - Regression: instructor dashboard, My Advisees, Approval Panel, course approval/rejection and bulk approval work as before.
    - All sidebar links lead to the correct pages.

### <u>**4.3 — Grade Entry Matrix Screen**</u>

- Views/NotGiris/Index.cshtml was created.
*Establish a matrix screen where an instructor can enter raw component-based scores for approved students in a course and save them as drafts.*
- LIVE TEST
    - The instructor opens their own course's grade entry screen; approved students are listed and the count matches the My Courses screen.
    - Midterm and Final columns are present, with weight percentages in the header.
    - Enter a few scores → raw achievement preview at the end of the row is calculated instantly.
    - Leave a cell blank → the preview in that row displays “—”.
    - Save → green message. Refresh the page → scores are loaded.
    - The draft information banner is visible.
    - Leave a cell blank and save, then check in SSMS: it must be NULL, not 0. This is the basis of the GR grade — do not skip it.
    - Save the same screen twice (without changes) → the second time displays “No changes made.” No duplicate rows are created in Notlar.
    - Change a score and save → no new row is created in Notlar; the existing row is updated and GuncellemeTarihi is populated. *(Upsert test.)*
    - Log in as instructor A. Change dersId in the grade entry URL to the ID of one of instructor B's courses → [BR-21] error must be returned, and the screen must not open.
    - Try the same manipulation in POST: call /NotGiris/Kaydet from the browser console with another course's SecimID → must be rejected.
    - Student account accessing /NotGiris/Index?dersId=X → 403.
    - Open System Records → the unauthorized attempts above should be logged with IslemTipi = YetkisizErisim. *The fact that rejected access leaves a trace is evidence of YazBagimsiz usage.*
    - Change a grade and save → in System Records, IslemTipi = NotGuncelleme, table Notlar. The [Details] modal shows old and new scores side by side as JSON.
    - JSON includes only changed rows, not all 150 rows.
    - Set the active term's NotGirisBitisTarihi to yesterday. Open the screen as instructor → warning banner, read-only inputs, save rejected with [BR-22].
    - Try as admin in the same situation → can save; audit log includes “(Admin, date restriction bypassed)”.
    - Seal the term (KapatildiMi = 1) → nobody, including admin, can save; [BR-20] returned. Then reopen the term.
    - Set dates back to NULL → grade entry should be open. *(Test that NULL means “no restriction”, not “closed”.)*
    - Student course selection, credit limit, timetable conflict and two-tab test work.
    - Advisor approval/rejection/bulk approval work.
    - Log in as a student → no grades are visible anywhere. The grade viewing screen does not yet exist; verify that draft grades do not leak.
    - The YEDA panel provides contextual answers on the grade entry screen.

## **FXB 5: Letter Grade Assignment, Sealing and Term/Cumulative GPA Engine**

### <u>5.1 **— Letter Grade Assignment Engine**</u>

- OBSbbs/Models/ViewModels/HesaplamaViewModels.cs & OBSbbs/Services/HarfNotuServisi.cs were created.
*Establish a pure service that calculates raw achievement scores for approved students in a course and assigns letter grades without writing anywhere.*
- LIVE TEST
    - The project builds.
    - The service has no database writes or DenetimHelper or IslemCalistirici calls.
    - Threshold values are not hardcoded.
    - No UI test because there is no screen — actual verification is in 5.7.

### <u>5.2 **— Term GPA / Cumulative GPA / ECTS Engine**</u>

- OBSbbs/Models/ViewModels/HesaplamaViewModels.cs was updated & OBSbbs/Services/GnoServisi.cs was created.
*Establish an engine that calculates the student's term GPA (ANO), cumulative GPA (GNO) and ECTS (AKTS) totals, and writes them idempotently to the derived data store `OgrenciDonemOzetleri`.*
- LIVE TEST
    - The project builds.
    - HesaplaVeKaydet contains no new DersSecimDBEntities() or SaveChanges().
    - TopluHesapla uses a separate transaction per student.
    - The DonemTipi ordering assumption is consistent with actual data.
    - Functional testing is in 5.7.

### <u>5.3 **— Sealing Service**</u>

- OBSbbs/Models/ViewModels/HesaplamaViewModels.cs & OBSbbs/Services/NotServisi.cs were updated.
*Establish a chain that first previews a course's grades, then seals them irreversibly, and subsequently refreshes affected students' cumulative GPAs in a separate step.*
- LIVE TEST
    - The project builds.
    - The DersiMuhurle transaction block contains no new DersSecimDBEntities().
    - BasariliMi is not populated during sealing.
    - Functional testing is in 5.5 after the screen is available.

### <u>**5.4 — Reopening and Recalculation**</u>

- OBSbbs/Services/NotServisi.cs was updated.
*Allow only an admin to reopen an incorrectly sealed course with a justification and refresh the calculation without changing the seal.*
- LIVE TEST
    - The project builds. Functional testing is in 5.6.

### <u>**5.5 — Sealing Screen (Instructor)**</u>

- Models/ViewModels/NotGirisViewModel.cs & Services/NotServisi.cs & Controllers/NotGirisController.cs & Views/NotGiris/Index.cshtml were updated && Views/NotGiris/_MuhurOnizlemeModal.cshtml was created.
*A sealing workflow was added to the grade entry screen that emphasizes irreversibility first with a red banner and then with a two-step confirmation modal; requires a mandatory checkbox for students with missing scores; automatically triggers GPA updating after successful sealing and displays a failure as a warning (without invalidating the seal); and presents all fields as read-only in sealed courses alongside official raw score/letter grade columns.*
- LIVE TEST
    - The preview modal opens, displaying letter-grade distribution and row-level letter grades.
    - If any student has missing scores, a checkbox appears; sealing is not possible until it is checked.
    - A second confirmation modal appears.
    - Seal → success message. After refreshing, the SEALED banner, read-only inputs and letter-grade column are visible.
    - Try sealing again.
    - Try sealing with unsaved changes → blocked.
    - SSMS: SELECT * FROM DersNotSonuclari WHERE ... → IsSealed = 1, MuhurTarihi and MuhurleyenKullaniciID populated, HarfNotuID populated.
    - SSMS: SELECT * FROM OgrenciDonemOzetleri → now populated; Gno values are reasonable (0.00–4.00).
    - A NotMuhurleme record exists in System Records; the [Details] modal shows the letter-grade distribution.

### <u>5.6 **— Admin Seal Management**</u>

- Models/ViewModels/NotGirisDersViewModel.cs & Services/OgretmenServisi.cs & Views/Shared/_NavbarPartial.cshtml & Yeda/Core/FazHaritasi.cs were updated && Controllers/AdminNotController.cs & Views/AdminNot/Index.cshtml were created.
*A new management screen for admins was added, listing sealed courses, supporting reopening with a mandatory justification, recalculation without changing the seal status and term-wide bulk calculation to recover when the post-sealing GPA step fails.*
- LIVE TEST
    - The admin screen opens; sealed/unsealed courses have the correct badges.
    - [Reopen Seal] is disabled when the justification is shorter than 10 characters.
    - Reopen the seal → successful. Return to the instructor screen → grades are editable again, letter grades have not been deleted. A MuhurAcma record exists in System Records, and the justification appears in the description.
    - Instructor account accessing /AdminNot/Index → 403. Send a direct /AdminNot/MuhruAc POST from the console → YetkisizErisim log.
    - Recalculate → seal status does not change; HesaplamaTarihi is refreshed.
    - Bulk Calculate → summary message returned, OgrenciDonemOzetleri updated.

### <u>5.7 — **Mandatory Verification Round**</u>

- /DbScripts/FXB5_DogrulamaSorgulari.sql was created.
*A step that only verifies and repairs if necessary. Prove whether the engine works correctly.*
- LIVE TEST
    - Threshold boundary: enter scores yielding exactly 89.99 and exactly 90.00 for a student, seal → BA and AA respectively should result. *This is evidence for the decimal threshold decision in FXB3.*
    - GR scenario: leave all of a student's scores blank and seal → letter GR, raw score NULL.
    - Partial scores: leave midterm blank, give final 80 (40%/60%) → raw score 48.00, letter FD. *Evidence that a blank component counts as 0.*
    - Conditional pass: assign DC to a student with GPA above 2.00 → BasariliMi = 1. Assign DC to a student with GPA below 2.00 → BasariliMi = 0.
    - MU/W exclusion: manually assign the MU letter grade to one of a student's courses (SSMS), recalculate → that course should not change cumulative GPA.
    - Repeated course: find a student who took the same course code in two different terms (or create one in SSMS), seal both → only the latest term's grade should count toward GPA, both should appear in the transcript.
    - Course selection, credit limit, timetable conflict, capacity race, two-tab test and advisor approval work.
    - YAZA credit limit and selection date scenarios work.
    - Log in as a student → still no grades are visible. *(The viewing screen comes in the next part.)*

#### FXB 5 FINAL LIVE TEST

- LIVE TEST
    - Raw score → letter grade mapping uses the table; no thresholds in code.
    - 89.99 → BA, 90.00 → AA verified.
    - No scores → GR; if some scores are missing, missing scores count as 0 in the calculation.
    - Term/cumulative GPA is credit-weighted; MU, W, I are excluded from GPA; withdrawn selections are filtered out.
    - For repeated courses, the latest grade counts toward cumulative GPA; no repeat filter in term GPA.
    - Conditional passing is resolved in a single pass; no iterative code.
    - Sealing is atomic; partial sealing is impossible.
    - Reopening is admin-only, justification mandatory and included in the audit record.
    - Reopening does not delete data; it only removes the lock.
    - GPA calculation is separate from the sealing transaction; a bulk recalculation button is available for recovery.
    - The 6 audit queries in FXB5_DogrulamaSorgulari.sql return zero rows.
    - S7's manually calculated GPA equals the system GPA.
    - DersSecimServisi.cs was not touched at all.
    - New codes [BR-24]…[BR-29] were listed in the reports.

## FXB BONUS: DATA GENERATION AND REALISTIC DATABASE

- The database was reset except for the admin user and system logs.
- All details and scenarios were considered in the planning; a comprehensive data generation map was produced.
- The email suffix was changed but the password was kept the same.
- Faculties were generated (7).
- Terms were generated (23).
- Departments were generated (19).
- Students were generated in 9 steps (587).
- Graduated students were generated in 2 steps (96).
- Course catalog entries were generated in 12 steps (600).
- Courses were created [Catalog x Term] (1040).
- Course times + student profile table were created.
- Assessments were created (2500).
- Course selections — previous terms were created.
- Course selections — active terms were created.
- Grades were created (13900).
- Course results + sealing (5630).
- IslemLoglari records were created (600).
- Boundary test data WILL BE CREATED.
- All user email suffixes and passwords were updated: 
- Fully populated visual data — users WILL BE CREATED.

## FXB 14: **Student Grade Viewing, Transcript and GPA Trend (PHASE BROUGHT FORWARD)**

### <u>**14.1 — Transcript and Academic Status Service**</u>

- Models/ViewModels/TranskriptViewModels.cs & Services/TranskriptServisi.cs were created.
*A read-only service that retrieves a student's own grades, term summary, transcript and cumulative GPA trend.*
- LIVE TEST
    - The project builds.
    - The service contains no SaveChanges or IslemCalistirici; DenetimHelper is used only to record a [BR-30] violation.
    - Student ID is not accepted as a parameter in any public method.

### <u>14.2 — **Student Grade Viewing Screen**</u>

- Controllers/OgrenciController.cs & Views/Ogrenci/Notlarim.cshtml & Views/Ogrenci/_DersDetayModal.cshtml were created/updated && Views/Ogrenci/Index.cshtml & Views/Shared/_NavbarPartial.cshtml & Models/ViewModels/OgrenciDashboardViewModel.cs & Models/ViewModels/TranskriptViewModels.cs & Ortak/Sabitler.cs & Yeda/Core/FazHaritasi.cs were updated.
*A “My Grades” screen was established where students view sealed grades by term, with colored letter grade/GPA badges and conditional-pass tooltips, opening an XSS-safe modal when course details are clicked; a small GPA/ECTS summary card was added to the dashboard.*
- LIVE TEST
    - Student logs in; “My Grades” is in the sidebar and the screen opens.
    - A sealed course's grade is visible; the letter grade has the correct badge color.
    - GPA is visible in the top cards and matches OgrenciDonemOzetleri.Gno.
    - Click a course row → modal opens, displaying assessment-level scores and the calculation formula.
    - The term selector works.
    - The Academic Status card is visible on the dashboard.
    - Reopen a course's seal from the admin panel. Refresh My Grades as a student → that course should disappear from the list.
    - With the same student, force a call to the course detail modal from the console (/Ogrenci/DersDetay?secimId=X) → [BR-30] or an error should be returned; scores must not leak.
    - Log in as an instructor and enter a new grade for an unsealed course, then save. Refresh the student screen → nothing should be visible.
    - Reseal the course → it should reappear.
    - Call /Ogrenci/DersDetay using another student's SecimID → must be rejected; a YetkisizErisim record should be created in System Records.
    - Instructor account accessing /Ogrenci/Notlarim → 403.
    - Log in as a student with no grades → message (a) appears, no error.
    - Test with a student whose OgrenciDonemOzetleri record has been deleted (temporarily delete one row in SSMS) → grades are visible; cards display “—” and “not calculated”. Then recalculate from AdminNot.
    - Student receiving DC with GPA above 2.00 → status “Passed”; tooltip explains it.
    - Course selection, selected courses, credit limit and timetable conflict work.
    - Existing cards on the student dashboard are intact.

### <u>14.3 — **Transcript and GPA Trend Chart**</u>

- Views/Ogrenci/Transkript.cshtml was created & Views/Ogrenci/Notlarim.cshtml was updated.
*Establish a printable transcript screen displaying a student's entire sealed academic history by term and presenting term/cumulative GPA development in one chart.*
- LIVE TEST
    - Transcript opens; identity details, chart, term tables and summary block are visible.
    - The chart renders; Y axis fixed at 0–4, dashed threshold line at 2.00.
    - The two series (ANO, GNO) are distinguishable, with a legend.
    - Log in as a student with one term → “at least two terms” message instead of chart; the page works.
    - Temporarily rename Scripts/chart.min.js and open the page → “Chart could not be loaded” appears, tables remain visible and the page does not crash. Restore the name afterward.
    - Repeated courses appear struck through and badged, not hidden.
    - Graduation progress bar shows a reasonable percentage; no “eligible to graduate” verdict.
    - [Print] → print preview excludes sidebar/navbar/buttons, tables are clean and an “unofficial” note appears.
    - A reopened course is also absent from the transcript.
    - Chart.js is not loaded on other pages: open course selection, type typeof Chart in the console → "undefined" should be returned.
    - Regression: YAZA sandbox banner and YEDA panel work normally on all pages (evidence that the layout was not changed).

### <u>**14.4 — Student Academic Status for Advisor and Admin**</u>

- Services/TranskriptServisi.cs & Controllers/OgretmenController.cs & Controllers/AdminOgrenciController.cs & Views/Ogretmen/Danisanlarim.cshtml & Views/Ogretmen/OnayPaneli.cshtml & Views/AdminOgrenci/Index.cshtml & Yeda/Core/FazHaritasi.cs were updated && Views/Ogretmen/OgrenciAkademik.cshtml was created.
*Establish a read-only screen where advisors and admins can see a student's sealed academic history, and add GPA as an input to the approval decision.*
- LIVE TEST
    - Advisor → My Advisees → [Academic Status] → student's grades visible.
    - The student's GPA is visible in the approval panel.
    - Admin → Students → [Academic] → same screen opens.
    - A student with no grades has an empty-state message, no error.
    - Log in as advisor A. Change ogrenciId in the URL to one of advisor B's students → [BR-31] rejection.
    - A YetkisizErisim record was created in System Records during the same attempt.
    - Try the ID of a student enrolled in your course but not your advisee → must still be rejected. *Advising and course teaching are distinct permissions; confusing them is the most likely source of a vulnerability.*
    - Student account accessing /Ogretmen/OgrenciAkademik?ogrenciId=X → 403.
    - A reopened course is not visible on this screen either.
    - On this screen typeof Chart → "undefined" (the chart library is not loaded).
    - Advisor approval panel: approve, reject and bulk approve all work as before. *(We touched a screen tested in PHASE 6.)*
    - My Advisees filtering works.
    - Admin student list AJAX filtering and pagination work.
    - Student course selection and credit limit work.

#### FXB 14 GENERAL

- LIVE TEST
    - Students can see their own grades by term; assessment breakdown and calculation formula are transparent.
    - The seal barrier works: unsealed grades are not visible to students, advisors or admins on any screen.
    - Transcript shows all terms; repeated courses are marked but not hidden.
    - The GPA trend chart renders; Y axis fixed at 0–4, graduation threshold line present.
    - Chart.js loads only on the transcript page; _Layout.cshtml was not changed.
    - If Chart.js is absent, the page does not crash and tables remain visible.
    - Advisors can see only their own advisees' academic status; [BR-31] violations are logged.
    - GPA appears in the approval panel; existing approval/rejection flow is intact.
    - The repeat criterion in the transcript is the same as in GnoServisi — transcript and GPA agree.
    - New codes were listed in the reports.
    - Regression: course selection, credit limit, timetable conflict, capacity race, two-tab test and advisor approval work.
    - YEDA/YAZA: panel and sandbox banner are normal on all pages.

## FXB 7: **GPA-Based Dynamic Credit Limit + Catalog Synchronization**

### <u>7.1 — **Credit Limit Service**</u>

- Ortak/Sabitler.cs & Ortak/Enums.cs were updated && Models/ViewModels/KrediLimitiViewModel.cs & Services/KrediLimitiServisi.cs were created.
*An isolated service that calculates the credit limit in four tiers (new enrollment / academic probation / normal / high achievement) based on a student's recorded GPA, uses Ayarlar.MaksimumKredi as the base, provides a lower-bound safeguard, does not write to the database and does not throw exceptions — integration into the course selection flow was deferred to the next step.*
- LIVE TEST
    - The project builds.

### <u>7.2 — **Integration into the Course Selection Flow**</u>

- Services/DersSecimServisi.cs & Ortak/Sabitler.cs & Services/DersServisi.cs & Controllers/HomeController.cs were updated.
*Credit limit validation moved from the fixed Ayarlar.MaksimumKredi value to the dynamic EtkinLimit calculated from the student's GPA tier; the silent inconsistency between Step 7 in course selection and admin credit increases was aligned to use the same source, and the limit is now communicated to the user with a tier explanation.*
- LIVE TEST
    - Select courses as a student with GPA 3.20 → limit 36 (30+6), high-achievement explanation appears.
    - As a student with GPA 1.60 → limit 24 (30−6), academic probation explanation appears.
    - As a student with GPA 2.50 → limit 30.
    - As a student with no grades → limit 30, “first term” explanation.
    - Attempt a 25-credit selection as a student on probation → rejected with [BR-06], message should state the limit is 24 and explain why.
    - TWO-TAB TEST: Open two tabs as the same student, select the same course in both, click “Select” in both → one succeeds, the other gets [BR-04] duplicate error. The system must remain consistent.
    - CAPACITY RACE TEST: Two different students in two browsers click simultaneously for a course with one place remaining → one gets it, the other receives [BR-08]. DoluKontenjan must not exceed capacity.
    - Timetable conflict [BR-07] works.
    - Duplicate selection [BR-04] works.
    - Selection window [BR-02] and term validation [BR-01] work.
    - IDOR [BR-13] works.
    - Course withdrawal works.
    - Advisor approval/rejection works.
    - Increase a course's credits → blocked if a student on probation would exceed their limit; message correctly states that student's limit.
    - Course creation/editing/deactivation works as before.
    - /yaza-konsol → “set the credit limit to 40” → sandbox → live. Then: high-achievement student's limit should be 46, probation student's 34, normal student's 40. *Evidence of the base-shifting design.*

### <u>**7.3 — Student and Advisor Interface**</u>

- Models/ViewModels/DersSecimViewModel,OgrenciDashboardViewModel,OnayPaneliViewModel.cs & Services/DersSecimServisi,OnayServisi.cs & Controllers/OgrenciDersController,OgrenciController.cs & Views/OgrenciDers/Sec,Ogrenci/Index,Ogretmen/OnayPaneli.cshtml were updated.
*The course selection screen, student dashboard and advisor approval panel now show the actual credit limit calculated from the student's GPA tier (with tier badge, tooltip and probation/high-achievement information banners); existing AJAX selection/withdrawal, conflict and approval/rejection flows were preserved intact.*
- LIVE TEST
    - AJAX SELECTION FLOW REGRESSION TEST MANDATORY: Verify that individual “Select” and “Bulk Select” flows in Sec.cshtml still work correctly, the credit bar updates with correct color/percentage/denominator, and capacity badge and timetable conflict error are intact (JS function signature changed).
    - Student on probation: do the yellow banner + yellow badge + tooltip text appear correctly?
    - High-achievement student: do the green note + green badge appear correctly?
    - New enrollment (no GPA): are the blue badge, “New Enrollment” label and base limit (30) displayed?
    - Advisor/Admin OnayPaneli: are Tier/Limit displayed correctly next to the GPA row, and do approve/reject/bulk approve buttons work exactly as before?
    - Student Dashboard: does the new row appear on the Academic Status card without disturbing existing GPA/ECTS rows?

### <u>7.4 — **YAZA Catalog Expansion and Scenario Verification**</u>

- DbScripts/FXB7_YazaKatalogGenisletme.sql was created && Ortak/Ayarlar.cs & Services/KrediLimitiServisi.cs.
*YAZA's settings catalog was expanded to seven keys with two new credit-tier keys, and KrediLimitiServisi now reads from the sandbox-aware Ayarlar layer rather than constants.*
- LIVE TEST
    - Run the script in SSMS; the verification query should return 7 rows. Run it a second time and confirm that no duplicates are created.
    - Before the script is run, the course selection screen should show a probation student's limit as 24 (30-6) (default fallback test).
    - YAZA console → “set the probation restriction to 10” → Gate 2 (Sandbox): observe the screen limit fall to 20 without a database write.
    - Gate 3 (Live) → roll back → verify that the value returns to 6.
    - Boundary test: request 13 → SINIR_ASIMI rejection (Max=12).
    - MAKSIMUM_KREDI = 15 + probation → observe that Math.Max takes effect and the limit remains 12.

#### FXB 7 GENERAL

- LIVE TEST
    - The credit limit is calculated in four tiers by GPA; boundaries (2.00, 3.00) fall into the correct tiers.
    - Ayarlar.MaksimumKredi remains the base; the YAZA scenario works and shifts all four tiers together.
    - KREDI_LIMITI_TABAN lower-bound protection works.
    - All 8 uses of MAKSIMUM_KREDI were addressed; the admin validation in DersServisi is now student-specific.
    - Students see why their limit is what it is; advisors see the tier in the approval panel.
    - YAZA catalog contains 7 keys; the two new ones pass through the sandbox gate, and boundary validation works.
    - The DersSecimServisi.cs diff is only in the Step 7 block; UPDLOCK/HOLDLOCK and atomic UPDATE are unchanged.
    - Two-tab and capacity race tests passed.
    - All existing [BR-01]…[BR-13] rules work.

## FXB 8: **Failed Courses and Retake Logic**

### <u>8.1 **— Course History Service**</u>

- Models/ViewModels/DersGecmisiViewModel.cs & Services/DersGecmisiServisi.cs were created.
*An isolated service that resolves a student's sealed grade history by DersKodu in one query, uses exactly the same “latest attempt” criterion as GPA and the transcript, does not write to the database or throw exceptions, and allows the selection flow to safely ask later whether a course must be retaken.*
- LIVE TEST
    - Student who took the same course in 2 terms and got FF the second time → AlttanDersMi = true, DenemeSayisi = 2, explanation “Taken twice, latest grade FF — retake required.”
    - BA on first attempt, FF on second attempt (grade improvement) → BasariylaTamamlandi = false (intentional, consistent with GPA).
    - Student with an unsealed grade → that course should not appear in history.
    - New student with no grades → GetirGecmisKendi Basarili = true, empty lists.
    - Compare BasariliDersKodlari in GetirGecmis output with the number of passed courses in the transcript.

### <u>8.2 — **Integration into the Course Selection Flow**</u>

- Services/DersSecimServisi.cs was updated.
*Two new blocks were added to the selection chain before the atomic capacity boundary: a course successfully completed in a previous term is now rejected with [BR-32] (without consuming capacity), while retake selection is not blocked and repeat information is added to the existing audit record description.*
- LIVE TEST
    - TWO-TAB: Try selecting a previously passed BA course from two tabs simultaneously → both must be rejected with [BR-32]; DoluKontenjan must not increase at all.
    - TWO-TAB (retake): Select an FF course from two tabs simultaneously → one succeeds, the other is rejected by [BR-04]/unique index; occupancy increases by only 1, with one (Repeat: ...) line in the log.
    - CAPACITY RACE: Two students, one who previously passed the course and one who did not, enter a course with one place remaining simultaneously → the one who passed must be eliminated with [BR-32] before the capacity boundary and not consume capacity; the other must get the selection.
    - CAPACITY RACE (2): Three retake students access the same course concurrently → DoluKontenjan <= Kontenjan, excess requests must receive [BR-08].
    - In the withdraw → reselect flow, capacity decreases by 1 and increases by 1, and [BR-32] does not take effect.
    - A student whose grade for a course has not been sealed should be able to select the same course code (seal requirement).

### <u>8.3 — **Retake Visibility on the Course Selection Screen**</u>

- Models/ViewModels/DersSecimViewModel.cs & Models/ViewModels/SecilenDerslerViewModel.cs & Services/DersSecimServisi.cs & Views/OgrenciDers/Sec.cshtml & Views/OgrenciDers/Secilenler.cshtml were updated.
*Passed courses were removed entirely from the selection list; retakes were moved to the top with a red stripe/RETAKE badge; an information banner and optional “retakes only” filter were added; the existing AJAX selection/withdrawal flow was not touched.*
- LIVE TEST
    - When a student who previously passed a course opens the screen, that course should not appear in the list at all.
    - Student with a retake: course at top of list, red stripe, “RETAKE” badge, correct letter grade/attempt number in tooltip.
    - Checking “Retakes only” should show only retake rows; unchecking should restore all — without page reload.
    - Existing “Select” / “Bulk Add” AJAX flow, credit bar, capacity badge and conflict warning must work exactly as before (regression test).
    - Conditional (DC/DD) grades should appear only for students who actually have a DC/DD retake.
    - Secilenler.cshtml should show a badge if a course selected this term was previously a retake; withdrawal flow must not be broken.

### <u>8.4 — **Retake Summary on Academic Status Screens**</u>

- Services/DersGecmisiServisi.cs & Controllers/OgrenciController.cs & Controllers/OgretmenController.cs & Models/ViewModels/OgrenciDashboardViewModel.cs & Yeda/Core/FazHaritasi.cs & Views/Ogrenci/Index.cshtml & Views/Ogrenci/Notlarim.cshtml & Views/Ogretmen/OgrenciAkademik.cshtml & Views/Ogretmen/OnayPaneli.cshtml were updated.
*Retake information was extended to the student dashboard, My Grades screen, advisor academic status screen and approval panel; because each screen already passes a previous authorization check (session), no new IDOR risk was introduced, and existing approval/rejection/AJAX flows were not touched.*
- LIVE TEST
    - Student with retakes: retake table + credit summary in Notlarim; “Retakes: N (K credits)” row in Index; both show correct counts.
    - Student without retakes: green empty-state message in Notlarim, no row should appear in Index.
    - In the advisor OnayPaneli, “Retakes: N” on the student's information row and RETAKE badge on the table row; approve/reject/bulk approve AJAX flow must work exactly as before (regression).
    - On the advisor OgrenciAkademik screen, “Courses to Retake” card below the term cards; Chart.js still absent.
    - Accessing the same screens (OnayPaneli/Akademik) through AdminOgrenci must still work without errors (the badge/row simply will not appear).
    - In case of a [BR-31]/[BR-13] rejection, retake data must not be fetched at all (redirect already happens first).

#### FXB 8 GENERAL

- LIVE TEST
    - Course history is resolved by DersKodu; GnoServisi, TranskriptServisi and DersGecmisiServisi use the same “latest term” criterion.
    - Success criterion is BasariliMi; conditional passing is not applied a second time.
    - Only sealed grades count as history.
    - A passed course cannot be reselected ([BR-32]) and does not appear in the list.
    - Retakes are at the top of the list with badges and explanations; their selection is not blocked.
    - The reversibility of conditional passing is explained on screen.
    - Repeat information is added to the audit record; no second DenetimHelper call.
    - The DersSec diff is only between Step 8 and the atomic boundary; UPDLOCK/HOLDLOCK and atomic UPDATE are unchanged.
    - Two-tab and capacity race tests passed.
    - All [BR-01]…[BR-13], [BR-20]…[BR-32] rules work.
    - Course selection performance was not degraded.

## **FXB 16: Graduation Eligibility Check Engine**

### <u>16.1 — **Graduation Eligibility Check Service**</u>

- Models/ViewModels/MezuniyetViewModel.cs & Services/MezuniyetServisi.cs were created.
*A read-only service was added that checks a student's graduation requirements (ECTS, GPA, retakes, compulsory courses) by calling existing calculation services, with self/advisor/admin and department-wide bulk access levels; because there is no curriculum module, the compulsory course criterion is explicitly marked “Could not be assessed”.*
- LIVE TEST
    - DenetleKendi — student with 240+ ECTS, GPA ≥ 2.00 and no retakes → K1/K2/K3 green, K4 “Could not be assessed”, MezunOlabilirMi = false, GenelDurum “Partially assessed”.
    - Student with no grades → no error, all criteria false, GenelDurum “3 criteria missing”.
    - DenetleYetkili — OgretimGorevlisi with another advisor's student → [BR-31] rejection + YetkisizErisim record in IslemLoglari.
    - BolumDenetle — non-admin role → [BR-33] rejection. Admin with a department of 100+ students → 50 records per page, NO per-student query in SQL Profiler.
    - Does the BolumDenetle retake count exactly match the same student's retake list in the transcript screen?

### <u>**16.2 — Student Graduation Status Screen**</u>

- Controllers/OgrenciController.cs & Views/Shared/_NavbarPartial.cshtml & Views/Ogrenci/Index.cshtml & Yeda/Core/FazHaritasi.cs were updated && Views/Ogrenci/Mezuniyet.cshtml was created.
*A screen was established where students see a preliminary assessment of graduation requirements (status banner, 4 criteria cards, ECTS progress and missing courses); access links were added to the navbar and student panel, and the compulsory course criterion is explicitly shown as “Could not be assessed” because there is no curriculum module.*
- LIVE TEST
    - Student with 240+ ECTS, GPA ≥ 2.00, no retakes → gray banner “Assessment partially completed”, K1/K2/K3 green, K4 gray.
    - Student with retakes → yellow banner, K3 red, “Missing Courses” table has exactly the same rows as the table in My Grades.
    - Student with no grades → empty-state message appears, criteria are still listed (all missing), page does not crash.
    - “Graduation Status” navbar link only appears for student role and below “My Grades”; active while on the page.
    - Academic Status card in student panel (Index) shows ECTS bar and button; previous card content remains intact.
    - Mobile (≤800px) criteria cards use a single column.

### <u>**16.3 — Advisor and Admin Graduation Checks**</u>

- Controllers/AdminOgrenciController.cs & Controllers/OgretmenController.cs & Views/Ogretmen/OgrenciAkademik.cshtml & Views/AdminOgrenci/Index.cshtml & Views/Shared/_NavbarPartial.cshtml were updated && Views/AdminOgrenci/MezuniyetDenetim.cshtml was created.
*Graduation criterion summary + ECTS progress were added to the advisor/admin student academic screen, and a department-based, paginated, read-only bulk preliminary graduation assessment screen was established for admins; data is obtained through existing MezuniyetServisi.DenetleYetkili/BolumDenetle with authorization checks.*
- LIVE TEST
    - Advisor's own advisee → Academic screen displays Graduation Check section + 4 criteria + ECTS bar.
    - Another advisor's student → screen does not open (redirect + [BR-31] message), YetkisizErisim in IslemLoglari.
    - Admin MezuniyetDenetim without selecting a department → “Select a department for assessment”, empty list.
    - Admin selects a department and clicks Check → table + summary (“N active students in the department, … M meet the requirements”), “Next” link when more than 50 students, [Details] → academic screen.
    - Non-admin role accesses MezuniyetDenetim directly by URL → class-level [RolYetki(RolTipi.Admin)] rejects it.
    - AdminOgrenci/Index AJAX filtering + pagination still work; new button does not break them.

## FXB 15: Weekly Timetable

### <u>15.1 — **Timetable Service and Student Screen**</u>

- Models/ViewModels/DersProgramiViewModel.cs & Services/DersProgramiServisi.cs & Views/Ogrenci/Program.cshtml were created && Controllers/OgrenciController.cs & Views/Shared/_NavbarPartial.cshtml & Yeda/Core/FazHaritasi.cs & OBSbbs.csproj were updated.
*A read-only screen was added showing the student's selected courses for the current term in a weekly table, with deterministic coloring, pending-course highlighting, conflict warnings and print support. Database was not touched; project build verified.*
- LIVE TEST
    - Student with course selections → populated table, correct day/time cells.
    - Student with both pending and approved courses → pending ones dashed/faded + badge.
    - “Approved courses only” checkbox → only approved courses remain.
    - Change term selector → timetable for that term appears.
    - Student with no selections → “You have not selected any courses for this term.”
    - Two courses at the same time (selected while YAZA conflict checking was disabled) → red border + warning, both courses visible.
    - Print button → only table + summary in output.
    - Narrow screen / mobile → table scrolls horizontally.
    - Same course on different days → same color.

### <u>15.2 — **Instructor Timetable**</u>

- Controllers/NotGirisController.cs & Services/DersProgramiServisi.cs & Models/ViewModels/DersProgramiViewModel.cs & Views/Shared/_NavbarPartial.cshtml & Views/NotGiris/Derslerim.cshtml & Yeda/Core/FazHaritasi.cs & OBSbbs.csproj were updated && Views/NotGiris/Program.cshtml was created.
*A weekly timetable screen was added for instructors; cells display student count and a grade entry link, conflicts are highlighted, admins can view another instructor's timetable using a selector, and the rule that instructors see only their own timetable is enforced both in the interface and service. Database was not touched; build verified.*
- LIVE TEST
    - Instructor login → only own courses; instructor selector NOT VISIBLE.
    - Manually append `?ogretmenId=<another instructor>` to the URL → still displays own timetable (server ignores it).
    - Admin login → “— Select —” state with “Select an instructor to view.”; selecting an instructor displays that instructor's timetable.
    - “CLASSROOM · N students” in cell is correct; N = approved student count (consistent with “Approved Students” in My Courses).
    - Click cell → opens grade entry screen for the correct course.
    - Two courses of the same instructor at the same time → red border + warning, both courses visible.
    - Instructor / term without courses → “You have no assigned courses for this term.”
    - Print → sidebar/topbar/filters/buttons hidden, table + summary in output.
    - Navbar: “My Timetable” appears in both instructor and admin menus; button above My Courses works.
    - Narrow screen → table scrolls horizontally.

---

# ▀▄▀▄▀▄    <u>FINAL BACKEND PHASE (FFB)</u>     ▀▄▀▄▀▄

# INDEPENDENT

# YORA TEST REPORTS

#### ~~06.09.2026 16:14 · [YORA] YORA Sahne Akisi · 308 Users · 437 Operations/sec · LOCAL~~

## Run Details

**Run ID:** 230a4241-be36-4cf6-8c4f-f567e8ef1218

**Time (UTC):** 2026-09-06 13:13:40Z → 2026-09-06 13:14:52Z

**Total duration:** 71.8 sec

**Environment limits:** MaksimumEszamanli=550 · MaksimumDbEszamanli=120 · KumandaTavani=600 · MaxPoolSize=500 · SignalR TickHz=8

**Test code and description:** No scenario runs were recorded in this run.

## Integrity Evidence

Difference in live tables before/after the run (0 = no change): **DersSecimleri = 0**, **Dersler.DoluKontenjan total = 0**, IslemLoglari = 12. DersSecimleri and capacity values did not change — YORA did not write to live tables. The IslemLoglari difference consists of 2 audit records at the start/end of the run and REAL core audit records produced by the security scenarios (generated by the invoked code, not by YORA).

## Report Body

## YORA Closing Report

*Run `230a4241-be36-4cf6-8c4f-f567e8ef1218` — YORA Sahne Akisi*

## 1. Executive Summary

This report was generated using rules applied to measured telemetry for simulation run `230a4241-be36-4cf6-8c4f-f567e8ef1218`; it contains no free-form interpretation. Run duration: 71.8 sec, peak measured concurrency: 308, total operations: 10,178 (435 successful / 9,743 rejected), success rate: 4.3%.

Peak throughput: 437/sec, average latency: 11 ms, P95 latency: 21 ms, total measured deadlocks/timeouts: 0.

**CAUTION:** The before/after comparison detected a nonzero change in live-table measurements. This finding has not been concealed; review the difference table below.

Measurements were taken on shadow tables; see section 8 for validity limits.

## 2. Load Profile and Saturation Analysis

```
| Metric | Value |
| Peak concurrent virtual users | 308 |
| Average concurrent virtual users | 104.67 |
| Peak throughput | 437 /sec |
| Average throughput | 140.91 /sec |
| Total / successful / rejected operations | 10,178 / 435 / 9,743 |
| Success rate | 4.3% |
| Configured concurrency ceiling | 550 |
| Database gate capacity | 120 |
| Remote control ceiling | 600 |
| connectionString Max Pool Size | 500 |
```

Peak measured concurrency corresponds to 56% of the configured ceiling. The ceiling was not limiting in this run.

### Time-series trend

The run was divided into 12 equal windows (window averages, not the raw sample series).

```
| # | Avg. concurrency | Avg. TPS | Avg. latency (ms) | Samples |
| 1 | 34 | 36.2 | 15.4 | 5 |
| 2 | 50 | 69.67 | 10.5 | 6 |
| 3 | 50 | 68.17 | 10.8 | 6 |
| 4 | 50 | 70.5 | 10.2 | 6 |
| 5 | 50 | 69.5 | 7.5 | 6 |
| 6 | 50 | 70.33 | 8.3 | 6 |
| 7 | 50 | 69.4 | 9.2 | 5 |
| 8 | 50 | 72.67 | 9.3 | 6 |
| 9 | 112 | 136.17 | 10.2 | 6 |
| 10 | 254 | 329.17 | 11.7 | 6 |
| 11 | 282.17 | 389.5 | 19.5 | 6 |
| 12 | 203 | 280.33 | 11.7 | 6 |
```

## 3. Latency and Queue Behavior

```
| Metric | Value |
| Lowest per-second average latency | 4 ms |
| Average latency | 11 ms |
| P95 latency | 21 ms |
| P99 latency | 40 ms |
| Highest measured latency | 108 ms |
| Maximum queue depth | — |
| Peak CPU | 76.6% |
```

Latency values are calculated using the averages of per-second samples; because individual operation times are not persisted, these describe the distribution of per-second averages, not the operation-level distribution itself.

**Queue depth was not measured in this run:** the `YoraMetrikOrnekleri` schema has no `KuyrukDerinligi` column; the value is carried only in the live RAM/SignalR stream and is not included in the closing series. This does **not** mean that the queue did not build up; it means that it was not measured.

P95 latency: 21 ms; measured peak: 108 ms. The value is below the 500 ms threshold.

## 4. Concurrency and Locking Findings

Total measured deadlocks/timeouts: **0**. This count is cumulative and also includes operations that exhausted their retries.

Requests rejected by the atomic capacity boundary (`UPDATE ... WHERE DoluKontenjan < Kontenjan`) under [BR-08]: **2**. Duplicate selection rejections [BR-04]: **10**.

### Business rule rejection distribution

```
| Rule | Count |
| BR-05 | 9679 |
| SQLI | 32 |
| BR-07 | 24 |
| BR-04 | 10 |
| BR-08 | 2 |
| BR-06 | 2 |
| BR-31 | 1 |
| BR-30 | 1 |
| BR-21 | 1 |
```

The atomic boundary worked: 2 requests were rejected once the course reached capacity because the condition and `UPDATE` are in the same statement. This is measured evidence that the conditional update closed the TOCTOU vulnerability.

## 5. Business Rule Verification Results

No scenario runs were recorded in this run. The business rule rejection distribution above comes from the untargeted load generator; no scenario-based verification was performed.

## 6. Security Layer Observations

```
| Metric | Value |
| Rejected attacks/unauthorized access attempts | 35 |
| Live `IslemLoglari` records generated by the core | — |
```

```
| Type | Count |
| SQL_ENJEKSIYON | 32 |
| IDOR_DENEMESI | 3 |
```

The `IslemLoglari` entries were not generated by YORA; they originated from the invoked live core code's own audit calls. YORA only reads this table.

This section describes only the behavior measured during this run; it does not make a judgment about the system's overall security status.

## 7. Bottleneck Findings and Optimization Suggestions

The following items are rule-based: thresholds are defined in code and produce the same result with the same measurements. None is a model inference, and all must be **verified against the live schema**.

- The success rate of 4.3% is below the 50% threshold. Determine from the section 4 breakdown whether most rejected operations were business rule rejections (level 2) or infrastructure failures (level 3); these have different implications.
- Most frequently recorded event (52 occurrences, level 2): [BR-05] 'OKO105' course does not belong to the student's department. Trace which step of the chain generated this event.

## 8. Measurement Limits and Validity Note

**This test ran on shadow tables.** All write operations took place in isolated tables prefixed with `dbo.YoraSim*` / `dbo.Yora*`; not a single row was written to the actual production tables (`DersSecimleri`, `Dersler`, `Ogrenciler`, `IslemLoglari` …).

**The shadow schema is not an exact copy of the live schema.** Index sets, table sizes, data distributions, and consequently query plans and statistics behavior **ARE NOT IDENTICAL**. Specific differences:

- Shadow tables have **no foreign keys (FK) to live tables**; isolation is intentional, but the cost of FK validation is also excluded from the measurement.
- `YoraSimDersler` has a CHECK constraint **absent** from the live `Dersler` table (`DoluKontenjan <= Kontenjan`).
- Shadow tables carry data for a single run; live-table row counts and cardinalities differ, which changes the optimizer's index selection.
- The shadow schema lacks `OrtakMi` and `BasariliDersKodlari` columns; the corresponding rule branches either behaved more strictly or did not run at all.

**Therefore, latency, bottleneck and index findings in this report must be revalidated when applied to the live schema.** None of the suggestions in section 7 should be implemented without repeating the measurement on the live schema.

Other simulated elements: virtual users are in-process threads, not actual HTTP sessions; course capacities are preset for scenarios. By contrast, concurrency, `UPDLOCK/HOLDLOCK` locks, atomic capacity `UPDATE`, deadlock retry, credit limit, timetable conflicts and measured durations are real.

**Metrics not measured in this run:** maximum queue depth. These metrics are shown as "—" throughout the report and were not used as the basis for any conclusion.

No records were dropped due to log queue overflow (0).

**Integrity evidence.** **CAUTION:** The before/after comparison detected a nonzero change in live-table measurements. This finding has not been concealed; review the difference table below.

```
| Live-table metric | Before/after difference |
| DersSecimleriSatirSayisi | 0 |
| DerslerDoluKontenjanToplami | 0 |
| IslemLoglariSatirSayisi | 12 |
```

## 9. Next Steps

1. Verify the index suggestions in section 7 on the live schema, with real data volumes and real query plans; do not use shadow measurements alone as justification.
2. Add the `KuyrukDerinligi` column to the `YoraMetrikOrnekleri` schema; queue behavior cannot currently be measured in the closing report.
3. Add the `BasariliDersKodlari` column to `YoraSimOgrenciler` and include [BR-32] in the simulation chain; this rule is currently not verified at all.

---

*This report was generated by the **LOCAL ANALYST** using rule-based processing of measured values only, without AI. Source: **local** · Generated: 2026-09-06 13:14:55Z · Duration: 17340 ms.*

*Reason for falling back to local generation: AI call failed (API): the model response was truncated at the token limit.*

---

**Generation model:** — · **Source:** LOCAL · **Generation time:** 17340 ms · **Generated (UTC):** 2026-09-06 13:14:55Z · Reason for local fallback: AI call failed (API): the model response was truncated at the token limit.

This report is a YORA interpretation, not a metric. Measurements were taken on shadow tables; findings must be revalidated on the live schema.

### ~~09.09.2026 09:14 · [YORA] YORA Sahne Akisi · 374 Users · 528 Operations/sec · LOCAL~~

## Run Details

**Run ID:** 1c07f9c9-f0c5-471f-84ac-ddadb6fbda0c

**Time (UTC):** 2026-09-09 06:13:41Z → 2026-09-09 06:14:37Z

**Total duration:** 55.3 sec

**Environment limits:** MaksimumEszamanli=550 · MaksimumDbEszamanli=120 · KumandaTavani=600 · MaxPoolSize=could not be read · SignalR TickHz=8

**Test code and description:** No scenario runs were recorded in this run.

## Integrity Evidence

Difference in live tables before/after the run (0 = no change): **DersSecimleri = 0**, **Dersler.DoluKontenjan total = 0**, IslemLoglari = 12. DersSecimleri and capacity values did not change — YORA did not write to live tables. The IslemLoglari difference consists of 2 audit records at the start/end of the run and REAL core audit records produced by the security scenarios (generated by the invoked code, not by YORA).

## Report Body

## YORA Closing Report

*Run `1c07f9c9-f0c5-471f-84ac-ddadb6fbda0c` — YORA Sahne Akisi*

## 1. Executive Summary

This report was generated using rules applied to measured telemetry for simulation run `1c07f9c9-f0c5-471f-84ac-ddadb6fbda0c`; it contains no free-form interpretation. Run duration: 55.3 sec, peak measured concurrency: 374, total operations: 6,653 (283 successful / 6,370 rejected), success rate: 4.2%.

Peak throughput: 528/sec, average latency: 11 ms, P95 latency: 23 ms, total measured deadlocks/timeouts: 0.

**CAUTION:** The before/after comparison detected a nonzero change in live-table measurements. This finding has not been concealed; review the difference table below.

Measurements were taken on shadow tables; see section 8 for validity limits.

## 2. Load Profile and Saturation Analysis

```
| Metric | Value |
| Peak concurrent virtual users | 374 |
| Average concurrent virtual users | 98.4 |
| Peak throughput | 528 /sec |
| Average throughput | 132.56 /sec |
| Total / successful / rejected operations | 6,653 / 283 / 6,370 |
| Success rate | 4.2% |
| Configured concurrency ceiling | 550 |
| Database gate capacity | 120 |
| Remote control ceiling | 600 |
| connectionString Max Pool Size | — |
```

Peak measured concurrency corresponds to 68% of the configured ceiling. The ceiling was not limiting in this run.

### Time-series trend

The run was divided into 12 equal windows (window averages, not the raw sample series).

```
| # | Avg. concurrency | Avg. TPS | Avg. latency (ms) | Samples |
| 1 | — | — | — | 0 |
| 2 | 30 | 29.25 | 17 | 4 |
| 3 | 50 | 69 | 10 | 4 |
| 4 | 50 | 69 | 7.2 | 5 |
| 5 | 50 | 68.2 | 6.2 | 5 |
| 6 | 55 | 71 | 7.8 | 4 |
| 7 | 169.6 | 208.2 | 10.6 | 5 |
| 8 | 271.75 | 356 | 22 | 4 |
| 9 | 321 | 432.2 | 12.2 | 5 |
| 10 | 68 | 127.8 | 6.7 | 5 |
| 11 | 0 | 0 | — | 4 |
| 12 | 0 | 0 | — | 5 |
```

## 3. Latency and Queue Behavior

```
| Metric | Value |
| Lowest per-second average latency | 5 ms |
| Average latency | 11 ms |
| P95 latency | 23 ms |
| P99 latency | 60 ms |
| Highest measured latency | 223 ms |
| Maximum queue depth | — |
| Peak CPU | 90.4% |
```

Latency values are calculated using the averages of per-second samples; because individual operation times are not persisted, these describe the distribution of per-second averages, not the operation-level distribution itself.

**Queue depth was not measured in this run:** the `YoraMetrikOrnekleri` schema has no `KuyrukDerinligi` column; the value is carried only in the live RAM/SignalR stream and is not included in the closing series. This does **not** mean that the queue did not build up; it means that it was not measured.

P95 latency: 23 ms; measured peak: 223 ms. The value is below the 500 ms threshold.

## 4. Concurrency and Locking Findings

Total measured deadlocks/timeouts: **0**. This count is cumulative and also includes operations that exhausted their retries.

Requests rejected by the atomic capacity boundary (`UPDATE ... WHERE DoluKontenjan < Kontenjan`) under [BR-08]: **1**. Duplicate selection rejections [BR-04]: **5**.

### Business rule rejection distribution

```
| Rule | Count |
| BR-05 | 6346 |
| SQLI | 32 |
| BR-07 | 18 |
| BR-04 | 5 |
| BR-06 | 4 |
| BR-08 | 1 |
| BR-31 | 1 |
| BR-30 | 1 |
| BR-21 | 1 |
```

The atomic boundary worked: 1 request was rejected once the course reached capacity because the condition and `UPDATE` are in the same statement. This is measured evidence that the conditional update closed the TOCTOU vulnerability.

## 5. Business Rule Verification Results

No scenario runs were recorded in this run. The business rule rejection distribution above comes from the untargeted load generator; no scenario-based verification was performed.

## 6. Security Layer Observations

```
| Metric | Value |
| Rejected attacks/unauthorized access attempts | 35 |
| Live `IslemLoglari` records generated by the core | — |
```

```
| Type | Count |
| SQL_ENJEKSIYON | 32 |
| IDOR_DENEMESI | 3 |
```

The `IslemLoglari` entries were not generated by YORA; they originated from the invoked live core code's own audit calls. YORA only reads this table.

This section describes only the behavior measured during this run; it does not make a judgment about the system's overall security status.

## 7. Bottleneck Findings and Optimization Suggestions

The following items are rule-based: thresholds are defined in code and produce the same result with the same measurements. None is a model inference, and all must be **verified against the live schema**.

- The success rate of 4.2% is below the 50% threshold. Determine from the section 4 breakdown whether most rejected operations were business rule rejections (level 2) or infrastructure failures (level 3); these have different implications.
- Most frequently recorded event (39 occurrences, level 2): [BR-05] 'MAK407' course does not belong to the student's department. Trace which step of the chain generated this event.

## 8. Measurement Limits and Validity Note

**This test ran on shadow tables.** All write operations took place in isolated tables prefixed with `dbo.YoraSim*` / `dbo.Yora*`; not a single row was written to the actual production tables (`DersSecimleri`, `Dersler`, `Ogrenciler`, `IslemLoglari` …).

**The shadow schema is not an exact copy of the live schema.** Index sets, table sizes, data distributions, and consequently query plans and statistics behavior **ARE NOT IDENTICAL**. Specific differences:

- Shadow tables have **no foreign keys (FK) to live tables**; isolation is intentional, but the cost of FK validation is also excluded from the measurement.
- `YoraSimDersler` has a CHECK constraint **absent** from the live `Dersler` table (`DoluKontenjan <= Kontenjan`).
- Shadow tables carry data for a single run; live-table row counts and cardinalities differ, which changes the optimizer's index selection.
- The shadow schema lacks `OrtakMi` and `BasariliDersKodlari` columns; the corresponding rule branches either behaved more strictly or did not run at all.

**Therefore, latency, bottleneck and index findings in this report must be revalidated when applied to the live schema.** None of the suggestions in section 7 should be implemented without repeating the measurement on the live schema.

Other simulated elements: virtual users are in-process threads, not actual HTTP sessions; course capacities are preset for scenarios. By contrast, concurrency, `UPDLOCK/HOLDLOCK` locks, atomic capacity `UPDATE`, deadlock retry, credit limit, timetable conflicts and measured durations are real.

**Metrics not measured in this run:** maximum queue depth. These metrics are shown as "—" throughout the report and were not used as the basis for any conclusion.

No records were dropped due to log queue overflow (0).

**Integrity evidence.** **CAUTION:** The before/after comparison detected a nonzero change in live-table measurements. This finding has not been concealed; review the difference table below.

```
| Live-table metric | Before/after difference |
| DersSecimleriSatirSayisi | 0 |
| DerslerDoluKontenjanToplami | 0 |
| IslemLoglariSatirSayisi | 12 |
```

## 9. Next Steps

1. Verify the index suggestions in section 7 on the live schema, with real data volumes and real query plans; do not use shadow measurements alone as justification.
2. Add the `KuyrukDerinligi` column to the `YoraMetrikOrnekleri` schema; queue behavior cannot currently be measured in the closing report.
3. Add the `BasariliDersKodlari` column to `YoraSimOgrenciler` and include [BR-32] in the simulation chain; this rule is currently not verified at all.

---

*This report was generated by the **LOCAL ANALYST** using rule-based processing of measured values only, without AI. Source: **local** · Generated: 2026-09-09 06:15:14Z · Duration: 17139 ms.*

*Reason for falling back to local generation: The AI response did not match the expected report format (length/heading check).*

---

**Generation model:** — · **Source:** LOCAL · **Generation time:** 17139 ms · **Generated (UTC):** 2026-09-09 06:15:14Z · Reason for local fallback: The AI response did not match the expected report format (length/heading check).

This report is a YORA interpretation, not a metric. Measurements were taken on shadow tables; findings must be revalidated on the live schema.

### 05.12.2026 14:38 · [YORA] YORA Sahne Akisi · 550 Users · 787 Operations/sec · LOCAL

## Run Details

**Run ID:** 2c652b08-e185-4d97-a3a9-6ff82e555448

**Time (UTC):** 2026-12-05 11:35:50Z → 2026-12-05 11:38:55Z

**Total duration:** 185 sec

**Environment limits:** MaksimumEszamanli=550 · MaksimumDbEszamanli=120 · KumandaTavani=600 · MaxPoolSize=could not be read · SignalR TickHz=8

**Test code and description:** No scenario runs were recorded in this run.

## Integrity Evidence

Difference in live tables before/after the run (0 = no change): **DersSecimleri = 0**, **Dersler.DoluKontenjan total = 0**, IslemLoglari = 12. DersSecimleri and capacity values did not change — YORA did not write to live tables. The IslemLoglari difference consists of 2 audit records at the start/end of the run and REAL core audit records produced by the security scenarios (generated by the invoked code, not by YORA).

## Report Body

## YORA Closing Report

*Run `2c652b08-e185-4d97-a3a9-6ff82e555448` — YORA Sahne Akisi*

## 1. Executive Summary

Rules generated this report from measured telemetry for simulation run `2c652b08-e185-4d97-a3a9-6ff82e555448`. Run time: 185 sec. Peak concurrency: 550. Total operations: 24,527 (852 succeeded / 23,675 rejected). Success rate: 3.5%.

Peak throughput: 787/sec. Average latency: 7 ms. P95 latency: 16 ms. Total measured deadlocks or timeouts: 0.

**CAUTION:** The before-and-after comparison detected a nonzero difference in the live-table measurements. Review the differences below.

Measurements use shadow tables. See section 8 for validity limits.

## 2. Load Profile and Saturation Analysis

```
| Metric | Value |
| Peak concurrent virtual users | 550 |
| Average concurrent virtual users | 95.36 |
| Peak throughput | 787 /sec |
| Average throughput | 131.92 /sec |
| Total / successful / rejected operations | 24,527 / 852 / 23,675 |
| Success rate | 3.5% |
| Configured concurrency ceiling | 550 |
| Database gate capacity | 120 |
| Remote control ceiling | 600 |
| connectionString Max Pool Size | — |
```

Peak measured concurrency reached 100% of the configured ceiling. Latency may include the tool’s own capacity limit because the run approached the ceiling. Repeat the measurements with a higher ceiling.

### Time-series trend

The run was divided into 12 equal windows. Values are window averages.

```
| # | Avg. concurrency | Avg. TPS | Avg. latency (ms) | Samples |
| 1 | 44.67 | 59.6 | 4.7 | 15 |
| 2 | 40 | 57.87 | 5.1 | 15 |
| 3 | 0 | 0 | — | 15 |
| 4 | 129.81 | 161.44 | 4.2 | 16 |
| 5 | 338.6 | 461.73 | 5.3 | 15 |
| 6 | 528.33 | 723.6 | 12.3 | 15 |
| 7 | 73.33 | 134.47 | 21.7 | 15 |
| 8 | 0 | 0 | — | 16 |
| 9 | 0 | 0 | — | 15 |
| 10 | 0 | 0 | — | 15 |
| 11 | 0 | 0 | — | 15 |
| 12 | 0 | 0 | — | 16 |
```

## 3. Latency and Queue Behavior

```
| Metric | Value |
| Lowest per-second average latency | 3 ms |
| Average latency | 7 ms |
| P95 latency | 16 ms |
| P99 latency | 58 ms |
| Highest measured latency | 215 ms |
| Maximum queue depth | — |
| Peak CPU | 94.2% |
```

Latency statistics are calculated from per-second averages. Individual operation times are not persisted, so the distribution describes those per-second averages.

**Queue depth was not measured for this run.** The `YoraMetrikOrnekleri` schema has no `KuyrukDerinligi` column. Queue depth is only available in RAM and SignalR and is absent from the closing series. This leaves any queue buildup unmeasured.

P95 latency: 16 ms; measured peak: 215 ms. The configured threshold is 500 ms and was not met.

## 4. Concurrency and Locking Findings

Total measured deadlocks or timeouts: **0**. This cumulative count includes operations that exhausted their retries.

Requests rejected by the atomic capacity limit (`UPDATE ... WHERE DoluKontenjan < Kontenjan`) under [BR-08]: **4**. Duplicate selections rejected under [BR-04]: **149**.

### Business rule rejections

```
| Rule | Count |
| BR-05 | 23363 |
| BR-04 | 149 |
| BR-07 | 128 |
| BR-06 | 34 |
| SQLI | 32 |
| BR-08 | 4 |
| BR-31 | 1 |
| BR-30 | 1 |
| BR-21 | 1 |
```

The atomic limit was effective: 4 requests were rejected after capacity was reached because the condition and `UPDATE` are in the same statement. The measurements show that conditional updates prevented the time-of-check/time-of-use race.

## 5. Business Rule Verification Results

No scenario runs were recorded. The business-rule rejections above came from the untargeted load generator. No scenario-specific verification was performed.

## 6. Security Layer Observations

```
| Metric | Value |
| Rejected attacks or unauthorized attempts | 35 |
| Live `IslemLoglari` records created by the core application | — |
```

```
| Type | Count |
| SQL_ENJEKSIYON | 32 |
| IDOR_DENEMESI | 3 |
```

The live core code created these `IslemLoglari` entries through its own audit calls. YORA only reads this table.

These observations describe behavior measured in this run. They do not assess the system’s overall security.

## 7. Bottleneck Findings and Optimization Suggestions

These findings use thresholds defined in code and are reproducible with the same measurements. Each is rule-based and requires **verification against the live schema**.

- The success rate is 3.5%, below the threshold of 50%. Use the section 4 breakdown to determine whether business-rule rejections (level 2) or infrastructure failures (level 3) dominate. These outcomes have different implications.
- Most frequent event (109 occurrences, level 2): [BR-05] 'MAT407' dersi ogrencinin bolumune ait degil. Identify which step produced this event.

## 8. Measurement Limits and Validity

**This test ran on shadow tables.** All writes were made to isolated tables prefixed with `dbo.YoraSim*` or `dbo.Yora*`. The test wrote no rows to live tables such as `DersSecimleri`, `Dersler`, `Ogrenciler` or `IslemLoglari`.

**The shadow and live schemas differ.** They have different indexes, table sizes and data distributions, which affect query plans and statistics. Specific differences include:

- The shadow tables have no foreign keys to live tables. Isolation is intentional, so the measurements exclude foreign-key validation costs.
- `YoraSimDersler` has a CHECK constraint absent from the live `Dersler` table (`DoluKontenjan <= Kontenjan`).
- Shadow tables contain a single run. The live tables have different row counts and cardinalities, which affects index selection.
- The shadow schema lacks the `OrtakMi` and `BasariliDersKodlari` columns. The associated rule branches either behaved more strictly or did not run.

**Revalidate the latency, bottleneck and index findings against the live schema.** Repeat the measurements on the live schema before applying any suggestion in section 7.

Virtual users were in-process threads. Scenarios used preset course capacity. The tests exercised concurrency, `UPDLOCK/HOLDLOCK` locks, atomic capacity `UPDATE` statements, deadlock retry, credit limits and schedule conflicts, and measured elapsed times.

**Metrics unavailable for this run:** maximum queue depth. This report marks those metrics with "—" and draws no findings from them.

The log queue dropped no records (0).

**Integrity evidence.** **CAUTION:** The before-and-after comparison detected a nonzero difference in the live-table measurements. Review the differences below.

```
| Live-table metric | Before/after difference |
| DersSecimleriSatirSayisi | 0 |
| DerslerDoluKontenjanToplami | 0 |
| IslemLoglariSatirSayisi | 12 |
```

## 9. Next Steps

1. Verify the section 7 index suggestions on the live schema using actual data volumes and query plans, with separate measurements from those on the shadow schema.
2. Add `KuyrukDerinligi` to `YoraMetrikOrnekleri` to make queue behavior measurable in the closing report.
3. Add `BasariliDersKodlari` to `YoraSimOgrenciler` and include [BR-32] in the simulation so it can be verified.

---

*The **local analyst** generated this rule-based report using measured values. Source: **local** · Generated: 2026-12-05 11:38:56Z · Time: 21711 ms.*

*Reason for using the local analyst: The AI response did not match the required report format.*

---

**Generation model:** — · **Source:** LOCAL · **Generation time:** 21711 ms · **Generated (UTC):** 2026-12-05 11:38:56Z · Reason for local fallback: The AI response did not match the required report format.

This report is a YORA interpretation, not a metric. Measurements were taken on shadow tables; findings must be revalidated on the live schema.