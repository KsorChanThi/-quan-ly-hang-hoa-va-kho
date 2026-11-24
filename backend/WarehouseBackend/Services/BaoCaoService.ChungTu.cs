using Microsoft.EntityFrameworkCore;
using WarehouseBackend.DTOs;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed partial class BaoCaoService
{
    private async Task<CacBangBaoCao> LayNhapAsync(KyBaoCao ky, YeuCauBang yc)
    {
        var loc = yc.Loc;
        var phieu = db.PhieuNhaps.AsNoTracking().Where(p => p.TrangThai == TrangThaiPhieuNhap.DaDuyet &&
            p.NgayXuLy >= ky.BatDauUtc && p.NgayXuLy < ky.KetThucUtc);
        if (loc.MaPhieu?.Trim() is { Length: > 0 } ma) phieu = phieu.Where(x => x.MaPhieuNhap.Contains(ma));
        if (loc.NhaCungCapId is { } ncc) phieu = phieu.Where(x => x.NhaCungCapId == ncc);
        if (loc.LoaiNhap is { } loai) phieu = phieu.Where(x => x.LoaiPhieuNhap == loai);
        var sanPham = LocSanPham(loc);
        var dong = db.ChiTietPhieuNhaps.AsNoTracking().Where(d => phieu.Any(p => p.Id == d.PhieuNhapId));
        bool locDong = CoLocSanPham(loc);
        if (locDong) dong = dong.Where(d => sanPham.Any(sp => sp.Id == d.SanPhamId));

        // Với bộ lọc sản phẩm, gom đúng các dòng khớp và dùng thành tiền đã ghi trên từng dòng.
        var theoPhieu = dong.GroupBy(d => d.PhieuNhapId)
            .Select(g => new { Id = g.Key, SoDong = g.Count(), Tien = g.Sum(d => d.ThanhTien) });
        var chungTu = from p in phieu
            join d in theoPhieu on p.Id equals d.Id into dongPhieu
            from d in dongPhieu.DefaultIfEmpty()
            where !locDong || d!.SoDong > 0
            select new
            {
                p.Id, Ma = p.MaPhieuNhap, Loai = p.LoaiPhieuNhap, p.NhaCungCapId,
                NhaCungCap = p.NhaCungCap == null ? null : p.NhaCungCap.TenNhaCungCap,
                p.NgayLap, p.NgayXuLy, NguoiLap = p.NguoiLap.HoTen,
                NguoiDuyet = p.NguoiXuLy == null ? null : p.NguoiXuLy.HoTen,
                SoDong = (int?)d!.SoDong ?? 0, Tien = locDong ? ((decimal?)d!.Tien ?? 0) : p.TongTien
            };
        var thongKe = await chungTu.GroupBy(x => x.Loai)
            .Select(g => new { Loai = g.Key, Dem = g.Count(), Tien = g.Sum(x => x.Tien) }).ToListAsync(yc.Huy);
        var soSp = await dong.Select(d => d.SanPhamId).Distinct().CountAsync(yc.Huy);
        var nhapNcc = thongKe.SingleOrDefault(x => x.Loai == LoaiPhieuNhap.NhapNcc);
        var nhapDau = thongKe.SingleOrDefault(x => x.Loai == LoaiPhieuNhap.NhapDauKy);

        var bangCt = await LayBangAsync(yc, "ChungTu", "Chứng từ",
            [new("Mã phiếu"), new("Loại nhập"), new("Nhà cung cấp"), CotNgay("Ngày lập"), CotNgay("Ngày duyệt"),
                new("Người lập"), new("Người duyệt"), CotSo("Số dòng sản phẩm"), CotTien("Giá trị nhập (VND)")],
            chungTu.OrderByDescending(x => x.NgayXuLy).ThenByDescending(x => x.Id),
            x => new([x.Ma, TenNhap(x.Loai), x.NhaCungCap, Utc(x.NgayLap), Utc(x.NgayXuLy),
                x.NguoiLap, x.NguoiDuyet, x.SoDong, x.Tien], x.Id));
        var theoSp = dong.GroupBy(d => new
            {
                d.SanPhamId, d.SanPham.MaSanPham, d.SanPham.TenSanPham,
                DanhMuc = d.SanPham.DanhMuc.TenDanhMuc, DonVi = d.SanPham.DonViTinh.TenDonViTinh
            }).Select(g => new { g.Key, SoLuong = g.Sum(d => (long)d.SoLuong), Tien = g.Sum(d => d.ThanhTien) });
        var bangSp = await LayBangAsync(yc, "SanPham", "Theo sản phẩm",
            [.. CotSanPham(), CotSo("Số lượng nhập"), CotTien("Giá trị nhập (VND)")],
            theoSp.OrderBy(x => x.Key.MaSanPham).ThenBy(x => x.Key.SanPhamId),
            x => new([x.Key.MaSanPham, x.Key.TenSanPham, x.Key.DanhMuc, x.Key.DonVi, x.SoLuong, x.Tien]));
        var theoNcc = chungTu.Where(x => x.Loai == LoaiPhieuNhap.NhapNcc)
            .GroupBy(x => new { x.NhaCungCapId, x.NhaCungCap })
            .Select(g => new { g.Key, Dem = g.Count(), Tien = g.Sum(x => x.Tien) });
        var bangNcc = await LayBangAsync(yc, "NhaCungCap", "Theo nhà cung cấp",
            [new("Nhà cung cấp"), CotSo("Số phiếu"), CotTien("Giá trị nhập (VND)")],
            theoNcc.OrderBy(x => x.Key.NhaCungCap).ThenBy(x => x.Key.NhaCungCapId),
            x => new([x.Key.NhaCungCap ?? "Không xác định", x.Dem, x.Tien]));
        return new("Báo cáo nhập kho", [
            new("Phiếu đã duyệt", thongKe.Sum(x => x.Dem)), new("Phiếu nhập nhà cung cấp", nhapNcc?.Dem ?? 0),
            new("Phiếu nhập đầu kỳ", nhapDau?.Dem ?? 0), new("Sản phẩm được nhập", soSp),
            new("Giá trị nhập", thongKe.Sum(x => x.Tien), "money"),
            new("Giá trị nhập nhà cung cấp", nhapNcc?.Tien ?? 0, "money"),
            new("Giá trị nhập đầu kỳ", nhapDau?.Tien ?? 0, "money")], CacBang(bangCt, bangSp, bangNcc));
    }

    private async Task<CacBangBaoCao> LayXuatAsync(KyBaoCao ky, YeuCauBang yc)
    {
        var loc = yc.Loc;
        var phieu = db.PhieuXuats.AsNoTracking().Where(p => p.TrangThai == TrangThaiPhieuXuat.DaDuyet &&
            p.NgayXuLy >= ky.BatDauUtc && p.NgayXuLy < ky.KetThucUtc);
        if (loc.MaPhieu?.Trim() is { Length: > 0 } ma) phieu = phieu.Where(x => x.MaPhieuXuat.Contains(ma));
        if (loc.LyDoXuat is { } loai) phieu = phieu.Where(x => x.LoaiLyDoXuat == loai);
        var sanPham = LocSanPham(loc);
        var dong = db.ChiTietPhieuXuats.AsNoTracking().Where(d => phieu.Any(p => p.Id == d.PhieuXuatId));
        bool locDong = CoLocSanPham(loc);
        if (locDong) dong = dong.Where(d => sanPham.Any(sp => sp.Id == d.SanPhamId));

        var theoPhieu = dong.GroupBy(d => d.PhieuXuatId).Select(g => new { Id = g.Key, SoDong = g.Count() });
        var chungTu = from p in phieu
            join d in theoPhieu on p.Id equals d.Id into dongPhieu
            from d in dongPhieu.DefaultIfEmpty()
            where !locDong || d!.SoDong > 0
            select new
            {
                p.Id, Ma = p.MaPhieuXuat, Loai = p.LoaiLyDoXuat, p.LyDoChiTiet, p.NgayLap, p.NgayXuLy,
                NguoiLap = p.NguoiLap.HoTen, NguoiDuyet = p.NguoiXuLy == null ? null : p.NguoiXuLy.HoTen,
                SoDong = (int?)d!.SoDong ?? 0
            };
        var thongKe = await chungTu.GroupBy(x => x.Loai)
            .Select(g => new { Loai = g.Key, Dem = g.Count() }).ToDictionaryAsync(x => x.Loai, x => x.Dem, yc.Huy);
        var lyDo = Enum.GetValues<LoaiLyDoXuat>().Concat(thongKe.Keys.Where(x => !Enum.IsDefined(x)))
            .Select(x => new { Ten = TenXuat(x), Dem = thongKe.GetValueOrDefault(x) }).ToArray();
        var soSp = await dong.Select(d => d.SanPhamId).Distinct().CountAsync(yc.Huy);
        var bangCt = await LayBangAsync(yc, "ChungTu", "Chứng từ",
            [new("Mã phiếu"), new("Lý do xuất"), new("Diễn giải"), CotNgay("Ngày lập"), CotNgay("Ngày duyệt"),
                new("Người lập"), new("Người duyệt"), CotSo("Số dòng sản phẩm")],
            chungTu.OrderByDescending(x => x.NgayXuLy).ThenByDescending(x => x.Id),
            x => new([x.Ma, TenXuat(x.Loai), x.LyDoChiTiet, Utc(x.NgayLap), Utc(x.NgayXuLy), x.NguoiLap, x.NguoiDuyet, x.SoDong], x.Id));
        var theoSp = dong.GroupBy(d => new
            {
                d.SanPhamId, d.SanPham.MaSanPham, d.SanPham.TenSanPham,
                DanhMuc = d.SanPham.DanhMuc.TenDanhMuc, DonVi = d.SanPham.DonViTinh.TenDonViTinh
            }).Select(g => new { g.Key, SoLuong = g.Sum(d => (long)d.SoLuong) });
        var bangSp = await LayBangAsync(yc, "SanPham", "Theo sản phẩm", [.. CotSanPham(), CotSo("Số lượng xuất")],
            theoSp.OrderBy(x => x.Key.MaSanPham).ThenBy(x => x.Key.SanPhamId),
            x => new([x.Key.MaSanPham, x.Key.TenSanPham, x.Key.DanhMuc, x.Key.DonVi, x.SoLuong]));
        BangBaoCao? bangLyDo = yc.Lay("LyDoXuat") ? new("LyDoXuat", "Theo lý do xuất", [new("Lý do"), CotSo("Số phiếu")],
            (yc.Excel ? lyDo : lyDo.Skip((yc.Loc.Trang - 1) * yc.Loc.KichThuoc).Take(yc.Loc.KichThuoc))
                .Select(x => new DongBaoCao([x.Ten, x.Dem])).ToArray(), lyDo.Length) : null;
        return new("Báo cáo xuất kho", [new("Phiếu đã duyệt", thongKe.Values.Sum()), new("Sản phẩm được xuất", soSp),
            .. lyDo.Select(x => new ChiSoBaoCao(x.Ten, x.Dem))], CacBang(bangCt, bangSp, bangLyDo));
    }

    private IQueryable<SanPham> LocSanPham(BoLocBaoCao loc)
    {
        var query = db.SanPhams.AsNoTracking();
        if (loc.IdDanhMuc is { } dm) query = query.Where(x => x.IdDanhMuc == dm);
        if (loc.TimKiem?.Trim() is { Length: > 0 } tuKhoa)
            query = query.Where(x => x.MaSanPham.Contains(tuKhoa) || x.TenSanPham.Contains(tuKhoa));
        return query;
    }

    private static bool CoLocSanPham(BoLocBaoCao loc) => loc.IdDanhMuc.HasValue || !string.IsNullOrWhiteSpace(loc.TimKiem);
    private static CotBaoCao[] CotSanPham() => [new("Mã sản phẩm"), new("Tên sản phẩm"), new("Danh mục"), new("Đơn vị tính")];
}
