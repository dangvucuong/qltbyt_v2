namespace QLTBYT.API.Services;

public sealed record ExcelImportIssue(string Column, string Message, string Fix);
public sealed record ExcelImportRow(int RowNumber, string[] Values, List<ExcelImportIssue> Issues);
public sealed record ExcelImportReport(string[] Headers, List<ExcelImportRow> Rows, string? FileError = null);

public sealed class ExcelImportValidationException : InvalidOperationException
{
    public ExcelImportReport Report { get; }

    public ExcelImportValidationException(ExcelImportReport report)
        : base(report.FileError ?? "Tệp có dòng lỗi. Chưa nhập bản ghi nào.")
    {
        Report = report;
    }
}
