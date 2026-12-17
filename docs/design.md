# Software Design

This document covers the Reporting Dashboard's architecture, the main design models, the major design decisions and why I made them, and the design patterns I used. Requirement IDs (FR1–FR16, NFR1–NFR10) refer to the project's functional and non-functional requirements. [Requirement-to-Test Traceability](test-traceability.md) shows how each one is tested.

## 1. Design Goals

Four goals drove the design. They come from the problem statement and the requirements:

| Goal | Why it matters | Requirements |
| :-- | :-- | :-- |
| Secure by default | The main problem with the legacy reports is that anyone with a URL can open a sensitive report. | FR5, NFR1–NFR5 |
| Easy to extend | The project is a framework. A developer should be able to add reports without changing its core. | NFR8, NFR9 |
| One source of report logic | In the legacy system, different reports calculated the same numbers differently. | FR6–FR9, FR12, FR16 |
| No recurring license costs | Paid tools such as Power BI become expensive as more people need access. | Project scope |

## 2. Architecture

The application is an ASP.NET Core web application (.NET 9) built with Blazor. Pages are rendered on the server and sent to the browser as finished HTML. The application stores its data in a SQLite database through Entity Framework Core.

The code is split into three layers. Each layer only depends on the layer below it.

| Layer | Folder | Contents | Responsibility |
| :-- | :-- | :-- | :-- |
| Presentation | `src/Components`, `src/Program.cs` | Pages (Home, Reports, About and the three report pages), shared components (`BarChart`, `SummaryCards`, `ViewAsSelector`, `NavMenu`) and three HTTP endpoints (`/view-as`, `/reports/{id}/pdf`, `/reports/{id}/excel`) | Showing pages to the user, switching users, and returning export files. |
| Application logic | `src/Services`, `src/Reports` | `ActiveUserService`; `ReportSummary`, `ReportChart` and `ReportTable`; `IReportExport`, `ReportPdf` and `ReportExcel` | Who the active user is and what they may see, plus every report calculation and file export. |
| Data | `src/Data` | `ApplicationDbContext`; `Role`, `User`, `Report`, `ReportPermission`, `SalesRecord` and `ExpenseRecord`; sample data and migrations | Storing and loading data in the SQLite database. |

A request flows from the browser to a page or endpoint, which calls the application logic layer, which reads the database through `ApplicationDbContext`. Pages and endpoints never decide access themselves. They always ask `ActiveUserService`.

`Program.cs` is where the parts are connected. It registers each service with ASP.NET Core's dependency injection container, creates or updates the database when the application starts, and maps the endpoints.

### Data model

| Table | Key | Fields | Purpose |
| :-- | :-- | :-- | :-- |
| `Role` | `RoleId` | `RoleName` | Employee, Manager or Executive. |
| `User` | `UserId` | `Name`, `RoleId` | A sample user. Each user has one role. |
| `Report` | `ReportId` | `Title`, `Description`, `Category`, `PagePath` | A report and the page that shows it. |
| `ReportPermission` | `RoleId` + `ReportId` | — | Grants one role access to one report. |
| `SalesRecord` | `SalesRecordId` | `Month`, `Region`, `Amount` | Sample sales data. |
| `ExpenseRecord` | `ExpenseRecordId` | `Month`, `Department`, `Amount` | Sample expense data. |

Access is granted to a role, not to a person. `ReportPermission` is a join table whose key is the combination of `RoleId` and `ReportId`, so a role cannot be given the same report twice.

The sample data is seeded in `ApplicationDbContext.OnModelCreating`:

- Roles: Employee, Manager and Executive.
- Users: Jordan Lee and Sam Patel (Employees), Taylor Brooks (Manager), Morgan Reyes (Executive).
- Reports: Regional Sales, Department Expenses and Profit Overview.
- Data: twelve months of sales for four regions, and twelve months of expenses for four departments.

## 3. Design Models

The design models are in the [artifacts](../artifacts) folder. I made them as the design developed, so the earliest ones show ideas that changed later. Each section below says how the model relates to the final code.

### 3.1 CRC cards and rough class diagram (early analysis)

![Simple CRC cards for User, Role and Report](../artifacts/simple_crc_cards.png)

