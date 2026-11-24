using Microsoft.EntityFrameworkCore;
using WarehouseBackend.DTOs;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed partial class BaoCaoService
{
    private async Task<CacBangBaoCao> LayTonAsync(YeuCauBang yc)
    {
        var loc = yc.Loc;
        var query = tonKho.LocTonKho(loc.TimKiem, loc.IdDanhMuc);
        if (loc.TrangThai is { } tt) query = query.Where(x => x.TrangThai == tt);
        if (loc.TinhTrang is { } tinh) query = query.Where(x => x.TinhTrang == tinh);
        // Lấy số đếm trên phạm vi lọc trước khi phân trang; dùng công thức chung của Nhiệm vụ 07.
        var nhom = await query.GroupBy(x => new { x.TrangThai, x.TinhTrang })
            .Select(g => new { g.Key.TrangThai, g.Key.TinhTrang, Dem = g.Count() }).ToListAsync(yc.Huy);
        int Dem(TinhTrangTonKho tinhTrang) => nhom.Where(x => x.TinhTrang == tinhTrang).Sum(x => x.Dem);
        int tong = nhom.Sum(x => x.Dem);
        int canhBao = nhom.Where(x => x.TrangThai == TrangThaiSanPham.DangKinhDoanh &&
            x.TinhTrang is TinhTrangTonKho.HetHang or TinhTrangTonKho.TonThap).Sum(x => x.Dem);
        var ds = await yc.PhanTrang(query.OrderBy(x => x.Id), tong).ToListAsync(yc.Huy);
        foreach (var sp in ds.Where(x => x.LoiDuLieu.HasValue)) tonKho.GhiLoi(sp);
        var bang = new BangBaoCao("TonKho", "Tồn kho hiện tại", [.. CotSanPham(), CotSo("Tồn hiện tại"),
            CotSo("Ngưỡng tối thiểu"), new("Tình trạng tồn", "status"), new("Trạng thái kinh doanh"), new("Cảnh báo")],
            ds.Select(sp => new DongBaoCao([sp.Ma, sp.Ten, sp.TenDanhMuc, sp.DonViTinh,
                sp.LoiDuLieu.HasValue ? null : sp.SoLuongTonKho, sp.TonKhoToiThieu, TenTon(sp.TinhTrang), TenTrangThai(sp.TrangThai),
                sp.ThuocPhamViCanhBao && sp.TinhTrang is TinhTrangTonKho.HetHang or TinhTrangTonKho.TonThap ? TenTon(sp.TinhTrang)
                    : sp.ThuocPhamViCanhBao && sp.LoiDuLieu.HasValue ? "Không xác định" : "—"])).ToArray(), tong);
        return new("Báo cáo tồn kho hiện tại", [new("Sản phẩm", tong), new("Đủ hàng", Dem(TinhTrangTonKho.DuHang)),
            new("Tồn thấp", Dem(TinhTrangTonKho.TonThap)), new("Hết hàng", Dem(TinhTrangTonKho.HetHang)),
            new("Cảnh báo", canhBao), new("Không xác định", Dem(TinhTrangTonKho.BatThuong))], [bang]);
    }

    private async Task<CacBangBaoCao> LayNhapXuatTonAsync(KyBaoCao ky, YeuCauBang yc)
    {
        var lichSu = db.LichSuBienDongKhos.AsNoTracking();
        var query = LocSanPham(yc.Loc).Where(sp => sp.NgayTao < ky.KetThucUtc ||
            lichSu.Any(x => x.SanPhamId == sp.Id && x.ThoiGian < ky.KetThucUtc));
        int tong = await query.CountAsync(yc.Huy);
        // Chỉ lấy sản phẩm của trang (hoặc tập xuất có giới hạn). Với mỗi sản phẩm, lấy hai mốc kề kỳ.
        var sanPham = await yc.PhanTrang(query.OrderBy(sp => sp.Id), tong).Select(sp => new
        {
            sp.Id, sp.MaSanPham, sp.TenSanPham, sp.NgayTao, DanhMuc = sp.DanhMuc.TenDanhMuc,
            DonVi = sp.DonViTinh.TenDonViTinh, TonHienTai = sp.TonKho == null ? (int?)null : sp.TonKho.SoLuongTonKho,
            Truoc = lichSu.Where(x => x.SanPhamId == sp.Id && x.ThoiGian < ky.BatDauUtc)
                .OrderByDescending(x => x.ThoiGian).ThenByDescending(x => x.Id)
                .Select(x => new MocTon(x.ThoiGian, x.LoaiBienDong, x.TonTruoc, x.TonSau, x.SoLuongThayDoi)).FirstOrDefault(),
            Sau = lichSu.Where(x => x.SanPhamId == sp.Id && x.ThoiGian >= ky.KetThucUtc)
                .OrderBy(x => x.ThoiGian).ThenBy(x => x.Id)
                .Select(x => new MocTon(x.ThoiGian, x.LoaiBienDong, x.TonTruoc, x.TonSau, x.SoLuongThayDoi)).FirstOrDefault()
        }).ToListAsync(yc.Huy);

        var ds = new List<DongBaoCao>(sanPham.Count);
        foreach (var lo in sanPham.Chunk(250))
        {
            var ketQua = lo.ToDictionary(sp => sp.Id, sp => new SoLieuKy(ky, sp.NgayTao, sp.TonHienTai, sp.Truoc, sp.Sau));
            var ids = ketQua.Keys.ToArray();
            // Duyệt theo thứ tự thật của sổ kho, giữ một trạng thái cộng dồn cho mỗi sản phẩm.
            var trongKy = lichSu.Where(x => ids.Contains(x.SanPhamId) &&
                    x.ThoiGian >= ky.BatDauUtc && x.ThoiGian < ky.KetThucUtc)
                .OrderBy(x => x.SanPhamId).ThenBy(x => x.ThoiGian).ThenBy(x => x.Id)
                .Select(x => new { x.SanPhamId, Moc = new MocTon(x.ThoiGian, x.LoaiBienDong, x.TonTruoc, x.TonSau, x.SoLuongThayDoi) });
            await foreach (var dong in trongKy.AsAsyncEnumerable().WithCancellation(yc.Huy))
                ketQua[dong.SanPhamId].Them(dong.Moc);

            foreach (var sp in lo)
            {
                var (dau, nhap, xuat, cuoi, hopLe) = ketQua[sp.Id].TongHop();
                if (!hopLe) logger.LogWarning("Không đối chiếu được sổ kho sản phẩm {SanPhamId} ({Ma}) trong kỳ {TuNgay}–{DenNgay}.",
                    sp.Id, sp.MaSanPham, ky.TuNgay, ky.DenNgay);
                ds.Add(new([sp.MaSanPham, sp.TenSanPham, sp.DanhMuc, sp.DonVi, dau, nhap, xuat, cuoi,
                    hopLe ? "Nhất quán" : "Không xác định"]));
            }
        }
        return new("Báo cáo nhập – xuất – tồn", [new("Sản phẩm trong phạm vi", tong)], [
            new("NhapXuatTon", "Nhập – xuất – tồn theo kỳ", [.. CotSanPham(), CotSo("Tồn đầu kỳ"), CotSo("Nhập trong kỳ"),
                CotSo("Xuất trong kỳ"), CotSo("Tồn cuối kỳ"), new("Tình trạng dữ liệu", "status")], ds, tong)]);
    }

    private sealed record MocTon(DateTime ThoiGian, LoaiBienDongKho Loai, int Truoc, int Sau, int ThayDoi)
    {
        public bool HopLe => Truoc >= 0 && Sau >= 0 && Sau == (long)Truoc + ThayDoi &&
            (Loai == LoaiBienDongKho.Nhap && ThayDoi > 0 || Loai == LoaiBienDongKho.Xuat && ThayDoi < 0);
    }

    private sealed class SoLieuKy(KyBaoCao ky, DateTime ngayTao, int? tonHienTai, MocTon? truoc, MocTon? sau)
    {
        private MocTon? _dau;
        private MocTon? _cuoi;
        private long _nhap;
        private long _xuat;
        private bool _loi;

        public void Them(MocTon moc)
        {
            if (!moc.HopLe || moc.ThoiGian < ngayTao || (_cuoi is { } cuoi && cuoi.Sau != moc.Truoc)) _loi = true;
            _dau ??= moc;
            _cuoi = moc;
            if (moc.Loai == LoaiBienDongKho.Nhap) _nhap += moc.ThayDoi;
            if (moc.Loai == LoaiBienDongKho.Xuat) _xuat -= (long)moc.ThayDoi;
        }

        public (long? Dau, long? Nhap, long? Xuat, long? Cuoi, bool HopLe) TongHop()
        {
            var mocKe = _dau ?? sau;
            // Tồn đầu ưu tiên mốc trước kỳ. Khi thiếu mốc, chỉ suy ra từ mốc kế tiếp hợp lệ
            // hoặc từ tồn 0 có căn cứ. Sản phẩm chưa tạo đầu kỳ phải bắt đầu từ 0.
            long? dau = truoc is { HopLe: true } && truoc.ThoiGian >= ngayTao ? truoc.Sau : null;
            if (truoc is null)
            {
                if (mocKe is { HopLe: true } && mocKe.ThoiGian >= ngayTao)
                    dau = ngayTao >= ky.BatDauUtc && mocKe.Truoc != 0 ? null : mocKe.Truoc;
                else if (mocKe is null && tonHienTai == 0)
                    dau = 0;
            }

            long? cuoi = dau + _nhap - _xuat;
            bool lechDau = _dau is { } dauKy && dau != dauKy.Truoc ||
                _dau is null && sau is { } sauKy && dau != sauKy.Truoc;
            bool lechCuoi = _cuoi is { } cuoiKy && cuoi != cuoiKy.Sau ||
                sau is not null && (!sau.HopLe || sau.ThoiGian < ngayTao || cuoi != sau.Truoc) ||
                sau is null && cuoi != tonHienTai;
            if (dau is null || cuoi is null || cuoi < 0 || _loi || lechDau || lechCuoi)
                return (lechDau ? null : dau, null, null, null, false);

            return (dau, _nhap, _xuat, cuoi, true);
        }
    }
}
