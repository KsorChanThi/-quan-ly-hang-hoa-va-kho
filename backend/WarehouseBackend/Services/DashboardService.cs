using System.Data;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

/// <summary>Đọc chỉ số hiện tại và hoạt động đã duyệt cho trang tổng quan.</summary>
public sealed class DashboardService(WarehouseDb db, ITonKhoService tonKho, ThoiGianBaoCao thoiGian) : IDashboardService
{
    public async Task<TongQuanDashboard> LayThongKeTongQuanAsync(CancellationToken huy)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy);
        var thongKe = await tonKho.LayThongKeTonKhoAsync(huy);
        var canhBao = await tonKho.LayDanhSachCanhBaoAsync(new(null, null, null, 1, 5), huy);
        var nhap = await db.PhieuNhaps.CountAsync(p => p.TrangThai == TrangThaiPhieuNhap.ChoDuyet, huy);
        var xuat = await db.PhieuXuats.CountAsync(p => p.TrangThai == TrangThaiPhieuXuat.ChoDuyet, huy);
        await giaoDich.CommitAsync(huy);
        return new(thongKe, nhap, xuat, canhBao!.DuLieu);
    }

    public async Task<HoatDongDashboard?> LayBieuDoHoatDongAsync(BoLocKyBaoCao loc, CancellationToken huy)
    {
        if (thoiGian.LayKy(loc) is not { } ky) return null;
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy);
        // Gom theo ngày Việt Nam trong SQL để mỗi ngày chỉ trả vài dòng thống kê.
        var nhap = await db.PhieuNhaps.AsNoTracking().Where(p => p.TrangThai == TrangThaiPhieuNhap.DaDuyet &&
                p.NgayXuLy >= ky.BatDauUtc && p.NgayXuLy < ky.KetThucUtc)
            .GroupBy(p => new { Ngay = p.NgayXuLy!.Value.AddHours(7).Date, p.LoaiPhieuNhap })
            .Select(g => new { g.Key.Ngay, g.Key.LoaiPhieuNhap, SoPhieu = g.Count(), GiaTri = g.Sum(p => p.TongTien) })
            .ToListAsync(huy);
        var xuat = await db.PhieuXuats.AsNoTracking().Where(p => p.TrangThai == TrangThaiPhieuXuat.DaDuyet &&
                p.NgayXuLy >= ky.BatDauUtc && p.NgayXuLy < ky.KetThucUtc)
            .GroupBy(p => p.NgayXuLy!.Value.AddHours(7).Date)
            .Select(g => new { Ngay = g.Key, SoPhieu = g.Count() }).ToListAsync(huy);
        await giaoDich.CommitAsync(huy);

        bool theoThang = ky.DenNgay.DayNumber - ky.TuNgay.DayNumber >= 62;
        DateOnly LayMoc(DateOnly ngay) => theoThang ? new(ngay.Year, ngay.Month, 1) : ngay;
        var nhapTheoMoc = nhap.GroupBy(x => LayMoc(DateOnly.FromDateTime(x.Ngay))).ToDictionary(g => g.Key, g => g.Sum(x => x.SoPhieu));
        var xuatTheoMoc = xuat.GroupBy(x => LayMoc(DateOnly.FromDateTime(x.Ngay))).ToDictionary(g => g.Key, g => g.Sum(x => x.SoPhieu));
        var bieuDo = new List<MocHoatDong>();
        for (var moc = LayMoc(ky.TuNgay); moc <= ky.DenNgay; moc = theoThang ? moc.AddMonths(1) : moc.AddDays(1))
            bieuDo.Add(new(moc, nhapTheoMoc.GetValueOrDefault(moc), xuatTheoMoc.GetValueOrDefault(moc)));

        return new(ky, theoThang, nhap.Sum(x => x.SoPhieu), xuat.Sum(x => x.SoPhieu), nhap.Sum(x => x.GiaTri),
            nhap.Where(x => x.LoaiPhieuNhap == LoaiPhieuNhap.NhapNcc).Sum(x => x.GiaTri),
            nhap.Where(x => x.LoaiPhieuNhap == LoaiPhieuNhap.NhapDauKy).Sum(x => x.GiaTri), bieuDo);
    }

    public async Task<TrangDuLieuKho<PhanHoiBienDong>> LayHoatDongGanDayAsync(CancellationToken huy) =>
        (await tonKho.LayLichSuBienDongAsync(new(null, null, null, null, null, null, null, 1, 10), null, huy))!.TrangDuLieu!;
}
