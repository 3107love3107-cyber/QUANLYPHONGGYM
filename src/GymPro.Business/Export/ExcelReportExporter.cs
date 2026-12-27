using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using GymPro.Domain.Models;

namespace GymPro.Business.Export;

/// <summary>
/// Xuất báo cáo doanh thu ra Excel (.xlsx) bằng OpenXML tối giản (Zip + XML), không cần thư viện ngoài.
/// Gồm 7 sheet: Tổng quan, Doanh thu tháng, Doanh thu gói, Chi tiết thanh toán, Tái đăng ký, Huấn luyện viên, Điểm danh theo giờ.
/// </summary>
public static class ExcelReportExporter
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static void Export(string path, ReportData data)
    {
        var sheets = new List<SheetBuilder>
        {
            BuildOverview(data),
            BuildMonthly(data),
            BuildPackages(data),
            BuildPayments(data),
            BuildRenewal(data),
            BuildTrainers(data),
            BuildHourly(data)
        };

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        AddEntry(zip, "[Content_Types].xml", BuildContentTypes(sheets.Count));
        AddEntry(zip, "_rels/.rels", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
</Relationships>
""");
        AddEntry(zip, "xl/workbook.xml", BuildWorkbook(sheets));
        AddEntry(zip, "xl/_rels/workbook.xml.rels", BuildWorkbookRels(sheets.Count));
        AddEntry(zip, "xl/styles.xml", StylesXml);
        for (var i = 0; i < sheets.Count; i++)
            AddEntry(zip, $"xl/worksheets/sheet{i + 1}.xml", sheets[i].ToXml());
    }

    // ------------------------------------------------------------------ Sheets
    private static SheetBuilder BuildOverview(ReportData data)
    {
        var ws = new SheetBuilder("TongQuan", new[] { 34d, 26d });
        ws.AddRow(Cell.T("BÁO CÁO KINH DOANH GYMPRO", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow(Cell.T($"Xuất lúc: {DateTime.Now:dd/MM/yyyy HH:mm}", 2));
        ws.AddRow();

        ws.AddRow(Cell.T("TỔNG QUAN HOẠT ĐỘNG", 3));
        ws.AddRow(Cell.T("Chỉ tiêu", 4), Cell.T("Giá trị", 4));
        var rMem = ws.AddRow(Cell.T("Doanh thu gói tập"), Cell.Currency(data.Summary.MembershipRevenue));
        var rPt = ws.AddRow(Cell.T("Doanh thu huấn luyện PT"), Cell.Currency(data.Summary.PtRevenue));
        ws.AddRow(Cell.T("Tổng doanh thu", 9), Cell.Fx($"SUM(B{rMem}:B{rPt})", 11));
        ws.AddRow(Cell.T("Hội viên mới"), Cell.Integer(data.Summary.NewMembers));
        ws.AddRow(Cell.T("Lượt điểm danh"), Cell.Integer(data.Summary.CheckIns));
        ws.AddRow(Cell.T("Buổi tập PT đã hoàn thành"), Cell.Integer(data.Summary.PtSessions));
        ws.AddRow(Cell.T("Thời lượng điểm danh trung bình (phút)"), Cell.Num(data.Summary.AvgDurationMinutes, 6));
        ws.AddRow();

        ws.AddRow(Cell.T("TỶ LỆ HỘI VIÊN TÁI ĐĂNG KÝ THEO THÁNG", 3));
        ws.AddRow(Cell.T("Tháng", 4), Cell.T("Đến hạn", 4), Cell.T("Tái đăng ký", 4), Cell.T("Tỷ lệ", 4));
        foreach (var r in data.RenewalRates)
            ws.AddRow(Cell.T(r.MonthKey), Cell.Integer(r.DueMembers), Cell.Integer(r.RenewedMembers), Cell.Percent(r.RenewalRate / 100m));
        ws.AddRow();
        ws.AddRow(Cell.T("Ghi chú: Tỷ lệ tái đăng ký = số hội viên có gói mới (không bị hủy) bắt đầu trong khoảng ±30 ngày quanh ngày gói cũ kết thúc / số hội viên có gói kết thúc trong tháng.", 2));
        ws.AddRow(Cell.T("Nguồn doanh thu: bảng Payments (giao dịch thực tế) — gói tập gồm gói mới, gia hạn, nâng cấp; PT gồm hợp đồng huấn luyện cá nhân. Chi tiết từng giao dịch: sheet ThanhToan.", 2));
        return ws;
    }

    private static SheetBuilder BuildMonthly(ReportData data)
    {
        var ws = new SheetBuilder("DoanhThuThang", new[] { 14d, 22d, 22d, 22d, 16d });
        ws.AddRow(Cell.T("DOANH THU THEO THÁNG", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow();
        ws.AddRow(Cell.T("Tháng", 4), Cell.T("Doanh thu gói tập", 4), Cell.T("Doanh thu PT", 4), Cell.T("Tổng doanh thu", 4), Cell.T("Số giao dịch", 4));
        var first = ws.CurrentRow + 1;
        foreach (var m in data.Monthly)
            ws.AddRow(Cell.T(m.MonthKey), Cell.Currency(m.MembershipRevenue), Cell.Currency(m.PtRevenue), Cell.Currency(m.TotalRevenue), Cell.Integer(m.TransactionCount));
        var last = ws.CurrentRow;
        if (last >= first)
            ws.AddRow(Cell.T("Tổng cộng", 9), Cell.Fx($"SUM(B{first}:B{last})", 11), Cell.Fx($"SUM(C{first}:C{last})", 11),
                Cell.Fx($"SUM(D{first}:D{last})", 11), Cell.Fx($"SUM(E{first}:E{last})", 10));
        return ws;
    }

    private static SheetBuilder BuildPackages(ReportData data)
    {
        var ws = new SheetBuilder("DoanhThuGoi", new[] { 14d, 28d, 12d, 22d, 14d });
        ws.AddRow(Cell.T("DOANH THU THEO GÓI TẬP", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow();
        ws.AddRow(Cell.T("Mã gói", 4), Cell.T("Tên gói", 4), Cell.T("Lượt bán", 4), Cell.T("Doanh thu", 4), Cell.T("Tỷ trọng", 4));
        var first = ws.CurrentRow + 1;
        var total = data.RevenueByPackage.Sum(p => p.Revenue);
        foreach (var p in data.RevenueByPackage)
            ws.AddRow(Cell.T(p.PackageCode), Cell.T(p.PackageName), Cell.Integer(p.SoldCount), Cell.Currency(p.Revenue),
                Cell.Percent(total > 0 ? p.Revenue / total : 0m));
        var last = ws.CurrentRow;
        if (last >= first)
            ws.AddRow(Cell.T("Tổng cộng", 9), Cell.T("", 9), Cell.Fx($"SUM(C{first}:C{last})", 10),
                Cell.Fx($"SUM(D{first}:D{last})", 11), Cell.Percent(total > 0 ? 1m : 0m, 12));
        return ws;
    }

    private static SheetBuilder BuildPayments(ReportData data)
    {
        var ws = new SheetBuilder("ThanhToan", new[] { 14d, 20d, 12d, 26d, 18d, 34d, 18d, 18d, 16d, 26d });
        ws.AddRow(Cell.T("CHI TIẾT GIAO DỊCH THANH TOÁN", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow(Cell.T($"Nguồn: view vw_PaymentDetails (bảng Payments) - {data.Payments.Count} giao dịch", 2));
        ws.AddRow();
        ws.AddRow(Cell.T("Mã GD", 4), Cell.T("Thời gian", 4), Cell.T("Mã HV", 4), Cell.T("Hội viên", 4), Cell.T("Loại giao dịch", 4),
            Cell.T("Nội dung", 4), Cell.T("Phương thức", 4), Cell.T("Số tiền", 4), Cell.T("Người thu", 4), Cell.T("Ghi chú", 4));
        var first = ws.CurrentRow + 1;
        foreach (var p in data.Payments)
            ws.AddRow(Cell.T(p.PaymentCode), Cell.T(p.PaidAt.ToString("dd/MM/yyyy HH:mm")), Cell.T(p.MemberCode), Cell.T(p.MemberName),
                Cell.T(p.PaymentTypeText), Cell.T(p.Description), Cell.T(p.PaymentMethodText), Cell.Currency(p.Amount),
                Cell.T(p.CreatedByName), Cell.T(p.Notes ?? string.Empty));
        var last = ws.CurrentRow;
        if (last >= first)
            ws.AddRow(Cell.T("Tổng cộng", 9), Cell.T("", 9), Cell.T("", 9), Cell.T("", 9), Cell.T("", 9), Cell.T("", 9), Cell.T("", 9),
                Cell.Fx($"SUM(H{first}:H{last})", 11), Cell.T("", 9), Cell.T("", 9));
        else
            ws.AddRow(Cell.T("Không có giao dịch thanh toán nào trong kỳ báo cáo.", 2));
        return ws;
    }

    private static SheetBuilder BuildRenewal(ReportData data)
    {
        var ws = new SheetBuilder("TaiDangKy", new[] { 14d, 14d, 16d, 20d, 14d });
        ws.AddRow(Cell.T("TỶ LỆ HỘI VIÊN TÁI ĐĂNG KÝ THEO THÁNG", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow();
        ws.AddRow(Cell.T("Tháng", 4), Cell.T("Đến hạn", 4), Cell.T("Tái đăng ký", 4), Cell.T("Không tái đăng ký", 4), Cell.T("Tỷ lệ", 4));
        var first = ws.CurrentRow + 1;
        foreach (var r in data.RenewalRates)
            ws.AddRow(Cell.T(r.MonthKey), Cell.Integer(r.DueMembers), Cell.Integer(r.RenewedMembers), Cell.Integer(r.LostMembers), Cell.Percent(r.RenewalRate / 100m));
        var last = ws.CurrentRow;
        if (last >= first)
        {
            var totalDue = data.RenewalRates.Sum(r => r.DueMembers);
            var totalRenewed = data.RenewalRates.Sum(r => r.RenewedMembers);
            ws.AddRow(Cell.T("Tổng cộng", 9), Cell.Fx($"SUM(B{first}:B{last})", 10), Cell.Fx($"SUM(C{first}:C{last})", 10),
                Cell.Fx($"SUM(D{first}:D{last})", 10), Cell.Percent(totalDue > 0 ? (decimal)totalRenewed / totalDue : 0m, 12));
        }
        ws.AddRow();
        ws.AddRow(Cell.T("Ghi chú: Hội viên được tính là tái đăng ký nếu có gói mới (không bị hủy) bắt đầu sau gói cũ và trong khoảng ±30 ngày quanh ngày gói cũ kết thúc (bao gồm gia hạn sớm).", 2));
        return ws;
    }

    private static SheetBuilder BuildTrainers(ReportData data)
    {
        var ws = new SheetBuilder("HuanLuyenVien", new[] { 14d, 26d, 28d, 12d, 12d });
        ws.AddRow(Cell.T("TOP HUẤN LUYỆN VIÊN THEO BUỔI TẬP", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow();
        ws.AddRow(Cell.T("Mã HLV", 4), Cell.T("Họ tên", 4), Cell.T("Chuyên môn", 4), Cell.T("Số buổi", 4), Cell.T("Số giờ", 4));
        var first = ws.CurrentRow + 1;
        foreach (var t in data.TopTrainers.Where(t => t.Sessions > 0))
            ws.AddRow(Cell.T(t.TrainerCode), Cell.T(t.FullName), Cell.T(t.Specialization), Cell.Integer(t.Sessions), Cell.Num(t.Minutes / 60m, 6));
        var last = ws.CurrentRow;
        if (last >= first)
            ws.AddRow(Cell.T("Tổng cộng", 9), Cell.T("", 9), Cell.T("", 9), Cell.Fx($"SUM(D{first}:D{last})", 10), Cell.Fx($"SUM(E{first}:E{last})", 10));
        return ws;
    }

    private static SheetBuilder BuildHourly(ReportData data)
    {
        var ws = new SheetBuilder("DiemDanhGio", new[] { 16d, 18d });
        ws.AddRow(Cell.T("PHÂN BỐ LƯỢT ĐIỂM DANH THEO KHUNG GIỜ", 1));
        ws.AddRow(Cell.T($"Kỳ báo cáo: {data.FromDate:dd/MM/yyyy} - {data.ToDate:dd/MM/yyyy}", 2));
        ws.AddRow();
        ws.AddRow(Cell.T("Khung giờ", 4), Cell.T("Lượt check-in", 4));
        var byHour = data.AttendanceByHour.GroupBy(h => h.Hour).ToDictionary(g => g.Key, g => g.Sum(x => x.CheckInCount));
        var first = ws.CurrentRow + 1;
        for (var h = 0; h < 24; h++)
            ws.AddRow(Cell.T($"{h:00}:00 - {h:00}:59"), Cell.Integer(byHour.TryGetValue(h, out var count) ? count : 0));
        var last = ws.CurrentRow;
        ws.AddRow(Cell.T("Tổng cộng", 9), Cell.Fx($"SUM(B{first}:B{last})", 10));
        return ws;
    }

    // ------------------------------------------------------------------ Package parts
    private static void AddEntry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string BuildContentTypes(int sheetCount)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        sb.Append("""<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">""");
        sb.Append("""<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>""");
        sb.Append("""<Default Extension="xml" ContentType="application/xml"/>""");
        sb.Append("""<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>""");
        sb.Append("""<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>""");
        for (var i = 1; i <= sheetCount; i++)
            sb.Append($"""<Override PartName="/xl/worksheets/sheet{i}.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>""");
        sb.Append("</Types>");
        return sb.ToString();
    }

    private static string BuildWorkbook(List<SheetBuilder> sheets)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        sb.Append("""<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">""");
        sb.Append("<sheets>");
        for (var i = 0; i < sheets.Count; i++)
            sb.Append($"""<sheet name="{sheets[i].Name}" sheetId="{i + 1}" r:id="rId{i + 1}"/>""");
        sb.Append("</sheets>");
        sb.Append("""<calcPr calcId="191029" fullCalcOnLoad="1"/>""");
        sb.Append("</workbook>");
        return sb.ToString();
    }

    private static string BuildWorkbookRels(int sheetCount)
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
        sb.Append("""<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">""");
        for (var i = 1; i <= sheetCount; i++)
            sb.Append($"""<Relationship Id="rId{i}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet{i}.xml"/>""");
        sb.Append($"""<Relationship Id="rId{sheetCount + 1}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>""");
        sb.Append("</Relationships>");
        return sb.ToString();
    }

    private const string StylesXml = """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
  <numFmts count="2">
    <numFmt numFmtId="164" formatCode="#,##0&quot; đ&quot;"/>
    <numFmt numFmtId="165" formatCode="0.0%"/>
  </numFmts>
  <fonts count="5">
    <font><sz val="11"/><color rgb="FF0F172A"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="16"/><color rgb="FF0F172A"/><name val="Calibri"/><family val="2"/></font>
    <font><i/><sz val="10"/><color rgb="FF64748B"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="12"/><color rgb="FFC2410C"/><name val="Calibri"/><family val="2"/></font>
    <font><b/><sz val="11"/><color rgb="FF0F172A"/><name val="Calibri"/><family val="2"/></font>
  </fonts>
  <fills count="3">
    <fill><patternFill patternType="none"/></fill>
    <fill><patternFill patternType="gray125"/></fill>
    <fill><patternFill patternType="solid"><fgColor rgb="FFF97316"/><bgColor indexed="64"/></patternFill></fill>
  </fills>
  <borders count="2">
    <border><left/><right/><top/><bottom/><diagonal/></border>
    <border><left style="thin"><color rgb="FFD1D5DB"/></left><right style="thin"><color rgb="FFD1D5DB"/></right><top style="thin"><color rgb="FFD1D5DB"/></top><bottom style="thin"><color rgb="FFD1D5DB"/></bottom><diagonal/></border>
  </borders>
  <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
  <cellXfs count="13">
    <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
    <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/>
    <xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/>
    <xf numFmtId="0" fontId="3" fillId="0" borderId="0" xfId="0" applyFont="1"/>
    <xf numFmtId="0" fontId="4" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
    <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="center" wrapText="1"/></xf>
    <xf numFmtId="3" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
    <xf numFmtId="164" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
    <xf numFmtId="165" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
    <xf numFmtId="0" fontId="4" fillId="0" borderId="1" xfId="0" applyFont="1" applyBorder="1" applyAlignment="1"><alignment horizontal="left" vertical="center"/></xf>
    <xf numFmtId="3" fontId="4" fillId="0" borderId="1" xfId="0" applyFont="1" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
    <xf numFmtId="164" fontId="4" fillId="0" borderId="1" xfId="0" applyFont="1" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
    <xf numFmtId="165" fontId="4" fillId="0" borderId="1" xfId="0" applyFont="1" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
  </cellXfs>
  <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
</styleSheet>
""";

    // ------------------------------------------------------------------ Helpers
    private readonly struct Cell
    {
        public string? Text { get; }
        public decimal? Number { get; }
        public string? Formula { get; }
        public int Style { get; }
        public bool IsText { get; }

        private Cell(string? text, decimal? number, string? formula, int style, bool isText)
        {
            Text = text; Number = number; Formula = formula; Style = style; IsText = isText;
        }

        public static Cell T(string? text, int style = 5) => new(text ?? string.Empty, null, null, style, true);
        public static Cell Integer(long value) => new(null, value, null, 6, false);
        public static Cell Num(decimal value, int style = 6) => new(null, value, null, style, false);
        public static Cell Currency(decimal value) => new(null, value, null, 7, false);
        public static Cell Percent(decimal fraction, int style = 8) => new(null, fraction, null, style, false);
        public static Cell Fx(string formula, int style) => new(null, null, formula, style, false);
    }

    private sealed class SheetBuilder
    {
        private readonly StringBuilder _rows = new();
        public string Name { get; }
        private readonly double[] _widths;
        public int CurrentRow { get; private set; }

        public SheetBuilder(string name, double[] widths)
        {
            Name = name;
            _widths = widths;
        }

        public int AddRow(params Cell[] cells)
        {
            CurrentRow++;
            _rows.Append($"<row r=\"{CurrentRow}\">");
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                var cellRef = $"{ColumnName(i)}{CurrentRow}";
                if (cell.IsText)
                {
                    var text = SecurityElement.Escape(cell.Text ?? string.Empty) ?? string.Empty;
                    _rows.Append($"<c r=\"{cellRef}\" s=\"{cell.Style}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{text}</t></is></c>");
                }
                else if (cell.Formula is not null)
                {
                    _rows.Append($"<c r=\"{cellRef}\" s=\"{cell.Style}\"><f>{cell.Formula}</f></c>");
                }
                else
                {
                    var number = (cell.Number ?? 0m).ToString("0.##########", Inv);
                    _rows.Append($"<c r=\"{cellRef}\" s=\"{cell.Style}\"><v>{number}</v></c>");
                }
            }
            _rows.Append("</row>");
            return CurrentRow;
        }

        public string ToXml()
        {
            var sb = new StringBuilder();
            sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>""");
            sb.Append("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""");
            sb.Append("<cols>");
            for (var i = 0; i < _widths.Length; i++)
                sb.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{_widths[i].ToString("0.#", Inv)}\" customWidth=\"1\"/>");
            sb.Append("</cols>");
            sb.Append("<sheetData>");
            sb.Append(_rows);
            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        private static string ColumnName(int zeroBasedIndex)
        {
            var n = zeroBasedIndex + 1;
            var name = string.Empty;
            while (n > 0)
            {
                var rem = (n - 1) % 26;
                name = (char)('A' + rem) + name;
                n = (n - 1) / 26;
            }
            return name;
        }
    }
}
