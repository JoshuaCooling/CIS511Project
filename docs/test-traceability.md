# Requirement-to-Test Traceability

This table links each requirement to the automated tests that check it. The requirement IDs (FR1–FR16, NFR1–NFR10) come from the project's final Software Requirements Specification.

All 58 test cases pass. They are in the `tests/` folder and run with `dotnet test`. Each run starts the application with a new, empty database, so the tests never touch the real one.

Coverage key

- Tested: an automated test checks the requirement directly.
- Partly tested: an automated test checks part of it, and the rest is checked by hand.
- Implicit: every test run depends on it, so it would fail if the requirement broke.
- Manual: checked by hand in the demo or by reading the code.

## Test types

- Unit tests check one piece of logic without starting the application (`RoleTests`).
- Integration tests start the whole application in memory and send real web requests, then check what comes back (`ReportAccessTests`, `ViewAsTests`).
- Calculation tests load the sample data and compare each report's tables and summary numbers to totals worked out by hand (`ReportTotalsTests`).
- Performance tests time how long report pages and PDF exports take, after one warm-up request (`PerformanceTests`).
- Extensibility tests add a new report straight to a separate test database and check that it appears without any code changes (`NewReportTests`).

## Proposal feedback: access is enforced on the server

The feedback on the project proposal asked that role-based access be enforced on the server for both viewing a report and exporting it to PDF, with tests showing that unauthorized requests are rejected.

How it is enforced:
- Report pages are drawn on the server. Each page checks the active user's permission before it reads any of the report's data. If the role is not permitted, the page shows "Access denied" and sends no data to the browser.
- PDF and Excel exports are separate server addresses. Each one checks the permission before it builds the file. A user who is not permitted gets a 403 Forbidden response and no file.

The tests that prove it:

| What is rejected | Test | Cases | Result checked |
| :-- | :-- | :-: | :-- |
| Employee opens the Profit Overview page by URL | `ReportAccessTests.RestrictedReport_ShowsAccessDeniedAndNoData` | 1 | "Access denied" shown and no table in the page |
| Manager opens the Profit Overview page by URL | `ReportAccessTests.Manager_SeesExpensesButNotProfit` | 2 | Expenses allowed, Profit Overview denied |
| Employee exports Profit Overview to PDF or Excel | `ReportAccessTests.RestrictedExport_IsForbidden` | 2 | 403 Forbidden |
| Employee exports Department Expenses to PDF or Excel | `ReportAccessTests.Employee_CannotExportExpenses` | 2 | 403 Forbidden |
| Manager exports Profit Overview to PDF or Excel | `ReportAccessTests.Manager_CannotExportProfit` | 2 | 403 Forbidden |
| No user or an unknown user is given | `ReportAccessTests.MissingOrInvalidUser_IsTreatedAsEmployee` | 2 | Treated as an Employee, the lowest role |
| A forged "View as" switch | `ViewAsTests.ViewAs_WithoutAntiforgeryToken_IsRejected` | 1 | 400 Bad Request |

Permitted users are checked too, so the tests show access is granted correctly and not just blocked: `ReportAccessTests.PermittedReport_ShowsTheData`, `ReportAccessTests.PermittedExport_ReturnsPdf` (3 cases) and `ReportAccessTests.PermittedExport_ReturnsExcel` (3 cases).

## Functional requirements

| ID | Requirement (short) | Tests | Cases | Coverage |
| :-: | :-- | :-- | :-: | :-: |
| FR1 | "View as" switches the active user | `ViewAsTests.ViewAs_SwitchesTheActiveUser`, `ViewAsTests.ViewAs_ReturnsToThePageTheUserWasOn` | 2 | Tested |
| FR2 | Active user is remembered between pages | `ViewAsTests.ViewAs_SwitchesTheActiveUser` (switches on one page, then checks a different page) | 1 | Tested |
| FR3 | Only permitted reports are listed on Home and Reports | `ReportAccessTests.ReportsPage_ListsOnlyPermittedReports`, `ReportAccessTests.HomePage_ShowsProfitOnlyWhenPermitted`, `RoleTests` (all 3) | 8 | Tested |
| FR4 | Reports page shows title, description and category | `ReportAccessTests.ReportsPage_ShowsTitleDescriptionAndCategory` (one case per report) | 3 | Tested |
| FR5 | Access denied message for a restricted report | `ReportAccessTests.RestrictedReport_ShowsAccessDeniedAndNoData`, `ReportAccessTests.Manager_SeesExpensesButNotProfit`, `RoleTests.HasAccessTo_ReportNotGranted_ReturnsFalse`, `RoleTests.HasAccessTo_RoleWithNoPermissions_ReturnsFalse` | 5 | Tested |
| FR6 | Regional Sales shows monthly sales by region | `ReportTotalsTests.RegionalSales_JanuaryTotalAddsUpAllRegions`, `ReportTotalsTests.AllReports_CoverTwelveMonthsWithAYearTotal` | 2 | Tested |
| FR7 | Department Expenses shows monthly expenses by department | `ReportTotalsTests.DepartmentExpenses_MonthlyTotalsAddUpAllDepartments`, `ReportTotalsTests.AllReports_CoverTwelveMonthsWithAYearTotal`, `ReportAccessTests.Manager_SeesExpensesButNotProfit` | 3 | Tested |
| FR8 | Profit Overview shows sales, expenses and profit | `ReportTotalsTests.ProfitOverview_JanuaryProfitIsSalesMinusExpenses`, `ReportTotalsTests.AllReports_CoverTwelveMonthsWithAYearTotal`, `ReportAccessTests.PermittedReport_ShowsTheData` | 3 | Tested |
| FR9 | Each report has summary numbers, a chart and a table with totals | `ReportTotalsTests.RegionalSalesSummary_ShowsCorrectKeyNumbers`, `ReportTotalsTests.DepartmentExpensesSummary_ShowsCorrectKeyNumbers`, `ReportTotalsTests.ProfitOverviewSummary_ShowsCorrectKeyNumbers`, `ReportTotalsTests.AllReports_CoverTwelveMonthsWithAYearTotal`, `ReportAccessTests.HomePage_ShowsProfitOnlyWhenPermitted` | 6 | Partly tested (chart checked by hand) |
| FR10 | Hovering a chart shows the exact amount | None | – | Manual |
| FR11 | "Export to PDF" on each report | `ReportAccessTests.PermittedExport_ReturnsPdf` (one case per report) | 3 | Tested |
| FR12 | PDF has title, description, summary, chart and table | `ReportAccessTests.PermittedExport_ReturnsPdf` (checks a PDF is returned, not its contents) | 3 | Partly tested |
| FR13 | PDF has the export date and active user's name | None | – | Manual |
| FR14 | PDF file is named with the title and date | `ReportAccessTests.Export_FileNameUsesTitleAndDate` (two PDFs, plus one Excel file named the same way) | 3 | Tested |
| FR15 | Error message if the PDF cannot be created | None | – | Manual (code review) |
| FR16 | "Export to Excel" with amounts saved as numbers | `ReportAccessTests.PermittedExport_ReturnsExcel` (one case per report), `ReportAccessTests.ExcelExport_SavesAmountsAsNumbers` | 4 | Tested |

