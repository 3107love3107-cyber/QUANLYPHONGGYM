using System.Globalization;
using System.Text;
using GymPro.Domain.Models;

namespace GymPro.WinForms.Helpers;

/// <summary>Xuất báo cáo tổng hợp ra CSV (UTF-8 BOM, mở tốt trong Excel).</summary>
public static class CsvExporter
{
    public static void Export(string path, ReportData data)
    {
        var sb = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;

        sb.AppendLine("BAO CAO HOAT DONG GYMPRO");
        sb.AppendLine($"Ky bao cao;{data.FromDate:dd/MM/yyyy};den;{data.ToDate:dd/MM/yyyy}");
        sb.AppendLine($"Xuat luc;{DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine();

        sb.AppendLine("TONG QUAN");
        sb.AppendLine("Chi tieu;Gia tri");
        sb.AppendLine($"Doanh thu goi tap;{data.Summary.MembershipRevenue.ToString("0", inv)}");
        sb.AppendLine($"Doanh thu PT;{data.Summary.PtRevenue.ToString("0", inv)}");
        sb.AppendLine($"Tong doanh thu;{data.Summary.TotalRevenue.ToString("0", inv)}");
        sb.AppendLine($"Hoi vien moi;{data.Summary.NewMembers.ToString(inv)}");
        sb.AppendLine($"Luot diem danh;{data.Summary.CheckIns.ToString(inv)}");
        sb.AppendLine($"Buoi tap PT;{data.Summary.PtSessions.ToString(inv)}");
        sb.AppendLine($"Thoi luong diem danh trung binh (phut);{data.Summary.AvgDurationMinutes.ToString("0.#", inv)}");
        sb.AppendLine();

        sb.AppendLine("DOANH THU THEO THANG");
        sb.AppendLine("Thang;Doanh thu goi tap;Doanh thu PT;Tong doanh thu;So giao dich");
        foreach (var m in data.Monthly)
        {
            sb.AppendLine(string.Join(";",
                Csv(m.MonthKey),
                m.MembershipRevenue.ToString("0", inv),
                m.PtRevenue.ToString("0", inv),
                m.TotalRevenue.ToString("0", inv),
                m.TransactionCount.ToString(inv)));
        }
        sb.AppendLine();

        sb.AppendLine("DOANH THU THEO GOI TAP");
        sb.AppendLine("Ma goi;Ten goi;Luot ban;Doanh thu");
        foreach (var p in data.RevenueByPackage)
        {
            sb.AppendLine(string.Join(";", Csv(p.PackageCode), Csv(p.PackageName), p.SoldCount.ToString(inv), p.Revenue.ToString("0", inv)));
        }
        sb.AppendLine();

        sb.AppendLine("TY LE HOI VIEN TAI DANG KY THEO THANG");
        sb.AppendLine("Thang;Den han;Tai dang ky;Khong tai dang ky;Ty le (%)");
        foreach (var r in data.RenewalRates)
        {
            sb.AppendLine(string.Join(";", Csv(r.MonthKey), r.DueMembers.ToString(inv), r.RenewedMembers.ToString(inv),
                r.LostMembers.ToString(inv), r.RenewalRate.ToString("0.0", inv)));
        }
        sb.AppendLine();

        sb.AppendLine("TOP HUAN LUYEN VIEN");
        sb.AppendLine("Ma HLV;Ho ten;Chuyen mon;So buoi;So gio");
        foreach (var t in data.TopTrainers)
        {
            sb.AppendLine(string.Join(";", Csv(t.TrainerCode), Csv(t.FullName), Csv(t.Specialization),
                t.Sessions.ToString(inv), (t.Minutes / 60.0).ToString("0.#", inv)));
        }
        sb.AppendLine();

        sb.AppendLine("DIEM DANH THEO KHUNG GIO");
        sb.AppendLine("Khung gio;Luot check-in");
        foreach (var h in data.AttendanceByHour)
        {
            sb.AppendLine($"{h.Hour:00}:00;{h.CheckInCount.ToString(inv)}");
        }
        sb.AppendLine();

        sb.AppendLine("CO CAU HOI VIEN THEO TRANG THAI");
        sb.AppendLine("Trang thai;So luong");
        foreach (var s in data.MemberStatus)
        {
            sb.AppendLine($"{Csv(s.StatusLabel)};{s.Count.ToString(inv)}");
        }

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string Csv(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains(';') || text.Contains('"') || text.Contains('\n'))
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }
}
