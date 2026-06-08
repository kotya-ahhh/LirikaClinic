using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using LirikaClinic.Data;
using Microsoft.EntityFrameworkCore;

namespace LirikaClinic.Services;

public class ReportService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public ReportService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public record WorkloadRow(string Doctor, string Specialization, int Count, decimal Revenue);

    public async Task<List<WorkloadRow>> GetWorkloadAsync(DateOnly from, DateOnly to)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.ToDateTime(TimeOnly.MaxValue);

        await using var db = await _dbFactory.CreateDbContextAsync();

        var grouped = await db.Appointments
            .Where(a => a.Status == AppointmentStatus.Completed && a.StartTime >= start && a.StartTime <= end)
            .GroupBy(a => a.DoctorId)
            .Select(g => new
            {
                DoctorId = g.Key,
                Count = g.Count(),
                Revenue = g.Sum(x => x.Price)
            })
            .ToListAsync();

        if (grouped.Count == 0)
            return new List<WorkloadRow>();

        var doctorIds = grouped.Select(x => x.DoctorId).ToList();
        var doctors = await db.Doctors
            .Where(d => doctorIds.Contains(d.Id))
            .Select(d => new { d.Id, d.FullName, d.Specialization })
            .ToListAsync();

        return grouped
            .Join(doctors,
                g => g.DoctorId,
                d => d.Id,
                (g, d) => new WorkloadRow(d.FullName, d.Specialization, g.Count, g.Revenue))
            .OrderByDescending(r => r.Count)
            .ToList();
    }

    public async Task<byte[]> BuildWorkloadReportAsync(DateOnly from, DateOnly to)
    {
        var rows = await GetWorkloadAsync(from, to);
        return BuildDocx(
            "Отчёт о загруженности врачей",
            from, to,
            new[] { "Врач", "Специализация", "Принято пациентов", "Сумма, BYN" },
            rows.Select(r => new[] { r.Doctor, r.Specialization, r.Count.ToString(), r.Revenue.ToString("0.00") }),
            $"Всего приёмов за период: {rows.Sum(r => r.Count)}");
    }

    public async Task<byte[]> BuildFinanceReportAsync(DateOnly from, DateOnly to)
    {
        var rows = await GetWorkloadAsync(from, to);
        var total = rows.Sum(r => r.Revenue);
        return BuildDocx(
            "Финансовый отчёт",
            from, to,
            new[] { "Врач", "Специализация", "Приёмов", "Выручка, BYN" },
            rows.Select(r => new[] { r.Doctor, r.Specialization, r.Count.ToString(), r.Revenue.ToString("0.00") }),
            $"Итого выручка за период: {total:0.00} BYN");
    }

    private static byte[] BuildDocx(string title, DateOnly from, DateOnly to, string[] headers, IEnumerable<string[]> rows, string footer)
    {
        using var ms = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var main = doc.AddMainDocumentPart();
            main.Document = new Document();
            var body = main.Document.AppendChild(new Body());

            body.AppendChild(Heading(title));
            body.AppendChild(Text("Частная медицинская клиника «Lirika»"));
            body.AppendChild(Text($"Период: {from:dd.MM.yyyy} — {to:dd.MM.yyyy}"));
            body.AppendChild(Text($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}"));
            body.AppendChild(Text(string.Empty));
            body.AppendChild(BuildTable(headers, rows));
            body.AppendChild(Text(string.Empty));
            body.AppendChild(Text(footer, bold: true));

            main.Document.Save();
        }
        return ms.ToArray();
    }

    private static Paragraph Heading(string text)
    {
        return new Paragraph(new Run(
            new RunProperties(new Bold(), new FontSize { Val = "32" }),
            new Text(text)));
    }

    private static Paragraph Text(string text, bool bold = false)
    {
        var props = new RunProperties();
        if (bold) props.Append(new Bold());
        return new Paragraph(new Run(props,
            new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    }

    private static Table BuildTable(string[] headers, IEnumerable<string[]> rows)
    {
        var table = new Table();

        var props = new TableProperties(
            new TableBorders(
                new TopBorder { Val = BorderValues.Single, Size = 4U },
                new BottomBorder { Val = BorderValues.Single, Size = 4U },
                new LeftBorder { Val = BorderValues.Single, Size = 4U },
                new RightBorder { Val = BorderValues.Single, Size = 4U },
                new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4U },
                new InsideVerticalBorder { Val = BorderValues.Single, Size = 4U }),
            new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct });
        table.AppendChild(props);

        table.AppendChild(BuildRow(headers, header: true));
        foreach (var row in rows)
            table.AppendChild(BuildRow(row, header: false));

        return table;
    }

    private static TableRow BuildRow(string[] cells, bool header)
    {
        var row = new TableRow();
        foreach (var value in cells)
        {
            var runProps = new RunProperties();
            if (header) runProps.Append(new Bold());

            var cell = new TableCell(
                new TableCellProperties(new TableCellWidth { Type = TableWidthUnitValues.Auto }),
                new Paragraph(new Run(runProps,
                    new Text(value ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })));
            row.AppendChild(cell);
        }
        return row;
    }
}