## Non-functional requirements

| ID | Requirement (short) | Tests | Cases | Coverage |
| :-: | :-- | :-- | :-: | :-: |
| NFR1 | Role is checked on the server before data loads | `ReportAccessTests.RestrictedReport_ShowsAccessDeniedAndNoData` (no table is sent), `ReportAccessTests.Manager_SeesExpensesButNotProfit`, `RoleTests` (all 3) | 6 | Tested |
| NFR2 | Restricted report blocked when its URL is typed in | `ReportAccessTests.RestrictedReport_ShowsAccessDeniedAndNoData`, `ReportAccessTests.Manager_SeesExpensesButNotProfit` | 3 | Tested |
| NFR3 | Restricted export blocked when its URL is typed in | `ReportAccessTests.RestrictedExport_IsForbidden`, `ReportAccessTests.Employee_CannotExportExpenses`, `ReportAccessTests.Manager_CannotExportProfit` | 6 | Tested |
| NFR4 | Defaults to an Employee when no valid user is chosen | `ReportAccessTests.MissingOrInvalidUser_IsTreatedAsEmployee` (no user, and a user ID that does not exist) | 2 | Tested |
| NFR5 | User switch only accepted from the app's own form | `ViewAsTests.ViewAs_WithoutAntiforgeryToken_IsRejected` | 1 | Tested |
| NFR6 | A report displays within 3 seconds | `PerformanceTests.ReportPage_DisplaysWithinThreeSeconds` (one case per report) | 3 | Tested |
| NFR7 | PDF download starts within 5 seconds | `PerformanceTests.PdfExport_IsReadyWithinFiveSeconds` (one case per report; measures the whole PDF, which is stricter than the download starting) | 3 | Tested |
| NFR8 | A new report is listed once added to the database | `NewReportTests.NewReport_IsListedForPermittedRole`, `NewReportTests.NewReport_IsHiddenFromRoleWithoutPermission` | 2 | Tested |
| NFR9 | One shared chart component for all reports | None | – | Manual (code review: `Components/Charts/BarChart.razor`) |
| NFR10 | Database and sample data are created on first run | Every test (each run starts from an empty database) | 58 | Implicit |

## Tests not tied to a listed requirement

These tests cover safety and error handling that the requirements do not list:

| Test | Cases | What it checks |
| :-- | :-: | :-- |
| `ViewAsTests.ViewAs_UnsafeOrMissingReturnUrl_GoesHome` | 4 | After switching users, the app never redirects to another website (prevents an open redirect). |
| `ReportAccessTests.UnknownReport_ReturnsNotFound` | 2 | Exporting a report that does not exist returns "not found" instead of an error. |
| `ReportTotalsTests.UnknownReport_HasNoSummary` | 1 | A report that does not exist has no summary numbers. |

## Summary

| Coverage | Requirements |
| :-- | :-- |
| Tested | FR1, FR2, FR3, FR4, FR5, FR6, FR7, FR8, FR11, FR14, FR16, NFR1, NFR2, NFR3, NFR4, NFR5, NFR6, NFR7, NFR8 |
| Partly tested | FR9, FR12 |
| Implicit | NFR10 |
| Manual | FR10, FR13, FR15, NFR9 |

Some test cases check more than one requirement, so the case counts above add up to more than 58.

The time limits were checked on my computer, so a slower computer would give slower times. In one run, each report page test took 28–107 ms and each PDF test took 51–83 ms, counting both the warm-up and the timed request. That is well under the 3- and 5-second limits. The first test in that run took about 2 seconds because it also included starting the application, which the timed request does not count.
