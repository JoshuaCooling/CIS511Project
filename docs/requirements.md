# Software Requirements Specification

This document lists what the Reporting Dashboard has to do (functional requirements) and the qualities it needs to have (non-functional requirements). It also has the requirement models, and it traces each requirement to the models, the design and the tests.

Related documents:
- [Software Design](design.md): how the requirements are met.
- [Requirement-to-Test Traceability](test-traceability.md): the tests that check each requirement.

## 1. Introduction

### 1.1 Purpose

Companies need to share reports with specific people in different departments. The legacy reporting system has no role-based access, so anyone who finds a report's URL can open it. Its business logic is spread across separate reports, so reports on the same subject can disagree. Paid tools such as Power BI solve this, but their license costs grow with every user. The Reporting Dashboard is a framework that provides role-based access, a modern interface and one place for report logic, with no recurring license costs.

### 1.2 Scope

In scope:
- Role-based access to reports, demonstrated with sample users and a "View as" selector.
- Three sample reports (Regional Sales, Department Expenses and Profit Overview), each with key numbers, a chart and a table.
- Exporting reports to PDF and Excel.
- A framework that lets a developer add new reports.

Out of scope:
- A real login. The "View as" selector stands in for one in the demonstration.
- A connection to a live company database. The reports use sample data.
- A user interface for creating reports or managing permissions.
- Sending reports automatically.

### 1.3 Users and stakeholders

| Stakeholder | Role in the system | What they need |
| :-- | :-- | :-- |
| Employee | Views reports | Regional Sales only |
| Manager | Views reports | Regional Sales and Department Expenses |
| Executive | Views reports | All three reports, including Profit Overview |
| Developer | Adds and maintains reports | A simple, repeatable way to add a report and set who can see it |
| Company management | Decides who sees what | Confidence that sensitive reports stay private, with no recurring license costs |

### 1.4 Definitions

| Term | Meaning |
| :-- | :-- |
| Active user | The sample user currently chosen in the "View as" selector. In real use this would be the logged-in employee. |
| Role | Employee, Manager or Executive. Access is granted to roles, not to individual people. |
| Permission | A record that allows one role to view one report. |
| Report | A page of business data with summary numbers, a chart and a table. |

### 1.5 Assumptions and constraints

- The "View as" selector is only for demonstrating the project. In real use, employees would log in and only see the reports they are allowed to view.
- Time limits are measured using the sample data with the application running locally.
- The application must run on free software, so it adds no license costs.
- The application must run on a developer's computer with only the .NET 9 SDK installed.

## 2. Functional Requirements

### Role simulation and report access

| ID | Requirement |
| :-: | :-- |
| FR1 | The system shall provide a "View as" selector that switches the active user without a login, for demonstration purposes. |
| FR2 | The system shall remember the active user when moving between pages. |
| FR3 | The system shall list only the reports that the active user's role is permitted to view on the Home and Reports pages. |
| FR4 | The system shall show the title, description, and category of each report on the Reports page. |
| FR5 | The system shall show an access denied message when the active user's role is not permitted to view a report. |

### Report viewing

| ID | Requirement |
| :-: | :-- |
| FR6 | The system shall show monthly sales by region in the Regional Sales report. |
| FR7 | The system shall show monthly expenses by department in the Department Expenses report. |
| FR8 | The system shall show monthly sales, expenses, and profit in the Profit Overview report. |
| FR9 | The system shall display each report with summary numbers, a chart, and a table with totals. |
| FR10 | The system shall show the exact dollar amount when a user hovers over a bar or point on a chart. |

### Report export

| ID | Requirement |
| :-: | :-- |
| FR11 | The system shall provide an "Export to PDF" button on each report. |
| FR12 | The system shall include the report's title, description, summary numbers, chart, and table in the PDF. |
| FR13 | The system shall include the export date and the name of the active user in the PDF. |
| FR14 | The system shall name the PDF file using the report's title and the export date. |
| FR15 | The system shall return an error message if the PDF cannot be created. |
| FR16 | The system shall provide an "Export to Excel" button on each report that downloads the report's table, with the amounts saved as numbers. |

## 3. Non-Functional Requirements

### Security

| ID | Requirement |
| :-: | :-- |
| NFR1 | The system shall check the active user's role on the server before loading a report's data. |
| NFR2 | The system shall block a restricted report when its page URL is entered directly. |
| NFR3 | The system shall block the PDF or Excel export of a restricted report when its export URL is entered directly. |
| NFR4 | The system shall default to a user with the Employee role when no valid user is selected. |
| NFR5 | The system shall reject a request to switch users that does not come from the application's own form. |

