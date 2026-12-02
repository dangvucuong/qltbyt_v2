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
        using var workbook = new XLWorkbook(stream);
        var rows = workbook.Worksheets.First().RowsUsed().ToList();
        if (rows.Count == 0) return 0;

        var header = rows[0];
        var legacy = header.LastCellUsed().Address.ColumnNumber <= 2;
        if (!legacy && (header.Cell(1).GetString().Trim() != "Mã thiết bị" ||
                        header.Cell(2).GetString().Trim() != "Tên thiết bị"))
            throw new InvalidOperationException("Hai cột đầu phải là Mã thiết bị và Tên thiết bị.");

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in header.CellsUsed())
            if (!columns.TryAdd(cell.GetString().Trim(), cell.Address.ColumnNumber) && !legacy)
                throw new InvalidOperationException($"Tiêu đề cột bị trùng tại ô {cell.Address}.");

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
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var recognizedColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Mã thiết bị", "Tên thiết bị",
        };

        foreach (var row in rows.Skip(1))
        {
            var name = row.Cell(2).GetString().Trim();
            if (name.Length == 0)
            {
                if (!legacy) throw new InvalidOperationException($"Dòng {row.RowNumber()}: Thiếu tên thiết bị.");
                continue;
            }

            var code = row.Cell(1).GetString().Trim();
            if (code.Length > 0 && (!codes.Add(code) || await _context.Devices.AnyAsync(d => d.DeviceCode == code)))
                continue;

            string? Text(string label, int maxLength = int.MaxValue)
            {
                recognizedColumns.Add(label);
                if (!columns.TryGetValue(label, out var column)) return null;
                var value = row.Cell(column).GetString().Trim();
                if (value.Length > maxLength)
                    throw new InvalidOperationException($"Dòng {row.RowNumber()}, cột {label}: Tối đa {maxLength} ký tự.");
                return value.Length == 0 ? null : value;
            }

            int? Reference(string label, (int Id, string? Name)[] choices, bool useDefault = true)
            {
                var value = Text(label);
                if (value == null) return useDefault ? choices.FirstOrDefault().Id : null;
                if (int.TryParse(value, out var id) && choices.Any(x => x.Id == id)) return id;
                var matches = choices.Where(x => string.Equals(x.Name?.Trim(), value, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (matches.Length == 1) return matches[0].Id;
                throw new InvalidOperationException($"Dòng {row.RowNumber()}, cột {label}: Hãy nhập tên duy nhất hoặc ID hợp lệ trong phần mềm.");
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
                throw new InvalidOperationException($"Dòng {row.RowNumber()}, cột {label}: Nhập ngày theo dạng DD/MM/YYYY.");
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
                    throw new InvalidOperationException($"Dòng {row.RowNumber()}, cột {label}: Nhập số hợp lệ, không âm.");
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
                    throw new InvalidOperationException("Tài khoản chưa được phân quyền cho khoa/phòng sử dụng.");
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
            request.PutIntoUseMarker = Marker("Thời gian đưa vào sử dụng");
            request.WarrantyDueMarker = Marker("Mốc thời gian bảo hành");
            request.MaintenanceDueMarker = Marker("Mốc thời gian bảo trì");
            request.CalibrationDueMarker = Marker("Mốc thời gian hiệu chuẩn");
            request.InspectionDueMarker = Marker("Mốc thời gian kiểm định");
            request.InspectionExpiryDate = Date("Hạn kiểm định");
            request.Note = Text("Ghi chú");

            var unknownColumn = columns.Keys.FirstOrDefault(label => !recognizedColumns.Contains(label));
            if (unknownColumn != null)
                throw new InvalidOperationException($"Cột không được hỗ trợ: {unknownColumn}. Hãy dùng đúng tiêu đề trong file mẫu.");
            if (request.Classification is not (null or "A" or "B" or "C" or "D"))
                throw new InvalidOperationException($"Dòng {row.RowNumber()}: Phân loại phải là A, B, C hoặc D.");
            if (request.LocationCode is not (null or "CS1" or "CS2"))
                throw new InvalidOperationException($"Dòng {row.RowNumber()}: Vị trí phải là CS1 hoặc CS2.");
            if (request.ProcurementSource is not (null or "1" or "2" or "3" or "4" or "5"))
                throw new InvalidOperationException($"Dòng {row.RowNumber()}: Nguồn mua sắm phải là mã 1–5.");
            if (request.ReceivedDate < new DateTime(1753, 1, 1))
                throw new InvalidOperationException($"Dòng {row.RowNumber()}: Ngày tiếp nhận phải từ 01/01/1753.");

            var validation = validator.Validate(request);
            if (!validation.IsValid)
                throw new InvalidOperationException($"Dòng {row.RowNumber()}: {validation.Errors[0].ErrorMessage}");
            devices.Add(_mapper.Map<Device>(request));
        }

        _context.Devices.AddRange(devices);
        await _context.SaveChangesAsync();
        await _audit.WriteAsync(_currentUser.UserId, $"Import Excel {devices.Count} thiết bị");
        return devices.Count;
    }
}
