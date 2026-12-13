using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProjectDefense.Core.Services;
using ProjectDefense.Web.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProjectDefense.Web.Pages.Lecturer;

public class ExportModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IReservationService _reservationService;

    public ExportModel(ApplicationDbContext context, IReservationService reservationService)
    {
        _context = context;
        _reservationService = reservationService;
    }

    public SelectList RoomOptions { get; set; } = default!;

    public SelectList FormatOptions { get; } = new(new[] { "txt", "xlsx", "pdf" });

    public DateTime DefaultFrom { get; } = DateTime.Today;

    public DateTime DefaultTo { get; } = DateTime.Today.AddDays(14);

    public async Task OnGetAsync()
    {
        var rooms = await _context.Rooms
            .AsNoTracking()
            .OrderBy(r => r.RoomNumber)
            .Select(r => new { r.Id, Label = r.RoomNumber + " – " + r.Name })
            .ToListAsync();
        RoomOptions = new SelectList(rooms, "Id", "Label");
    }

    public async Task<IActionResult> OnGetExportAsync(int roomId, DateTime from, DateTime to, string format)
    {
        var room = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roomId);
        if (room is null)
        {
            return NotFound();
        }

        var slots = await _reservationService.GetSlotsForExportAsync(roomId, from, to);
        var roomLabel = $"{room.RoomNumber} ({room.Name})";
        var period = $"{from:yyyy-MM-dd} – {to:yyyy-MM-dd}";
        var fileBase = $"Harmonogram_Sala_{room.RoomNumber}_{from:yyyyMMdd}_{to:yyyyMMdd}";

        switch ((format ?? string.Empty).ToLowerInvariant())
        {
            case "txt":
                var sb = new StringBuilder();
                sb.AppendLine($"HARMONOGRAM REZERWACJI - SALA {roomLabel}");
                sb.AppendLine($"Okres: {period}");
                sb.AppendLine(new string('=', 70));
                foreach (var s in slots)
                {
                    var who = s.IsBlocked ? "ZABLOKOWANY" : s.StudentEmail ?? "WOLNY TERMIN";
                    sb.AppendLine($"{s.StartTime:yyyy-MM-dd HH:mm} - {s.EndTime:HH:mm} | Prowadzący: {s.LecturerName} | Student: {who}");
                }
                byte[] txtBytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
                return File(txtBytes, "text/plain; charset=utf-8", $"{fileBase}.txt");

            case "xlsx":
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Rezerwacje");
                    worksheet.Cell(1, 1).Value = "Początek";
                    worksheet.Cell(1, 2).Value = "Koniec";
                    worksheet.Cell(1, 3).Value = "Sala";
                    worksheet.Cell(1, 4).Value = "Prowadzący";
                    worksheet.Cell(1, 5).Value = "Student";
                    worksheet.Range("A1:E1").Style.Font.Bold = true;
                    worksheet.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.LightGray;

                    int row = 2;
                    foreach (var s in slots)
                    {
                        worksheet.Cell(row, 1).Value = s.StartTime.ToString("yyyy-MM-dd HH:mm");
                        worksheet.Cell(row, 2).Value = s.EndTime.ToString("HH:mm");
                        worksheet.Cell(row, 3).Value = s.RoomName;
                        worksheet.Cell(row, 4).Value = s.LecturerName;
                        worksheet.Cell(row, 5).Value = s.IsBlocked ? "Zablokowany" : s.StudentEmail ?? "Wolny";
                        row++;
                    }
                    worksheet.Columns().AdjustToContents();

                    using var stream = new MemoryStream();
                    workbook.SaveAs(stream);
                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"{fileBase}.xlsx");
                }

            case "pdf":
                QuestPDF.Settings.License = LicenseType.Community;

                var document = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Margin(40);
                        page.Size(PageSizes.A4);
                        page.Header().Column(col =>
                        {
                            col.Item().Text($"Harmonogram Obron Projektów – Sala {roomLabel}").FontSize(18).Bold();
                            col.Item().Text($"Okres: {period}").FontSize(11);
                        });
                        page.Content().PaddingVertical(15).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(110);
                                columns.ConstantColumn(50);
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.ConstantColumn(70);
                            });

                            table.Header(header =>
                            {
                                header.Cell().BorderBottom(1).Padding(3).Text("Początek").Bold();
                                header.Cell().BorderBottom(1).Padding(3).Text("Koniec").Bold();
                                header.Cell().BorderBottom(1).Padding(3).Text("Prowadzący").Bold();
                                header.Cell().BorderBottom(1).Padding(3).Text("Przypisany Student").Bold();
                                header.Cell().BorderBottom(1).Padding(3).Text("Podpis").Bold();
                            });

                            foreach (var s in slots)
                            {
                                table.Cell().BorderBottom(0.5f).Padding(3).Text(s.StartTime.ToString("dd.MM.yyyy HH:mm"));
                                table.Cell().BorderBottom(0.5f).Padding(3).Text(s.EndTime.ToString("HH:mm"));
                                table.Cell().BorderBottom(0.5f).Padding(3).Text(s.LecturerName);
                                table.Cell().BorderBottom(0.5f).Padding(3).Text(s.IsBlocked ? "--- ZABLOKOWANY ---" : s.StudentEmail ?? "--- WOLNY ---");
                                table.Cell().BorderBottom(0.5f).Padding(3).Text(string.Empty);
                            }
                        });
                        page.Footer().AlignCenter().Text(x =>
                        {
                            x.Span("Strona ");
                            x.CurrentPageNumber();
                            x.Span(" / ");
                            x.TotalPages();
                        });
                    });
                });

                byte[] pdfBytes = document.GeneratePdf();
                return File(pdfBytes, "application/pdf", $"{fileBase}.pdf");

            default:
                return BadRequest("Nieobsługiwany format eksportu.");
        }
    }
}