### Performance

| ID | Requirement |
| :-: | :-- |
| NFR6 | The system shall display a selected report within 3 seconds. |
| NFR7 | The system shall start downloading a PDF within 5 seconds of selecting "Export to PDF". |

### Extensibility and maintainability

| ID | Requirement |
| :-: | :-- |
| NFR8 | The system shall list a new report after its record and permissions are added to the database, without changes to the Reports page. |
| NFR9 | The system shall use one shared chart component for all reports. |

### Deployability

| ID | Requirement |
| :-: | :-- |
| NFR10 | The system shall create its database and sample data automatically the first time it runs. |

## 4. How the Requirements Changed

I wrote the first requirements in my project proposal. As I built the application, I made them more specific so they could be tested.

| | Proposal | Final version |
| :-- | :-: | :-: |
| Functional requirements | 7 | 16 |
| Non-functional requirements | 5 | 10 |

### Proposal requirements and where they ended up

| Proposal requirement | Final result | Status |
| :-- | :-- | :-- |
| User login with a username and password. | Replaced by the "View as" selector (FR1, FR2). A real login is now out of scope (section 1.2). | Changed |
| Each user is assigned one or more roles. | Each sample user has exactly one role. | Changed |
| Users have access to specific reports based on their roles. | FR3, FR5, NFR1–NFR3. | Met |
| Three example reports (sales, purchasing and production). | Regional Sales, Department Expenses and Profit Overview (FR6–FR8). | Changed |
| Users can apply basic filters to reports. | Not built. Listed as future work. | Not met |
| Users can export the reports as PDFs. | FR11–FR15. Excel export was added (FR16). | Met and extended |
| Developers can add a report without changing the login, navigation or other existing reports. | NFR8. See the design document's section on adding a report. | Met |
| Security: users cannot access reports outside their role's access. | NFR1–NFR5. | Met |
| Performance: reports load in under three seconds. | NFR6. A PDF time limit was added (NFR7). | Met |
| Maintainability: shared business logic is covered by unit tests. | Covered by the test suite (see [Requirement-to-Test Traceability](test-traceability.md)). It is not a numbered requirement in the final list. | Met |
| Cost: no components require licensing. | All components are free. QuestPDF's Community license is free only for smaller companies (section 1.5 and the design document's limitations). | Partly met |
| Deployment: deployable to a single internal company server. | One application with one SQLite database file, created on first run (NFR10). | Met |

Most of the growth came from splitting broad requirements into ones I could test. For example, "users have access to specific reports based on their roles" became FR3, FR5, NFR1, NFR2 and NFR3. The feedback on my proposal asked for access to be enforced on the server for viewing and PDF export, with tests to prove it, which is what NFR1–NFR3 cover. I also added NFR4 and NFR5 to protect the "View as" selector, and charts with hover values and Excel export as the reports improved. An early design refreshed open reports automatically, but I dropped that, so reports load their data once when the page opens.

## 5. Requirement Models

### 5.1 Use case: viewing a role-restricted report

![Use case diagram: viewing a role-restricted report](../artifacts/use_case_1.png)

| Use case | Actor's goal | Main flow | Alternate flow | Requirements |
| :-- | :-- | :-- | :-- | :-- |
| Switch Active User | See the dashboard as a different user | 1. Choose a user in "View as". 2. The system saves the choice and returns to the same page, now shown as that user. | No valid user saved: the system uses an Employee (NFR4). | FR1, FR2, NFR4, NFR5 |
| Browse Available Reports | Find a report to open | 1. Open Home or Reports. 2. The system lists only the reports the user's role may view, with title, description and category. | — | FR3, FR4 |
| View Report | Read a report | 1. Select a report. 2. The system verifies role permissions (included use case). 3. The system shows summary numbers, a chart and a table with totals. | Not permitted: the system shows "Access denied" and loads no data. | FR5, FR6–FR10, NFR1, NFR2, NFR6 |
| Verify Role Permissions (included) | — | The system checks on the server whether the active user's role has permission for the report. | — | FR5, NFR1, NFR2, NFR3 |

### 5.2 Use case: exporting a report to a PDF

![Use case diagram: exporting a report to a PDF](../artifacts/use_case_2.png)

