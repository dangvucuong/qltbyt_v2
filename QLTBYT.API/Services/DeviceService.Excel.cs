using System.Globalization;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.DTOs.Device;
using QLTBYT.API.Validators;

namespace QLTBYT.API.Services;

public partial class DeviceService
{
    public async Task<int> ImportDevicesFromExcelAsync(Stream stream)
    {
        using var workbook = OpenDeviceImportWorkbook(stream);
        var rows = workbook.Worksheets.First().RowsUsed().ToList();
        if (rows.Count == 0) return 0;

        var header = rows[0];
        var width = header.LastCellUsed().Address.ColumnNumber;
        var dataRows = rows.Skip(1).Where(row => row.CellsUsed()
            .Any(cell => !string.IsNullOrWhiteSpace(cell.GetString()))).ToList();
        var report = new ExcelImportReport(
            Enumerable.Range(1, width).Select(i => header.Cell(i).GetString().Trim()).ToArray(),
            dataRows.Select(row => new ExcelImportRow(row.RowNumber(),
                Enumerable.Range(1, width).Select(i => row.Cell(i).GetFormattedString()).ToArray(),
                new List<ExcelImportIssue>())).ToList());
        var legacy = width <= 2;
        if (!legacy && (header.Cell(1).GetString().Trim() != "Mã thiết bị" ||
                        header.Cell(2).GetString().Trim() != "Tên thiết bị"))
            throw new ExcelImportValidationException(report with
                { FileError = "Sửa hai tiêu đề đầu thành Mã thiết bị và Tên thiết bị theo mẫu." });

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in header.CellsUsed())
            if (!columns.TryAdd(cell.GetString().Trim(), cell.Address.ColumnNumber) && !legacy)
                throw new ExcelImportValidationException(report with
                    { FileError = $"Tiêu đề bị trùng tại ô {cell.Address}. Giữ mỗi tiêu đề một lần theo mẫu." });

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)
            : null;
        var types = await _context.DeviceTypes.OrderBy(x => x.Id).Select(x => new { x.Id, x.Name }).ToListAsync();
        var statuses = await _context.DeviceStatuses.OrderBy(x => x.Id).Select(x => new { x.Id, x.Name }).ToListAsync();
        var organizations = await _context.Organizations.OrderBy(x => x.Id).Select(x => new { x.Id, x.Name }).ToListAsync();
        var allowedOrganizations = organizations
            .Where(x => !_currentUser.MustFilterByOrganization || _currentUser.OrganizationIds.Contains(x.Id))
            .Select(x => (x.Id, x.Name)).ToArray();
        var typeChoices = types.Select(x => (x.Id, x.Name)).ToArray();
        var statusChoices = statuses.Select(x => (x.Id, x.Name)).ToArray();
        var handoverChoices = organizations.Select(x => (x.Id, x.Name)).ToArray();
        var validator = new CreateDeviceRequestValidator();
        var devices = new List<Device>();
        var duplicateRows = dataRows
            .Select(row => (Number: row.RowNumber(), Code: row.Cell(1).GetString().Trim()))
            .Where(row => row.Code.Length > 0)
            .GroupBy(row => row.Code, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .SelectMany(group => group.Select(row => row.Number)).ToHashSet();
        var recognizedColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Mã thiết bị", "Tên thiết bị",
        };

        for (var index = 0; index < dataRows.Count; index++)
        {
            var row = dataRows[index];
            var issues = report.Rows[index].Issues;
            void Issue(string column, string message, string fix) => issues.Add(new(column, message, fix));

            var name = row.Cell(2).GetString().Trim();
            if (name.Length == 0)
                Issue("Tên thiết bị", "Thiếu tên thiết bị.", "Điền tên thiết bị vào cột B.");

            var code = row.Cell(1).GetString().Trim();
            if (duplicateRows.Contains(row.RowNumber()))
                Issue("Mã thiết bị", $"Mã {code} xuất hiện nhiều lần trong tệp.",
                    "Xóa dòng lặp hoặc cấp mã riêng cho từng thiết bị.");
            if (code.Length > 0 && await _context.Devices.AnyAsync(d => d.DeviceCode != null && d.DeviceCode.Trim() == code))
                Issue("Mã thiết bị", $"Mã {code} đã tồn tại trong phần mềm.",
                    "Dùng mã chưa được sử dụng hoặc bỏ dòng nếu thiết bị đã có.");

            string? Text(string label, int maxLength = int.MaxValue)
            {
                recognizedColumns.Add(label);
                if (!columns.TryGetValue(label, out var column)) return null;
                var value = row.Cell(column).GetString().Trim();
                if (value.Length > maxLength)
                    Issue(label, $"Giá trị dài hơn {maxLength} ký tự.", $"Rút ngắn còn tối đa {maxLength} ký tự.");
                return value.Length == 0 ? null : value;
            }

            int? Reference(string label, (int Id, string? Name)[] choices, bool useDefault = true)
            {
                var value = Text(label);
                if (value == null) return useDefault ? choices.FirstOrDefault().Id : null;
                if (int.TryParse(value, out var id) && choices.Any(x => x.Id == id)) return id;
                var matches = choices.Where(x => string.Equals(x.Name?.Trim(), value, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length == 1) return matches[0].Id;
                Issue(label, $"Giá trị «{value}» không khớp duy nhất với danh mục được phép.",
                    "Nhập tên chính xác hoặc ID hợp lệ trong phần mềm.");
                return null;
            }

            DateTime? Date(string label)
            {
                var value = Text(label);
                if (value == null) return null;
                var cell = row.Cell(columns[label]);
                if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime().Date;
                if (DateTime.TryParseExact(value, new[] { "d/M/yyyy", "yyyy-MM-dd" },
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    return date;
                Issue(label, $"«{value}» không phải ngày hợp lệ.", "Nhập ngày có thật theo dạng DD/MM/YYYY, ví dụ 28/02/2026.");
                return null;
            }

            string? Marker(string label) => Date(label)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            double? Number(string label, bool whole = false)
            {
                var value = Text(label);
                if (value == null) return null;
                var cell = row.Cell(columns[label]);
                var number = cell.DataType == XLDataType.Number ? cell.GetDouble() :
                    double.TryParse(value.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture, out var parsed) ? parsed : double.NaN;
                if (!double.IsFinite(number) || number < 0 || (whole && number != Math.Truncate(number)))
                {
                    Issue(label, $"Giá trị «{value}» không hợp lệ.", whole ? "Nhập số nguyên không âm." : "Nhập số không âm.");
                    return null;
                }
                return number;
            }

            var request = new CreateDeviceRequest
            {
                DeviceCode = code.Length == 0 ? null : code,
                Name = name,
                TypeId = Reference("Chủng loại", typeChoices) ?? 0,
                StatusId = Reference("Trạng thái", statusChoices) ?? 0,
                OrganizationId = Reference("Khoa/phòng sử dụng", allowedOrganizations) ?? 0,
            };
            if (legacy)
            {
                if (_currentUser.MustFilterByOrganization && request.OrganizationId == 0)
                    Issue("Khoa/phòng sử dụng", "Tài khoản chưa được phân quyền cho khoa/phòng sử dụng.",
                        "Nhờ quản trị viên cấp quyền cho khoa/phòng trước khi nhập.");
                if (issues.Count > 0) continue;
                var legacyDevice = _mapper.Map<Device>(request);
                legacyDevice.TypeId = request.TypeId == 0 ? null : request.TypeId;
                legacyDevice.StatusId = request.StatusId == 0 ? null : request.StatusId;
                legacyDevice.OrganizationId = request.OrganizationId == 0 ? null : request.OrganizationId;
                devices.Add(legacyDevice);
                continue;
            }

            request.IdentityCode = Text("Mã tài sản", 100);
            request.DeviceGroup = Text("Phân nhóm", 500);
            request.Classification = Text("Phân loại (A–D)", 20)?.ToUpperInvariant();
            request.ConditionNote = Text("Tình trạng", 500);
            request.SpecializedName = Text("Tên chuyên dùng đặc thù", 500);
            request.ModelCode = Text("Ký hiệu / Model", 500);
            request.Serial = Text("Serial", 500);
            request.TechnicalSpecs = Text("Thông số kỹ thuật");
            request.Manufacturer = Text("Hãng sản xuất", 500);
            request.CountryOfOrigin = Text("Nước sản xuất", 500);
            request.YearOfManufacture = Text("Năm sản xuất", 50);
            request.HandoverOrgId = Reference("Đơn vị bàn giao", handoverChoices, useDefault: false);
            request.ParentDeviceCode = Text("Mã thiết bị chính (TB con)", 500);
            request.LocationCode = Text("Vị trí", 50);
            request.ProcurementSource = Text("Nguồn mua sắm", 50);
            request.MaintenanceOrgId = Reference("Hình thức bảo trì", new (int, string?)[]
            {
                (1, "Tự bảo trì"), (2, "Bảo trì cơ bản"), (3, "Bảo trì trọn gói"),
                (4, "Bảo trì cơ bản có thay thế linh kiện")
            }, useDefault: false);
            request.BiddingPackageCode = Text("Gói thầu", 50);
            request.Quantity = Number("Số lượng");
            request.Unit = Text("Đơn vị tính", 50);
            request.UnitPrice = Number("Đơn giá (VNĐ)", whole: true)?.ToString("0", CultureInfo.InvariantCulture);
            request.TotalAmount = Number("Thành tiền / nguyên giá (VNĐ)", whole: true)?.ToString("0", CultureInfo.InvariantCulture);
            request.ReceivedDate = Date("Ngày tiếp nhận");
            request.AcceptanceDate = Date("Ngày nghiệm thu");
            var putIntoUseYear = Number("Năm đưa vào sử dụng", whole: true);
            if (putIntoUseYear is >= 1000 and <= 9999)
                request.PutIntoUseYear = (int)putIntoUseYear.Value;
            else if (putIntoUseYear.HasValue)
                Issue("Năm đưa vào sử dụng", "Năm không hợp lệ.", "Nhập năm có 4 chữ số.");
            request.PutIntoUseMarker = Marker("Thời gian đưa vào sử dụng");
            request.WarrantyDueMarker = Marker("Mốc thời gian bảo hành");
            request.MaintenanceDueMarker = Marker("Mốc thời gian bảo trì");
            request.CalibrationDueMarker = Marker("Mốc thời gian hiệu chuẩn");
            request.InspectionDueMarker = Marker("Mốc thời gian kiểm định");
            request.InspectionExpiryDate = Date("Hạn kiểm định");
            request.Note = Text("Ghi chú");

            if (request.Classification is not (null or "A" or "B" or "C" or "D"))
                Issue("Phân loại (A–D)", "Mã phân loại không hợp lệ.", "Nhập A, B, C hoặc D.");
            if (request.LocationCode is not (null or "CS1" or "CS2"))
                Issue("Vị trí", "Mã vị trí không hợp lệ.", "Nhập CS1 hoặc CS2.");
            if (request.ProcurementSource is not (null or "1" or "2" or "3" or "4" or "5"))
                Issue("Nguồn mua sắm", "Mã nguồn mua sắm không hợp lệ.", "Nhập mã từ 1 đến 5 theo mẫu.");
            if (request.ReceivedDate < new DateTime(1753, 1, 1))
                Issue("Ngày tiếp nhận", "Ngày tiếp nhận nằm ngoài khoảng hỗ trợ.", "Nhập ngày từ 01/01/1753 trở đi.");

            foreach (var error in validator.Validate(request).Errors)
            {
                var (column, fix) = error.PropertyName switch
                {
                    nameof(request.DeviceCode) => ("Mã thiết bị", "Rút ngắn mã còn tối đa 50 ký tự."),
                    nameof(request.Name) => ("Tên thiết bị", "Điền tên dài từ 1 đến 500 ký tự."),
                    nameof(request.TypeId) => ("Chủng loại", "Dùng chủng loại có trong danh mục."),
                    nameof(request.StatusId) => ("Trạng thái", "Dùng trạng thái có trong danh mục."),
                    nameof(request.OrganizationId) => ("Khoa/phòng sử dụng", "Chọn khoa/phòng có trong danh mục và được cấp quyền."),
                    _ => (error.PropertyName, "Đối chiếu giá trị với hướng dẫn trong tệp mẫu.")
                };
                if (!issues.Any(issue => issue.Column == column))
                    Issue(column, error.ErrorMessage, fix);
            }
            if (issues.Count == 0) devices.Add(_mapper.Map<Device>(request));
        }

        var unknownColumn = !legacy && dataRows.Count > 0
            ? columns.Keys.FirstOrDefault(label => !recognizedColumns.Contains(label)) : null;
        if (unknownColumn != null)
            throw new ExcelImportValidationException(report with
                { FileError = $"Cột «{unknownColumn}» không được hỗ trợ. Hãy dùng đúng tiêu đề trong tệp mẫu." });
        if (report.Rows.Any(row => row.Issues.Count > 0))
            throw new ExcelImportValidationException(report);

        _context.Devices.AddRange(devices);
        await _context.SaveChangesAsync();
        if (transaction is not null) await transaction.CommitAsync();
        await _audit.WriteAsync(_currentUser.UserId, $"Import Excel {devices.Count} thiết bị");
        return devices.Count;
    }

    private static XLWorkbook OpenDeviceImportWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
        {
            throw new ExcelImportValidationException(new(Array.Empty<string>(), new(),
                "Không đọc được tệp Excel. Hãy lưu lại bằng định dạng .xlsx theo mẫu rồi tải lên."));
        }
    }
}
