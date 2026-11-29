using System.IO;
using ClosedXML.Excel;
using NamePlateStudio.Models;

namespace NamePlateStudio.Services;

public sealed class ExcelFileService
{
    private static readonly string[] Headers = ["표시명", "소개 문구", "소속/메모", "뒷면 문구"];

    public void Export(string path, IEnumerable<NamePlateEntry> entries)
    {
        var group = new NamePlateGroup("명패 목록");
        foreach (var entry in entries) group.Entries.Add(entry);
        ExportGroups(path, [group]);
    }

    public void ExportGroups(string path, IEnumerable<NamePlateGroup> groups)
    {
        using var workbook = new XLWorkbook();
        foreach (var group in groups)
        {
            var name = new string(group.Name.Select(character =>
                "[]:*?/\\".Contains(character) || char.IsControl(character) ? '_' : character).ToArray()).Trim().Trim('\'');
            if (name.Length == 0) name = "그룹";
            name = name[..Math.Min(31, name.Length)];
            var baseName = name;
            var number = 2;
            while (workbook.Worksheets.Any(sheet => string.Equals(sheet.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                var suffix = $" ({number++})";
                name = baseName[..Math.Min(baseName.Length, 31 - suffix.Length)] + suffix;
            }
            WriteSheet(workbook.Worksheets.Add(name), group.Entries);
        }
        if (!workbook.Worksheets.Any()) WriteSheet(workbook.Worksheets.Add("명패 목록"), []);
        var temporaryPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, $".{Guid.NewGuid():N}.xlsx");
        try
        {
            workbook.SaveAs(temporaryPath);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    private static void WriteSheet(IXLWorksheet sheet, IEnumerable<NamePlateEntry> entries)
    {
        sheet.Style.Font.FontName = "맑은 고딕";
        for (var column = 0; column < Headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = Headers[column];
        }
        var row = 2;
        foreach (var entry in entries)
        {
            sheet.Cell(row, 1).Value = entry.NameText;
            sheet.Cell(row, 2).Value = entry.TitleText;
            sheet.Cell(row, 3).Value = entry.CompanyText;
            sheet.Cell(row, 4).Value = entry.BackContent;
            row++;
        }
        sheet.Range(1, 1, 1, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#334155");
        sheet.Range(1, 1, 1, 4).Style.Font.FontColor = XLColor.White;
        sheet.Range(1, 1, 1, 4).Style.Font.Bold = true;
        sheet.Row(1).Height = 26;
        sheet.Column(1).Width = 20;
        sheet.Columns(2, 3).Width = 30;
        sheet.Column(4).Width = 50;
        sheet.Columns(1, 4).Style.Alignment.WrapText = true;
        sheet.SheetView.FreezeRows(1);
    }

    public List<NamePlateEntry> Import(string path)
    {
        return ImportGroups(path).SelectMany(group => group.Entries).ToList();
    }

    public List<NamePlateGroup> ImportGroups(string path)
    {
        using var workbook = new XLWorkbook(path);
        var groups = new List<NamePlateGroup>();
        foreach (var sheet in workbook.Worksheets)
        {
            var group = new NamePlateGroup(sheet.Name);
            foreach (var entry in ReadSheet(sheet)) group.Entries.Add(entry);
            groups.Add(group);
        }
        return groups;
    }

    private static List<NamePlateEntry> ReadSheet(IXLWorksheet sheet)
    {
        var columns = Headers.Select(header =>
        {
            var matches = sheet.Row(1).CellsUsed()
                .Where(cell => cell.GetString().Trim() == header).ToList();
            if (matches.Count != 1)
                throw new InvalidDataException($"시트 '{sheet.Name}'의 첫 행에 '{header}' 열이 한 개 있어야 합니다. 엑셀 양식을 사용해주세요.");
            return matches[0].Address.ColumnNumber;
        }).ToArray();
        var entries = new List<NamePlateEntry>();
        foreach (var row in sheet.RowsUsed().Where(row => row.RowNumber() > 1))
        {
            var values = columns.Select(column => row.Cell(column).GetFormattedString()).ToArray();
            if (values.All(string.IsNullOrWhiteSpace)) continue;
            entries.Add(new NamePlateEntry(values[0], values[1], values[2]) { BackContent = values[3] });
        }
        return entries;
    }
}
