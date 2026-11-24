using WarehouseBackend.DTOs;

namespace WarehouseBackend.Services;

/// <summary>Chuyển ngày lịch Việt Nam sang khoảng UTC nửa mở dùng chung cho các báo cáo.</summary>
public sealed class ThoiGianBaoCao(TimeProvider dongHo)
{
    public static readonly TimeSpan MuiGio = TimeSpan.FromHours(7);
    public DateTimeOffset HienTai => dongHo.GetUtcNow().ToOffset(MuiGio);

    public KyBaoCao? LayKy(BoLocKyBaoCao loc)
    {
        var homNay = DateOnly.FromDateTime(HienTai.DateTime);
        var dauThang = new DateOnly(homNay.Year, homNay.Month, 1);
        var (tu, den) = loc.Ky switch
        {
            null or "" when loc.TuNgay.HasValue || loc.DenNgay.HasValue => (loc.TuNgay, loc.DenNgay),
            "tuy-chon" => (loc.TuNgay, loc.DenNgay),
            "hom-nay" => (homNay, homNay),
            "bay-ngay" => (homNay.AddDays(-6), homNay),
            null or "" or "thang-nay" => (dauThang, dauThang.AddMonths(1).AddDays(-1)),
            _ => ((DateOnly?)null, (DateOnly?)null)
        };
        if (tu is not { } dau || den is not { } cuoi || dau.Year < 2 || cuoi.Year >= 9999 ||
            cuoi < dau || cuoi.DayNumber - dau.DayNumber >= 366)
            return null;

        return new(dau, cuoi, SangUtc(dau), SangUtc(cuoi.AddDays(1)));
    }

    private static DateTime SangUtc(DateOnly ngay) =>
        new DateTimeOffset(ngay.ToDateTime(TimeOnly.MinValue), MuiGio).UtcDateTime;
}
