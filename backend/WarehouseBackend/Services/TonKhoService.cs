using System.Data;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class TonKhoService(WarehouseDb db, ILogger<TonKhoService> logger) : ITonKhoService
{
    private IQueryable<PhanHoiTonKho> TruyVanTonKho() =>
        from sp in db.SanPhams.AsNoTracking()
        let ton = sp.TonKho == null ? (int?)null : sp.TonKho.SoLuongTonKho
        // Nhận diện dữ liệu bất thường trước khi phân loại, đặc biệt không coi dòng tồn bị thiếu là 0.
        let loi = ton == null ? LoiDuLieuTonKho.ThieuBanGhi : ton < 0 ? LoiDuLieuTonKho.TonAm
            : sp.TonKhoToiThieu < 0 || sp.TonKhoToiThieu > 10000 ? LoiDuLieuTonKho.NguongSai : (LoiDuLieuTonKho?)null
        select new PhanHoiTonKho
        {
            Id = sp.Id, Ma = sp.MaSanPham, Ten = sp.TenSanPham, IdDanhMuc = sp.IdDanhMuc,
            TenDanhMuc = sp.DanhMuc.TenDanhMuc, DonViTinh = sp.DonViTinh.TenDonViTinh,
            SoLuongTonKho = ton, TonKhoToiThieu = sp.TonKhoToiThieu, TrangThai = sp.TrangThai,
            NgayCapNhat = sp.TonKho == null ? null : sp.TonKho.NgayCapNhat, LoiDuLieu = loi,
            TinhTrang = loi != null ? TinhTrangTonKho.BatThuong : ton == 0 ? TinhTrangTonKho.HetHang
                : ton <= sp.TonKhoToiThieu ? TinhTrangTonKho.TonThap : TinhTrangTonKho.DuHang
        };

    public Task<TrangDuLieuKho<PhanHoiTonKho>?> LayDanhSachTonKhoAsync(BoLocTonKho loc, CancellationToken huy)
    {
        if (!TrangHopLe(loc.Trang, loc.KichThuoc) || loc.TimKiem?.Length > 250 || loc.IdDanhMuc is <= 0
            || (loc.TrangThai is { } tt && !Enum.IsDefined(tt)) || (loc.TinhTrang is { } tinh && !Enum.IsDefined(tinh)))
            return Task.FromResult<TrangDuLieuKho<PhanHoiTonKho>?>(null);

        var query = LocTonKho(loc.TimKiem, loc.IdDanhMuc);
        if (loc.TrangThai is { } trangThai) query = query.Where(sp => sp.TrangThai == trangThai);
        if (loc.TinhTrang is { } tinhTrang) query = query.Where(sp => sp.TinhTrang == tinhTrang);
        return LayTrangTonKhoAsync(query.OrderBy(sp => sp.Id), loc.Trang, loc.KichThuoc, huy);
    }

    public async Task<PhanHoiTonKho?> LayChiTietTonKhoAsync(int id, CancellationToken huy)
    {
        var sp = await TruyVanTonKho().SingleOrDefaultAsync(x => x.Id == id, huy);
        if (sp?.LoiDuLieu is not null) GhiLoi(sp);
        return sp;
    }

    public async Task<ThongKeTonKho> LayThongKeTonKhoAsync(CancellationToken huy)
    {
        // Gom nhóm trên SQL Server, độc lập với trang và bộ lọc đang hiển thị.
        var nhom = await TruyVanTonKho().GroupBy(sp => new { sp.TrangThai, sp.TinhTrang })
            .Select(g => new { g.Key.TrangThai, g.Key.TinhTrang, SoLuong = g.Count() }).ToListAsync(huy);
        var kinhDoanh = nhom.Where(x => x.TrangThai == TrangThaiSanPham.DangKinhDoanh).ToArray();
        int Dem(TinhTrangTonKho tinh) => kinhDoanh.Where(x => x.TinhTrang == tinh).Sum(x => x.SoLuong);
        int het = Dem(TinhTrangTonKho.HetHang), thap = Dem(TinhTrangTonKho.TonThap);
        int batThuong = nhom.Where(x => x.TinhTrang == TinhTrangTonKho.BatThuong).Sum(x => x.SoLuong);
        if (batThuong > 0) logger.LogWarning("Thống kê có {Tong} sản phẩm có dữ liệu tồn bất thường.", batThuong);
        return new(nhom.Sum(x => x.SoLuong), kinhDoanh.Sum(x => x.SoLuong), Dem(TinhTrangTonKho.DuHang),
            thap, het, thap + het, Dem(TinhTrangTonKho.BatThuong), batThuong);
    }

    public Task<TrangDuLieuKho<PhanHoiTonKho>?> LayDanhSachCanhBaoAsync(BoLocCanhBao loc, CancellationToken huy)
    {
        if (!TrangHopLe(loc.Trang, loc.KichThuoc) || loc.TimKiem?.Length > 250 || loc.IdDanhMuc is <= 0
            || loc.TinhTrang is not (null or TinhTrangTonKho.HetHang or TinhTrangTonKho.TonThap))
            return Task.FromResult<TrangDuLieuKho<PhanHoiTonKho>?>(null);

        var query = LocTonKho(loc.TimKiem, loc.IdDanhMuc).Where(sp => sp.TrangThai == TrangThaiSanPham.DangKinhDoanh
            && (sp.TinhTrang == TinhTrangTonKho.HetHang || sp.TinhTrang == TinhTrangTonKho.TonThap));
        if (loc.TinhTrang is { } tinh) query = query.Where(sp => sp.TinhTrang == tinh);
        return LayTrangTonKhoAsync(query.OrderBy(sp => sp.TinhTrang).ThenBy(sp => sp.Id), loc.Trang, loc.KichThuoc, huy);
    }

    public async Task<KetQuaLichSuKho?> LayLichSuBienDongAsync(BoLocBienDong loc, int? sanPhamId, CancellationToken huy)
    {
        if (!TrangHopLe(loc.Trang, loc.KichThuoc) || loc.TimKiem?.Length > 250 || loc.MaChungTu?.Length > 50
            || loc.SanPhamId is <= 0 || loc.NguoiThucHienId is <= 0 || loc.TuNgay > loc.DenNgay
            || (loc.LoaiBienDong is { } loai && !Enum.IsDefined(loai))
            || (sanPhamId.HasValue && loc.SanPhamId.HasValue && sanPhamId != loc.SanPhamId)) return null;

        // Giao dịch chỉ đọc giữ số đếm và trang nhất quán; không lấy khóa ứng dụng của luồng ghi.
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy);
        var id = sanPhamId ?? loc.SanPhamId;
        if (sanPhamId.HasValue && !await db.SanPhams.AnyAsync(sp => sp.Id == sanPhamId, huy)) return new(false, null);
        var query = LocLichSu(loc, id);
        var tong = await query.CountAsync(huy);
        // Chỉ gắn liên kết khi quan hệ và loại biến động nhất quán. Trả nguyên tồn trước, tồn sau và dấu đã lưu.
        var ds = await query.OrderByDescending(ls => ls.ThoiGian).ThenByDescending(ls => ls.Id)
            .Skip((loc.Trang - 1) * loc.KichThuoc).Take(loc.KichThuoc)
            .Select(ls => new PhanHoiBienDong(ls.Id, ls.SanPhamId, ls.SanPham.MaSanPham, ls.SanPham.TenSanPham,
                ls.SanPham.DonViTinh.TenDonViTinh, ls.LoaiBienDong, ls.SoLuongThayDoi, ls.TonTruoc, ls.TonSau, ls.ThoiGian,
                ls.NguoiThucHienId, ls.NguoiThucHien.HoTen,
                ls.LoaiBienDong == LoaiBienDongKho.Nhap && ls.PhieuNhap != null && ls.PhieuXuatId == null
                    ? new ChungTuBienDong(ls.PhieuNhap.Id, ls.PhieuNhap.MaPhieuNhap, LoaiBienDongKho.Nhap, ls.PhieuNhap.LoaiPhieuNhap)
                    : ls.LoaiBienDong == LoaiBienDongKho.Xuat && ls.PhieuXuat != null && ls.PhieuNhapId == null
                        ? new ChungTuBienDong(ls.PhieuXuat.Id, ls.PhieuXuat.MaPhieuXuat, LoaiBienDongKho.Xuat, null) : null,
                ls.GhiChu)).ToListAsync(huy);
        await giaoDich.CommitAsync(huy);
        return new(true, new(ds, tong, loc.Trang, loc.KichThuoc));
    }

    // Áp dụng cùng bộ lọc cho số đếm và trang lịch sử trong giao dịch đọc.
    private IQueryable<LichSuBienDongKho> LocLichSu(BoLocBienDong loc, int? id)
    {
        var query = db.LichSuBienDongKhos.AsNoTracking();
        if (id.HasValue) query = query.Where(ls => ls.SanPhamId == id);
        if (loc.TimKiem?.Trim() is { Length: > 0 } tk)
            query = query.Where(ls => ls.SanPham.MaSanPham.Contains(tk) || ls.SanPham.TenSanPham.Contains(tk));
        if (loc.MaChungTu?.Trim() is { Length: > 0 } ma)
            query = query.Where(ls => (ls.PhieuNhap != null && ls.PhieuNhap.MaPhieuNhap.Contains(ma))
                || (ls.PhieuXuat != null && ls.PhieuXuat.MaPhieuXuat.Contains(ma)));
        if (loc.LoaiBienDong is { } loaiLoc) query = query.Where(ls => ls.LoaiBienDong == loaiLoc);
        if (loc.NguoiThucHienId is { } nguoi) query = query.Where(ls => ls.NguoiThucHienId == nguoi);
        if (loc.TuNgay is { } tu)
        {
            var moc = tu.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(ls => ls.ThoiGian >= moc);
        }
        if (loc.DenNgay is { } den)
        {
            var moc = den.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            query = query.Where(ls => ls.ThoiGian <= moc);
        }
        return query;
    }

    internal IQueryable<PhanHoiTonKho> LocTonKho(string? tuKhoa, int? idDanhMuc)
    {
        var query = TruyVanTonKho();
        if (tuKhoa?.Trim() is { Length: > 0 } tk) query = query.Where(sp => sp.Ma.Contains(tk) || sp.Ten.Contains(tk));
        return idDanhMuc.HasValue ? query.Where(sp => sp.IdDanhMuc == idDanhMuc) : query;
    }

    private async Task<TrangDuLieuKho<PhanHoiTonKho>?> LayTrangTonKhoAsync(
        IQueryable<PhanHoiTonKho> query, int trang, int kichThuoc, CancellationToken huy)
    {
        await using var giaoDich = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy) : null;
        int tong = await query.CountAsync(huy);
        var ds = await query.Skip((trang - 1) * kichThuoc).Take(kichThuoc).ToListAsync(huy);
        if (giaoDich is not null) await giaoDich.CommitAsync(huy);
        foreach (var sp in ds.Where(sp => sp.LoiDuLieu is not null)) GhiLoi(sp);
        return new(ds, tong, trang, kichThuoc);
    }

    internal void GhiLoi(PhanHoiTonKho sp) =>
        logger.LogWarning("Tồn kho bất thường. Sản phẩm {SanPhamId} ({Ma}), lỗi {Loi}, tồn {Ton}, ngưỡng {Nguong}.",
            sp.Id, sp.Ma, sp.LoiDuLieu, sp.SoLuongTonKho, sp.TonKhoToiThieu);

    private static bool TrangHopLe(int trang, int kichThuoc) =>
        trang >= 1 && kichThuoc is >= 1 and <= 100 && (long)(trang - 1) * kichThuoc <= int.MaxValue;
}
