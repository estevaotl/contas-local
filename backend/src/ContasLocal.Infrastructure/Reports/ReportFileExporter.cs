using System.Globalization;
using System.Text;
using ContasLocal.Application.Invoices;
using ContasLocal.Application.Reports;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace ContasLocal.Infrastructure.Reports;

public sealed class ReportFileExporter : IReportExporter
{
    private static readonly CultureInfo BrazilianCulture = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly string[] Headers = ["Data", "Instituição", "Conta", "Lançamento", "Categoria", "Valor", "Moeda", "Parcela"];

    public ReportExportResult Export(InvoiceMonthResponse month, string format)
    {
        var lines = month.Invoices
            .SelectMany(invoice => invoice.Lines.Select(line => new ExportLine(
                line.PostedOn,
                invoice.Bank,
                invoice.AccountName,
                line.Description,
                line.Category,
                line.Amount,
                invoice.CurrencyCode,
                line.InstallmentNumber is not null && line.TotalInstallments is not null
                    ? $"{line.InstallmentNumber}/{line.TotalInstallments}"
                    : string.Empty)))
            .OrderBy(line => line.Date)
            .ThenBy(line => line.Bank)
            .ToArray();

        var fileName = $"relatorio-faturas-{month.Month}.{format}";
        return format switch
        {
            "csv" => new ReportExportResult(fileName, "text/csv; charset=utf-8", CreateCsv(lines)),
            "xls" => new ReportExportResult(fileName, "application/vnd.ms-excel", CreateWorkbook(lines, legacy: true)),
            "xlsx" => new ReportExportResult(fileName, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", CreateWorkbook(lines, legacy: false)),
            "pdf" => new ReportExportResult(fileName, "application/pdf", CreatePdf(month.Month, lines)),
            _ => throw new ArgumentOutOfRangeException(nameof(format), "Formato de relatório não suportado.")
        };
    }

    private static byte[] CreateCsv(IReadOnlyList<ExportLine> lines)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(';', Headers));
        foreach (var line in lines)
        {
            var values = new[]
            {
                line.Date.ToString("dd/MM/yyyy", BrazilianCulture), line.Bank, line.AccountName,
                line.Description, line.Category, line.Amount.ToString("0.00", BrazilianCulture),
                line.CurrencyCode, line.Installment
            };
            builder.AppendLine(string.Join(';', values.Select(EscapeCsv)));
        }

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    private static byte[] CreateWorkbook(IReadOnlyList<ExportLine> lines, bool legacy)
    {
        IWorkbook workbook = legacy ? new HSSFWorkbook() : new XSSFWorkbook();
        var sheet = workbook.CreateSheet("Lançamentos");
        var headerStyle = workbook.CreateCellStyle();
        headerStyle.FillForegroundColor = IndexedColors.LightGreen.Index;
        headerStyle.FillPattern = FillPattern.SolidForeground;
        var headerFont = workbook.CreateFont();
        headerFont.IsBold = true;
        headerStyle.SetFont(headerFont);
        var dateStyle = workbook.CreateCellStyle();
        dateStyle.DataFormat = workbook.CreateDataFormat().GetFormat("dd/mm/yyyy");
        var amountStyle = workbook.CreateCellStyle();
        amountStyle.DataFormat = workbook.CreateDataFormat().GetFormat("#,##0.00;[Red]-#,##0.00");

        var header = sheet.CreateRow(0);
        for (var index = 0; index < Headers.Length; index++)
        {
            var cell = header.CreateCell(index);
            cell.SetCellValue(Headers[index]);
            cell.CellStyle = headerStyle;
        }

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            var row = sheet.CreateRow(index + 1);
            var date = row.CreateCell(0);
            date.SetCellValue(line.Date.ToDateTime(TimeOnly.MinValue));
            date.CellStyle = dateStyle;
            row.CreateCell(1).SetCellValue(line.Bank);
            row.CreateCell(2).SetCellValue(line.AccountName);
            row.CreateCell(3).SetCellValue(line.Description);
            row.CreateCell(4).SetCellValue(line.Category);
            var amount = row.CreateCell(5);
            amount.SetCellValue((double)line.Amount);
            amount.CellStyle = amountStyle;
            row.CreateCell(6).SetCellValue(line.CurrencyCode);
            row.CreateCell(7).SetCellValue(line.Installment);
        }

        var columnWidths = new[] { 14, 20, 22, 42, 24, 14, 10, 12 };
        for (var index = 0; index < columnWidths.Length; index++)
            sheet.SetColumnWidth(index, columnWidths[index] * 256);

