# Reporting Dashboard

Final project for SE 511, Introduction to Software Engineering (Fall 2026).

Project path: Path 1, Application Development

The Reporting Dashboard is a reusable internal reporting framework. It keeps company reports in one place, shows each user only the reports their role is allowed to view, and needs no recurring license fees. It runs on sample users and sample data, not a live company database.

## Team Members and Roles

| Member | Responsibilities |
| :-- | :-- |
| Joshua Cooling | Project coordination, requirements and analysis, design and implementation, testing, documentation |

## Problem Statement

Companies often need new reports for specific people in different departments. Older reporting systems tend to be hard to maintain and have no role-based access, so anyone who finds a report's URL can open it, even if the report is sensitive. Business logic is spread across separate reports, so two reports on the same subject can show different numbers. Tools like Power BI solve this, but their licensing costs add up when many people need access. This project gives a company role-based access, a modern interface, and one place for report logic, without recurring licensing costs.

## Features

- Role-based access: each user only sees the reports their role can view. A restricted report is also blocked when its address is typed in directly.
- "View as" selector: switches between sample users to show what each role can see. This is for demonstration only; in real use, people would log in.
- Three sample reports: Regional Sales, Department Expenses and Profit Overview. Each has key numbers, a chart and a table with totals.
- Export to PDF or Excel: Excel files keep amounts as numbers so people can work with them.
- Easy to extend: a new report appears once its record and permissions are added to the database.

| Role | Regional Sales | Department Expenses | Profit Overview |
| :-- | :-: | :-: | :-: |
| Employee | Yes | No | No |
| Manager | Yes | Yes | No |
| Executive | Yes | Yes | Yes |

## Technologies

- ASP.NET Core and Blazor (.NET 9), with pages rendered on the server
- Entity Framework Core with SQLite
- QuestPDF (PDF export) and ClosedXML (Excel export)
- xUnit (testing)

## Repository Structure

```
├── src/      The application
│   ├── Components/   Pages, layout, the shared chart component and summary cards
│   ├── Data/         Database models, sample data and migrations
│   ├── Reports/      Report tables, summaries, charts and PDF/Excel export
│   └── Services/     ActiveUserService: the active user and access checks
├── tests/    Automated tests
├── docs/     Project documents
└── artifacts/  Diagrams: use cases, activity, CRC cards, class, object, sequence and state machine
```

## Prerequisites

- [Git](https://git-scm.com/downloads)
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

## Install and Run

1. Clone the repository:
   ```
   git clone https://github.com/JoshuaCooling/CIS511Project.git
   ```
2. Start the application:
   ```
   cd CIS511Project/src
   dotnet run
   ```
3. Open http://localhost:5138 in a browser. The database and sample data are created automatically the first time the application runs.
4. Select Reports, then use the View as selector in the top right to switch between users. Each role can view different reports.
5. Press Ctrl+C in the terminal to stop the application.

## Run the Tests

From the `CIS511Project` folder, run:

```
dotnet test tests
```

There are 58 test cases. They check role-based access, the "View as" selector, PDF and Excel exports, report totals and summary numbers, response times, and adding a new report. Each run uses its own temporary database, so the tests never change the application's data. See the [tests README](tests/README.md) for details.

## Project Management

I used Scrum with five two-week sprints, tracked in Jira. The work is broken into 7 epics (Foundation, Role-Based Access, Reports, Exports, User Interface, Testing and Documentation) with 30 stories, estimated at 95 story points in total.

| Sprint | Dates | Goal | Points planned / finished |
| :-: | :-- | :-- | :-: |
| 1 | Oct 13 – Oct 26 | Create the app and its database | 9 / 3 |
| 2 | Oct 27 – Nov 9 | First report and role-based access | 26 / 26 |
| 3 | Nov 10 – Nov 23 | All three reports, access on each, PDF export | 12 / 12 |
| 4 | Nov 24 – Dec 7 | Charts, styling, Excel export, first tests | 32 / 32 |
| 5 | Dec 8 – Dec 19 | Final tests, documentation, report and video | 22 / 14 so far |

Sprint 1 came up short because I had less time than planned. The database work carried over and was finished in Sprint 2, which put the project back on schedule.

Jira screenshots: [timeline](docs/images/jira-timeline.png), [Sprint 5 board](docs/images/jira-board.png), [backlog](docs/images/jira-backlog.png), and the story list ([part 1](docs/images/jira-list1.png), [part 2](docs/images/jira-list2.png), [part 3](docs/images/jira-list3.png)).

## Documents

- [Software Requirements Specification](docs/requirements.md): functional and non-functional requirements, use case and activity diagrams, and a traceability matrix
- [Software Design](docs/design.md): architecture, design models, major design decisions and why they were made, and design patterns
- [Requirement-to-Test Traceability](docs/test-traceability.md): which tests check each requirement, and which requirements are checked by hand

## Limitations and Future Work

- The "View as" selector is for demonstration only. It would be replaced with the company's login.
- Reports use sample data. A real deployment would read from the company's database through a read-only connection.
- New reports are added in code and in the database. There is no screen for creating reports or managing permissions yet.
- QuestPDF is free for small companies, but larger companies need a paid license.
- Possible next steps: an admin page for users, roles and permissions; date filters; a record of who viewed or exported each report; and reports sent automatically on a schedule.