![Rough class diagram of User, Role and Report](../artifacts/rough_class_diagram.png)

These were my first models. They identified the three main classes and what each one is responsible for. User knows its display name and role. Role decides which reports it grants access to. Report knows its title, description and category.

In this early design, `Report` also loaded its own data, rendered itself and exported itself to PDF (`GetData()`, `Render()`, `ExportToPDF()`). The final design moved those responsibilities into separate classes:

- `ActiveUserService` handles the active user and permission checks.
- The `IReportExport` classes build each report's table.
- `ReportPdf` and `ReportExcel` create the files.
- `BarChart` draws the charts.

This keeps `Report` a simple data record and gives each class one job, which made the exports and charts reusable across all reports (see D7 and D8). `Role.HasAccessTo` stayed exactly where these models put it.

### 3.2 Class diagram: users and roles

![Class diagram of ActiveUserService, User and Role, with method contracts](../artifacts/class_diagram_1.png)

This diagram shows the classes behind role-based access, and it matches the final code. `ActiveUserService` tracks zero or one active `User`. Each user is assigned one `Role`, and a role can have many users.

The notes give each method's preconditions and postconditions. For example, `Role.HasAccessTo` requires that the report is not null and the permissions are loaded, and it promises to return true only if one of the role's permissions matches the report. `RoleTests` checks this contract directly.

### 3.3 Class diagram: PDF export

![Class diagram of IReportExport, RegionalSalesExport and ReportPdf, with method contracts](../artifacts/class_diagram_2.png)

This diagram shows the Strategy pattern used for exports (section 5). `IReportExport` is the interface. `RegionalSalesExport` is one implementation, and `DepartmentExpensesExport` and `ProfitOverviewExport` follow the same shape. `ReportPdf` uses the table that an export builds.

One difference from the final code is that the diagram shows `ReportPdf.Generate(report, table, exportedBy)`. The PDF was later improved to also include the summary numbers and chart, so the final method also takes the summary, the chart and the chart's SVG. Excel export (`ReportExcel`) was added after this diagram and uses the same `ReportTable`.

### 3.4 Object diagrams

![Object diagrams showing example objects for User, Role, ActiveUserService, IReportExport, RegionalSalesExport and ReportPdf](../artifacts/object_diagrams.png)

The object diagrams show the classes with real values from the sample data. For example, Taylor Brooks is a Manager who can view Regional Sales and Department Expenses, and the Regional Sales export's January row adds up to $110,000, which is the same calculation one of the `ReportTotalsTests` checks.

### 3.5 Activity diagrams

![Activity diagram: viewing a role-restricted report](../artifacts/activity_diagram_1.png)

![Activity diagram: exporting a report to a PDF](../artifacts/activity_diagram_2.png)

Viewing a role-restricted report: the system checks the role's permission before loading the report's data. If the role isn't authorized, the user gets an access denied message and no data is loaded. This is decision D4 (section 4).

Exporting a report to a PDF: the system checks permission again before generating the PDF, because the export link could be typed in directly. If the PDF can't be generated, the user sees an error message (FR15). The final code follows the same steps and also returns "not found" for a report that doesn't exist.

### 3.6 Sequence and state machine diagrams (early design)

![Sequence diagram of viewing a report (early design)](../artifacts/sequence_diagram.png)

![State machine diagram of a report view (early design)](../artifacts/state_machine_diagram.png)

These two diagrams are from an early design that planned to refresh an open report automatically at a set interval. The state machine shows a report view moving between Loading, Current, Refreshing and Stale. I later dropped automatic refresh from the scope, so the final application loads a report's data once, when the page is opened.

The main flow in the sequence diagram did carry into the final design: the page asks for authorization first and only loads the report's data if the user is allowed. The names changed in the code. For example, the diagram's authorization service became `ActiveUserService.CanViewAsync()`.

## 4. Major Design Decisions

### D1. Blazor on ASP.NET Core with server-side rendering

Decision: Build the whole application in C# with Blazor. Pages are rendered on the server and sent as HTML.

Alternatives considered: A JavaScript front end such as React with a separate API, or a paid reporting tool.