        using var stream = new MemoryStream();
        workbook.Write(stream);
        workbook.Close();
        return stream.ToArray();
    }

    private static byte[] CreatePdf(string month, IReadOnlyList<ExportLine> lines)
    {
        const int rowsPerPage = 30;
        const double left = 36;
        const double tableTop = 514;
        const double rowHeight = 14;
        var columnWidths = new[] { 60d, 100d, 100d, 210d, 110d, 75d, 55d, 60d };
        var rows = lines.Chunk(rowsPerPage).Select(page => page.ToArray()).ToList();
        if (rows.Count == 0)
            rows.Add([]);

        var objects = new List<byte[]>();
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        var pageReferences = string.Join(' ', Enumerable.Range(0, rows.Count).Select(index => $"{5 + index * 2} 0 R"));
        objects.Add(Ascii($"<< /Type /Pages /Kids [{pageReferences}] /Count {rows.Count} >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>"));

        for (var index = 0; index < rows.Count; index++)
        {
            var content = new StringBuilder();
            DrawText(content, left, 558, 14, true, $"Relatorio de faturas - {month}");
            DrawText(content, left, 544, 8, false, $"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm}   |   Lancamentos: {lines.Count}");

            var currentTop = tableTop;
            var x = left;
            for (var column = 0; column < Headers.Length; column++)
            {
                DrawCell(content, x, currentTop - 22, columnWidths[column], 22, Headers[column], true, column == 5);
                x += columnWidths[column];
            }
            currentTop -= 22;

            for (var rowIndex = 0; rowIndex < rows[index].Length; rowIndex++)
            {
                var line = rows[index][rowIndex];
                var cells = new[]
                {
                    line.Date.ToString("dd/MM/yyyy", BrazilianCulture), line.Bank, line.AccountName,
                    line.Description, line.Category, line.Amount.ToString("N2", BrazilianCulture),
                    line.CurrencyCode, line.Installment
                };
                x = left;
                for (var column = 0; column < cells.Length; column++)
                {
                    DrawCell(content, x, currentTop - rowHeight, columnWidths[column], rowHeight,
                        cells[column], false, column == 5, rowIndex % 2 == 1);
                    x += columnWidths[column];
                }
                currentTop -= rowHeight;
            }

            if (rows[index].Length == 0)
                DrawText(content, left + 8, currentTop - 14, 9, false, "Nenhum lancamento encontrado para este periodo.");
            DrawText(content, 760, 23, 8, false, $"Pagina {index + 1} de {rows.Count}");
            var contentBytes = Ascii(content.ToString());
            var pageObject = $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + index * 2} 0 R >>";
            objects.Add(Ascii(pageObject));
            using var stream = new MemoryStream();
            var prefix = Ascii($"<< /Length {contentBytes.Length} >>\nstream\n");
            stream.Write(prefix);
            stream.Write(contentBytes);
            stream.Write(Ascii("\nendstream"));
            objects.Add(stream.ToArray());
        }

        using var pdf = new MemoryStream();
        pdf.Write(Ascii("%PDF-1.4\n% Contas Local\n"));
        var offsets = new List<long> { 0 };
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(pdf.Position);
            pdf.Write(Ascii($"{index + 1} 0 obj\n"));
            pdf.Write(objects[index]);
            pdf.Write(Ascii("\nendobj\n"));
        }

        var xrefOffset = pdf.Position;
        pdf.Write(Ascii($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets.Skip(1))
            pdf.Write(Ascii($"{offset:0000000000} 00000 n \n"));
        pdf.Write(Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF"));
        return pdf.ToArray();
    }

    private static void DrawCell(StringBuilder content, double x, double y, double width, double height, string value, bool header, bool rightAlign, bool alternate = false)
    {
        if (header)
            content.Append("0.20 0.32 0.24 rg ");
        else if (alternate)
            content.Append("0.96 0.98 0.95 rg ");
        else
            content.Append("1 1 1 rg ");
        content.Append(FormattableString.Invariant($"{x:0.##} {y:0.##} {width:0.##} {height:0.##} re f "));
        content.Append("0.82 0.86 0.82 RG 0.45 w ");
        content.Append(FormattableString.Invariant($"{x:0.##} {y:0.##} {width:0.##} {height:0.##} re S "));

        var fontSize = header ? 7 : 7.2;
        var printable = FitText(ToAscii(value), width - 8, fontSize);
        var estimatedWidth = printable.Length * fontSize * 0.52;
        var textX = rightAlign ? x + width - estimatedWidth - 4 : x + 4;
        var textY = y + Math.Max(3, (height - fontSize) / 2);
        if (header)
            content.Append("1 1 1 rg ");
        else
            content.Append("0.24 0.31 0.26 rg ");
        DrawText(content, textX, textY, fontSize, header, printable);
    }

    private static void DrawText(StringBuilder content, double x, double y, double fontSize, bool bold, string value)
    {
        content.Append(FormattableString.Invariant($"BT /{(bold ? "F2" : "F1")} {fontSize:0.##} Tf {x:0.##} {y:0.##} Td ("));
        content.Append(EscapePdf(ToAscii(value)));
        content.Append(") Tj ET ");
    }

    private static string EscapeCsv(string value) => $"\"{value.Replace("\"", "\"\"") }\"";
    private static string EscapePdf(string value) => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    private static string ToAscii(string value) => string.Concat(value.Normalize(NormalizationForm.FormD)
        .Where(character => char.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && char.IsAscii(character)));
    private static string FitText(string value, double width, double fontSize)
    {
        var maxLength = Math.Max(1, (int)(width / (fontSize * 0.55)));
        return value.Length <= maxLength ? value : value[..Math.Max(1, maxLength - 3)] + "...";
    }
    private static byte[] Ascii(string value) => Encoding.ASCII.GetBytes(value);

    private sealed record ExportLine(DateOnly Date, string Bank, string AccountName, string Description, string Category, decimal Amount, string CurrencyCode, string Installment);
}
