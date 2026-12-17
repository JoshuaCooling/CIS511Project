using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ReportingDashboard.Data;

namespace ReportingDashboard.Reports;

// Turns a report's key numbers, chart, and table into a PDF document.
public static class ReportPdf
{
    public static byte[] Generate(
        Report report,
        ReportTable table,
        string exportedBy,
        List<SummaryItem> summary,
        ReportChart? chart,
        string? chartSvg) =>
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(column =>
                {
                    column.Item().Text(report.Title).FontSize(18).Bold();
                    column.Item().Text(report.Description);
                    column.Item().Text($"Exported {DateTime.Now:g} by {exportedBy}")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingTop(12).Column(content =>
                {
                    content.Spacing(12);

                    if (summary.Count > 0)
                    {
                        content.Item().Row(row =>
                        {
                            foreach (var item in summary)
                            {
                                row.RelativeItem().Column(column =>
                                {
                                    column.Item().Text(item.Label).FontSize(9).FontColor(Colors.Grey.Darken2);
                                    column.Item().Text(item.Value).FontSize(15).Bold();
                                    column.Item().Text(item.Detail).FontSize(9).FontColor(Colors.Grey.Darken2);
                                });
                            }
                        });
                    }

                    if (chart is not null && chartSvg is not null)
                    {
                        content.Item().Element(c => Legend(c, chart));
                        content.Item().Svg(chartSvg).FitWidth();
                    }

                    content.Item().Table(t => AddTable(t, table));
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();

    private static void AddTable(TableDescriptor t, ReportTable table)
    {
        t.ColumnsDefinition(columns =>
        {
            foreach (var _ in table.Columns)
            {
                columns.RelativeColumn();
            }
        });

        t.Header(header =>
        {
            for (var i = 0; i < table.Columns.Count; i++)
            {
                var column = i;
                header.Cell()
                    .Background(Colors.Grey.Lighten3)
                    .Element(c => Cell(c, column))
                    .Text(table.Columns[column]).Bold();
            }
        });

        foreach (var row in table.Rows)
        {
            AddRow(t, row, bold: false);
        }
        AddRow(t, table.Footer, bold: true);
    }

    private static void Legend(IContainer container, ReportChart chart) =>
        container.Row(row =>
        {
            row.Spacing(12);
            foreach (var series in chart.Line is null ? chart.Series : chart.Series.Append(chart.Line))
            {
                row.AutoItem().Row(key =>
                {
                    key.Spacing(4);
                    key.ConstantItem(8).AlignMiddle().Height(8).Background(series.Color);
                    key.AutoItem().Text(series.Name);
                });
            }
        });

    private static void AddRow(TableDescriptor table, List<string> values, bool bold)
    {
        for (var i = 0; i < values.Count; i++)
        {
            var column = i;
            var text = table.Cell().Element(c => Cell(c, column)).Text(values[column]);
            if (bold)
            {
                text.Bold();
            }
        }
    }

    // First column is left-aligned (month), the rest are right-aligned amounts.
    private static IContainer Cell(IContainer container, int column)
    {
        container = container
            .BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(4)
            .PaddingHorizontal(6);
        return column == 0 ? container : container.AlignRight();
    }
}