Why:
- Report data and permission checks stay on the server. The browser only receives the HTML for reports the user is allowed to see, so there is no client-side data to protect (NFR1).
- One language and one project, instead of a separate front end and API, suits a one-person team with a fixed semester schedule.
- ASP.NET Core is free and open source, which meets the "no recurring license costs" goal.

Trade-off: The template's support for interactive components is still registered, but the pages don't use it. This keeps pages simple, but anything interactive (switching users) has to be a normal form post.

### D2. SQLite with Entity Framework Core, created automatically

Decision: Store everything in a single SQLite file. Entity Framework Core migrations create and seed it when the application starts (NFR10).

Alternatives considered: SQL Server or PostgreSQL.

Why: SQLite needs no database server, so anyone can clone the repository and run it with one command. Entity Framework Core hides the database behind `ApplicationDbContext`, so switching to the company's database later mostly means changing the provider and the connection string.

Trade-off: SQLite cannot sort or sum `decimal` values, so report totals are calculated in memory after loading the records. This is fine for twelve months of sample data but would need to change for large datasets (see section 7).

### D3. Permissions are data, granted to roles

Decision: Store which role can see which report in the `ReportPermission` table, and put the check in one method, `Role.HasAccessTo(report)`.

Alternatives considered: Checking role names in code on each page (for example, "if role is Executive"), or granting reports to individual users.

Why:
- Changing who can see a report is a database change, not a code change, and a new report is listed as soon as its record and permissions are added (NFR8).
- Granting access to roles instead of people matches how companies already organize access. A new employee only needs a role.
- There is one place where access is decided, so every page and export applies the same rule. This addresses the legacy problem of inconsistent logic.

### D4. Check permission on the server at every entry point, before loading data

Decision: Every report page and both export endpoints call `ActiveUserService.CanViewAsync` before loading anything. If no valid user is selected, the active user defaults to the least-privileged Employee (NFR4).

Why: This is the most important security requirement. Hiding a link isn't real security, because the legacy problem was people opening a report by URL. Checking at each entry point means typing a page or export URL directly still gets an "Access denied" page or a 403 (NFR2, NFR3). Defaulting to the lowest role means a missing or invalid cookie can only ever reduce access.

Evidence: `ReportAccessTests`, `ViewAsTests` and `RoleTests` check this for every role, page and export.

### D5. A "View as" selector instead of a login, for the demonstration

Decision: Replace login with a "View as" dropdown that saves the chosen sample user in a cookie (FR1, FR2).

Why: The point of the project is to show role-based access. Switching users in one click shows what each role can and can't see, which would be slow with separate logins. I still made sure the form is safe:
- It is protected by an anti-forgery token (NFR5).
- It only redirects back to pages inside the application, which prevents an "open redirect" to another website.
- The cookie is `HttpOnly`, so scripts in the page cannot read it.

Trade-off: Anyone can choose any role, so this is not suitable for real use. In production it would be replaced with the company's login (section 7). I left the template's ASP.NET Core Identity code in place for that reason. It isn't linked in the menu anymore, and removing it close to the deadline could have broken working code.

### D6. Report page paths are stored in the database

Decision: Each `Report` record stores its own `PagePath`. The Home and Reports pages build their links from the database.

Why: The Home and Reports pages never need to change when a report is added (NFR8). A report without a page yet is listed as "Coming soon."

### D7. One shared chart component that draws SVG on the server

Decision: Draw all charts with one Blazor component, `BarChart`, which outputs SVG. It supports stacked bars, grouped bars and a line over the bars. Hovering shows the exact value using the SVG `<title>` element (FR10).

Alternatives considered: A JavaScript charting library.

Why:
- No extra JavaScript or third-party library is needed, and the chart works without client-side code.
- All three reports use the same component (NFR9), so they look consistent and a new report gets a chart without new chart code.
- Because the chart is plain SVG, `ReportChart.RenderSvgAsync` can render the same component outside a page and place it in the PDF. The PDF chart always matches the one on screen (FR12).

### D8. Exports use a shared interface and free libraries

Decision: Each report implements `IReportExport`, which builds a `ReportTable`. The PDF and Excel endpoints look up the right implementation by report ID. PDFs are created with QuestPDF and Excel files with ClosedXML.