| Use case | Actor's goal | Main flow | Alternate flow | Requirements |
| :-- | :-- | :-- | :-- | :-- |
| View Report | Open the report to export | As in 5.1. | As in 5.1. | FR6–FR10 |
| Export Report to PDF | Save or share a copy of the report | 1. Select "Export to PDF". 2. The system verifies role permissions (included use case). 3. The system creates the PDF and downloads it, named with the title and date. | Not permitted: the request is refused (NFR3). PDF cannot be created: an error message is shown (FR15). | FR11–FR15, NFR3, NFR7 |

Export to Excel (FR16) was added after these diagrams. It follows the same flow as Export Report to PDF, including the permission check.

### 5.3 Activity diagrams

![Activity diagram: viewing a role-restricted report](../artifacts/activity_diagram_1.png)

Viewing a role-restricted report: the user selects a role and a report. The system checks the role's permission before loading any data. An unauthorized user gets an access denied message. An authorized user gets the report.

![Activity diagram: exporting a report to a PDF](../artifacts/activity_diagram_2.png)

Exporting a report to a PDF: from an authorized report, the user selects "Export to PDF". The system verifies permission again, generates the PDF, and either prompts the download or displays an error message.

## 6. Traceability Matrix

This matrix traces each requirement to the models in section 5, the design decisions in the [design document](design.md#4-major-design-decisions), and its test coverage from [Requirement-to-Test Traceability](test-traceability.md).

Model key:
- UC1 Switch Active User
- UC2 Browse Available Reports
- UC3 View Report
- UC4 Export Report to PDF
- UC5 Verify Role Permissions
- AD1 Activity diagram: viewing a role-restricted report
- AD2 Activity diagram: exporting a report to a PDF

Coverage key:
- Tested: an automated test checks it.
- Partly: a test checks part of it and the rest is checked by hand.
- Implicit: every test run depends on it.
- Manual: checked by hand in the demo or by reading the code.

| ID | Short name | Models | Design decisions | Test coverage |
| :-: | :-- | :-- | :-- | :-- |
| FR1 | "View as" switches user | UC1, AD1 | D5 | Tested |
| FR2 | Active user remembered | UC1 | D5 | Tested |
| FR3 | Only permitted reports listed | UC2, AD1 | D3, D6 | Tested |
| FR4 | Title, description, category shown | UC2 | D6 | Tested |
| FR5 | Access denied message | UC3, UC5, AD1 | D3, D4 | Tested |
| FR6 | Regional Sales report | UC3 | — | Tested |
| FR7 | Department Expenses report | UC3 | — | Tested |
| FR8 | Profit Overview report | UC3 | — | Tested |
| FR9 | Summary, chart and table | UC3, AD1 | D7 | Partly (chart checked by hand) |
| FR10 | Exact amount on hover | UC3 | D7 | Manual |
| FR11 | "Export to PDF" button | UC4, AD2 | D8 | Tested |
| FR12 | PDF contents | UC4, AD2 | D7, D8 | Partly (PDF contents checked by hand) |
| FR13 | Export date and user in PDF | UC4 | D8 | Manual |
| FR14 | PDF file name | UC4 | D8 | Tested |
| FR15 | Error if PDF fails | UC4, AD2 | D8 | Manual |
| FR16 | "Export to Excel" | — (added after the diagrams; same flow as UC4) | D8 | Tested |
| NFR1 | Role checked on server before data loads | UC3, UC5, AD1 | D1, D3, D4, D9 | Tested |
| NFR2 | Restricted page blocked by URL | UC3, UC5 | D4 | Tested |
| NFR3 | Restricted export blocked by URL | UC4, UC5, AD2 | D4, D8 | Tested |
| NFR4 | Default to Employee | UC1 | D4, D5 | Tested |
| NFR5 | Reject forged user switch | UC1 | D5 | Tested |
| NFR6 | Report within 3 seconds | UC3 | — | Tested |
| NFR7 | PDF within 5 seconds | UC4 | — | Tested |
| NFR8 | New report listed from database | UC2 | D3, D6 | Tested |
| NFR9 | One shared chart component | — | D7 | Manual (code review) |
| NFR10 | Database created on first run | — | D2 | Implicit |

Summary:
- Models: 23 of the 26 requirements are covered by at least one use case or activity diagram. The other three are FR16 (added after the diagrams) and NFR9 and NFR10 (internal qualities that a user does not see).
- Design: 21 are addressed by a named design decision. FR6–FR8 are the content of the sample reports, and NFR6–NFR7 are met by the overall design, not one decision.
- Tests: 19 are fully tested, 2 partly, 1 implicitly and 4 manually.