Why:
- The export endpoints don't need to know about individual reports. Adding an export for a new report means writing one small class and registering it in `Program.cs`.
- The PDF and the Excel file use the same `ReportTable`, so their numbers always match.
- ClosedXML stores amounts as real numbers, so people can keep working with them in Excel (FR16).
- Both libraries are free. QuestPDF's Community license is free for small companies, but larger companies would need a paid license (section 7).

### D9. Short-lived database contexts from a factory

Decision: Register the database with `AddDbContextFactory`. Each page, service method and endpoint creates its own context and disposes of it when finished.

Why: Microsoft recommends this for Blazor because components can live longer than a single database operation. It also means each permission check reads current data. The tests use it too: `TestApp` points the factory at a temporary database, so tests never touch the real one.

## 5. Design Patterns

| Pattern | Where | Why it was used |
| :-- | :-- | :-- |
| Strategy | `IReportExport` with `RegionalSalesExport`, `DepartmentExpensesExport` and `ProfitOverviewExport` | Each report has its own way of building a table, but the PDF and Excel endpoints treat them all the same. A new report adds a new strategy without changing the endpoints. |
| Dependency Injection | `Program.cs` registers services; pages use `@inject` and endpoints receive services as parameters | Classes ask for what they need instead of creating it, which keeps them loosely coupled. The export endpoints receive every registered `IReportExport` without knowing the concrete classes. The tests swap in a temporary database without changing any application code. |
| Factory | `IDbContextFactory<ApplicationDbContext>`; the static `BuildAsync` methods on `ReportChart` and `ReportSummary`; `ReportTable.Pivot` | Creating these objects involves several steps. Putting those steps in one method keeps callers simple and makes sure the objects are always built the same way. |
| Service layer / Facade | `ActiveUserService` | Pages and endpoints call one simple method, `CanViewAsync(report)`, without knowing about cookies, the default user or database queries. |
| Information Expert (GRASP) | `Role.HasAccessTo(report)` | The role holds the permissions, so the role is the class that decides access. The rule is in one place and can be unit-tested without the rest of the application (`RoleTests`). |
| Reusable components | `BarChart`, `SummaryCards`, `ViewAsSelector` | Each piece of UI is written once and used everywhere, so the reports stay consistent (NFR9). |

## 6. How to Add a New Report

Adding a report takes four steps:

1. Database: add a `Report` record (title, description, category, page path) and `ReportPermission` records for the roles that may see it. It now appears on the Home and Reports pages for those roles.
2. Page: add a Razor page that checks `CanViewAsync` before loading data. The existing report pages can be used as a template.
3. Chart and summary: add a case for the new report to `ReportChart.BuildAsync` and `ReportSummary.BuildAsync`.
4. Exports: add an `IReportExport` class and register it in `Program.cs`. PDF and Excel export then work automatically.

`NewReportTests` checks step 1: a report added only to the database is listed for permitted roles and hidden from others.

## 7. Limitations and Trade-offs

These are the known weaknesses of the current design, why they're there, and how each one could be fixed.

| Limitation | Reason | How it could be improved |
| :-- | :-- | :-- |
| "View as" lets anyone choose any role. | It is there to demonstrate role-based access. | Replace it with the company's login. Each person would be assigned a role, and `ActiveUserService` would read the role from the logged-in account instead of a cookie. |
| Totals are calculated in memory. | SQLite cannot sum `decimal` values. | With a production database, move the sums into database queries. |
| Each report page builds its own table, separate from the `ReportTable` used by exports. | The pages were built before the exports existed. | Have the pages display the same `ReportTable`, so there is only one version of each table. |
| `ReportChart` and `ReportSummary` choose a report by ID with a `switch`. | Simple and easy to follow with three reports. | Move the chart and summary into each report's strategy class, so adding a report never changes existing code (open/closed principle). |
| Unused Identity template code remains. | Removing it close to the deadline risked breaking working code. | Remove it, or reuse it when a real login is added. |
| Reports use sample data. | The project is a framework demonstration. | Read report data from the company's database through a separate read-only connection, keeping roles and permissions in the application's own database. |
| QuestPDF needs a paid license for larger companies. | It was the best free option I found for this project. | Check the company's size against the license terms, or switch PDF libraries. |
