using System.Data;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class PhieuNhapService(WarehouseDb db) : IPhieuNhapService
{
    private const decimal TienToiDa = 9999999999999999.99m;
    private static readonly Expression<Func<PhieuNhap, PhanHoiPhieuNhap>> _chieuPhieu = pn => new(
        pn.Id, pn.MaPhieuNhap, pn.LoaiPhieuNhap, pn.TrangThai,
        pn.NhaCungCap == null ? null : new(pn.NhaCungCap.Id, pn.NhaCungCap.TenNhaCungCap),
        new(pn.NguoiLap.Id, pn.NguoiLap.HoTen), pn.NgayLap, pn.NgayCapNhat, pn.TongTien);

    public async Task<TrangPhieuNhap?> LayDanhSachAsync(BoLocPhieuNhap boLoc)
    {
        if (boLoc.Trang < 1 || boLoc.KichThuoc is < 1 or > 100 || boLoc.TimKiem?.Length > 250
            || (long)(boLoc.Trang - 1) * boLoc.KichThuoc > int.MaxValue
            || boLoc.NhaCungCapId is <= 0 || boLoc.TuNgay > boLoc.DenNgay
            || (boLoc.TrangThai is { } tt && !Enum.IsDefined(tt))
            || (boLoc.LoaiPhieuNhap is { } loai && !Enum.IsDefined(loai)))
            return null;

        var tatCa = db.PhieuNhaps.AsNoTracking();
        var truyVan = tatCa;
        if (boLoc.TimKiem?.Trim() is { Length: > 0 } tuKhoa)
            truyVan = truyVan.Where(pn => pn.MaPhieuNhap.Contains(tuKhoa) || pn.NguoiLap.HoTen.Contains(tuKhoa)
                || (pn.NhaCungCap != null && pn.NhaCungCap.TenNhaCungCap.Contains(tuKhoa)));
        if (boLoc.LoaiPhieuNhap is { } loaiLoc)
            truyVan = truyVan.Where(pn => pn.LoaiPhieuNhap == loaiLoc);
        if (boLoc.TrangThai is { } trangThai)
            truyVan = truyVan.Where(pn => pn.TrangThai == trangThai);
        if (boLoc.NhaCungCapId is { } nccId)
            truyVan = truyVan.Where(pn => pn.NhaCungCapId == nccId);
        if (boLoc.TuNgay is { } tuNgay)
        {
            var moc = tuNgay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            truyVan = truyVan.Where(pn => pn.NgayLap >= moc);
        }
        if (boLoc.DenNgay is { } denNgay)
        {
            var moc = denNgay.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            truyVan = truyVan.Where(pn => pn.NgayLap <= moc);
        }

        int tong = await truyVan.CountAsync();
        var duLieu = await truyVan.OrderByDescending(pn => pn.NgayLap).ThenByDescending(pn => pn.Id)
            .Skip((boLoc.Trang - 1) * boLoc.KichThuoc).Take(boLoc.KichThuoc).Select(_chieuPhieu).ToListAsync();
        var nhom = await tatCa.GroupBy(pn => pn.TrangThai).Select(g => new ThongKeNhap(g.Key, g.Count())).ToListAsync();
        var thongKe = Enum.GetValues<TrangThaiPhieuNhap>().Select(tt =>
            nhom.SingleOrDefault(n => n.TrangThai == tt) ?? new ThongKeNhap(tt, 0)).ToList();
        var tongDaNhap = await tatCa.Where(pn => pn.TrangThai == TrangThaiPhieuNhap.DaDuyet).SumAsync(pn => pn.TongTien);
        return new(duLieu, tong, boLoc.Trang, boLoc.KichThuoc, thongKe, tongDaNhap);
    }

    public Task<ChiTietNhapKho?> LayTheoIdAsync(int id) =>
        db.PhieuNhaps.AsNoTracking().Where(pn => pn.Id == id).Select(pn => new ChiTietNhapKho(
            new PhanHoiPhieuNhap(pn.Id, pn.MaPhieuNhap, pn.LoaiPhieuNhap, pn.TrangThai,
                pn.NhaCungCap == null ? null : new LuaChonNhapKho(pn.NhaCungCap.Id, pn.NhaCungCap.TenNhaCungCap),
                new LuaChonNhapKho(pn.NguoiLap.Id, pn.NguoiLap.HoTen), pn.NgayLap, pn.NgayCapNhat, pn.TongTien),
            pn.NguoiXuLy == null ? null : new LuaChonNhapKho(pn.NguoiXuLy.Id, pn.NguoiXuLy.HoTen),
            pn.NguoiHuy == null ? null : new LuaChonNhapKho(pn.NguoiHuy.Id, pn.NguoiHuy.HoTen),
            pn.NgayXuLy, pn.NgayHuy, pn.GhiChu, pn.LyDoTuChoi, pn.LyDoHuy, pn.PhienBan,
            pn.ChiTietPhieuNhaps.OrderBy(ct => ct.Id).Select(ct => new PhanHoiDongNhap(
                ct.SanPhamId, ct.SanPham.MaSanPham, ct.SanPham.TenSanPham, ct.SanPham.DonViTinh.TenDonViTinh,
                ct.SoLuong, ct.DonGia, ct.ThanhTien, ct.GhiChu)).ToList())).SingleOrDefaultAsync();

    public async Task<KetQuaPhieuNhap> TaoPhieuNhapAsync(NguoiThucHienNhap nguoi, TaoPhieuNhap yeuCau)
    {
        if (yeuCau.LoaiPhieuNhap is not { } loai || !Enum.IsDefined(loai)) return new(KetQuaNhap.DuLieuSai);
        if (loai == LoaiPhieuNhap.NhapDauKy && !nguoi.CoQuyenXuLy) return new(KetQuaNhap.KhongCoQuyen);

        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        var noiDung = await KiemTraNoiDungAsync(loai, yeuCau);
        if (noiDung.KetQua != KetQuaNhap.ThanhCong) return new(noiDung.KetQua);

        // Mã gồm ngày UTC và GUID, không phụ thuộc số hàng hoặc thứ tự request.
        var phieu = new PhieuNhap
        {
            MaPhieuNhap = $"PN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}",
            LoaiPhieuNhap = loai, NguoiLapId = nguoi.Id
        };
        GanNoiDung(phieu, yeuCau, noiDung);
        db.PhieuNhaps.Add(phieu);
        await db.SaveChangesAsync();
        var duLieu = await LayTheoIdAsync(phieu.Id);
        await giaoDich.CommitAsync();
        return new(KetQuaNhap.ThanhCong, duLieu);
    }

    public Task<KetQuaPhieuNhap> CapNhatPhieuNhapAsync(int id, NguoiThucHienNhap nguoi, SuaPhieuNhap yeuCau) =>
        XuLyAsync(id, async phieu =>
        {
            if (phieu.NguoiLapId != nguoi.Id) return KetQuaNhap.KhongCoQuyen;
            if (yeuCau.PhienBan is not null && !phieu.PhienBan.SequenceEqual(yeuCau.PhienBan))
                return KetQuaNhap.PhienBanCu;

            var noiDung = await KiemTraNoiDungAsync(phieu.LoaiPhieuNhap, yeuCau);
            if (noiDung.KetQua != KetQuaNhap.ThanhCong) return noiDung.KetQua;
            GanNoiDung(phieu, yeuCau, noiDung);
            phieu.NgayCapNhat = DateTime.UtcNow;
            return KetQuaNhap.ThanhCong;
        });

    public Task<KetQuaPhieuNhap> DuyetPhieuNhapAsync(int id, NguoiThucHienNhap nguoi)
    {
        if (!nguoi.CoQuyenXuLy) return Task.FromResult(new KetQuaPhieuNhap(KetQuaNhap.KhongCoQuyen));

        return XuLyAsync(id, async phieu =>
        {
            // Kiểm tra lại chứng từ và dữ liệu nghiệp vụ sau khi đã lấy khóa.
            var yeuCau = new NoiDungNhap(phieu.NhaCungCapId, phieu.GhiChu, phieu.ChiTietPhieuNhaps
                .Select(ct => (DongNhap?)new DongNhap(ct.SanPhamId, ct.SoLuong, ct.DonGia, ct.GhiChu)).ToList());
            var noiDung = await KiemTraNoiDungAsync(phieu.LoaiPhieuNhap, yeuCau);
            if (noiDung.KetQua != KetQuaNhap.ThanhCong) return noiDung.KetQua;
            if (noiDung.TongTien != phieu.TongTien
                || phieu.ChiTietPhieuNhaps.Any(ct => ct.ThanhTien != ct.DonGia * ct.SoLuong))
                return KetQuaNhap.DuLieuSai;

            var ids = noiDung.Dong.Select(ct => ct.SanPhamId).ToArray();
            var tonKho = await db.TonKhos.Where(tk => ids.Contains(tk.IdSanPham)).ToDictionaryAsync(tk => tk.IdSanPham);
            if (tonKho.Count != ids.Length) return KetQuaNhap.ThieuTonKho;
            if (noiDung.Dong.Any(ct => ct.SoLuong > int.MaxValue - tonKho[ct.SanPhamId].SoLuongTonKho))
                return KetQuaNhap.VuotGioiHanTonKho;

            var ngay = DateTime.UtcNow;
            foreach (var ct in noiDung.Dong)
            {
                var ton = tonKho[ct.SanPhamId];
                int truoc = ton.SoLuongTonKho;
                ton.SoLuongTonKho += ct.SoLuong;
                ton.NgayCapNhat = ngay;
                db.LichSuBienDongKhos.Add(new LichSuBienDongKho
                {
                    SanPhamId = ct.SanPhamId, LoaiBienDong = LoaiBienDongKho.Nhap, PhieuNhapId = id,
                    SoLuongThayDoi = ct.SoLuong, TonTruoc = truoc, TonSau = ton.SoLuongTonKho,
                    NguoiThucHienId = nguoi.Id, ThoiGian = ngay,
                    GhiChu = phieu.LoaiPhieuNhap == LoaiPhieuNhap.NhapDauKy ? "Nhập đầu kỳ" : "Nhập từ nhà cung cấp"
                });
            }
            phieu.TrangThai = TrangThaiPhieuNhap.DaDuyet;
            phieu.NguoiXuLyId = nguoi.Id;
            phieu.NgayXuLy = ngay;
            return KetQuaNhap.ThanhCong;
        });
    }

    public Task<KetQuaPhieuNhap> TuChoiPhieuNhapAsync(int id, NguoiThucHienNhap nguoi, string? lyDo) =>
        KetThucKhongNhapAsync(id, nguoi, lyDo, tuChoi: true);

    public Task<KetQuaPhieuNhap> HuyPhieuNhapAsync(int id, NguoiThucHienNhap nguoi, string? lyDo) =>
        KetThucKhongNhapAsync(id, nguoi, lyDo, tuChoi: false);

    private Task<KetQuaPhieuNhap> KetThucKhongNhapAsync(int id, NguoiThucHienNhap nguoi, string? lyDo, bool tuChoi)
    {
        var noiDung = ChuanHoa(lyDo);
        if (noiDung is null || noiDung.Length > 500) return Task.FromResult(new KetQuaPhieuNhap(KetQuaNhap.DuLieuSai));

        return XuLyAsync(id, phieu =>
        {
            if (!nguoi.CoQuyenXuLy && (tuChoi || phieu.NguoiLapId != nguoi.Id))
                return Task.FromResult(KetQuaNhap.KhongCoQuyen);

            if (tuChoi)
            {
                phieu.TrangThai = TrangThaiPhieuNhap.TuChoi;
                phieu.NguoiXuLyId = nguoi.Id;
                phieu.NgayXuLy = DateTime.UtcNow;
                phieu.LyDoTuChoi = noiDung;
            }
            else
            {
                phieu.TrangThai = TrangThaiPhieuNhap.DaHuy;
                phieu.NguoiHuyId = nguoi.Id;
                phieu.NgayHuy = DateTime.UtcNow;
                phieu.LyDoHuy = noiDung;
            }
            return Task.FromResult(KetQuaNhap.ThanhCong);
        });
    }

    private async Task<KetQuaPhieuNhap> XuLyAsync(int id, Func<PhieuNhap, Task<KetQuaNhap>> xuLy)
    {
        // Cùng thứ tự khóa với sản phẩm và danh bạ. Đọc chứng từ sau khi lấy khóa để thấy lần sửa gần nhất.
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        var phieu = await db.PhieuNhaps.Include(pn => pn.ChiTietPhieuNhaps).SingleOrDefaultAsync(pn => pn.Id == id);
        if (phieu is null) return new(KetQuaNhap.KhongTimThay);
        if (phieu.TrangThai != TrangThaiPhieuNhap.ChoDuyet) return new(KetQuaNhap.DaXuLy);

        var ketQua = await xuLy(phieu);
        if (ketQua != KetQuaNhap.ThanhCong) return new(ketQua);

        // Phiếu, tồn kho và lịch sử cùng commit. Dispose rollback nếu bất kỳ thao tác nào ném lỗi.
        await db.SaveChangesAsync();
        var duLieu = await LayTheoIdAsync(id);
        await giaoDich.CommitAsync();
        return new(ketQua, duLieu);
    }

    private async Task<NoiDungHopLe> KiemTraNoiDungAsync(LoaiPhieuNhap loai, NoiDungNhap yeuCau)
    {
        if (!Enum.IsDefined(loai) || ChuanHoa(yeuCau.GhiChu)?.Length > 500 || yeuCau.ChiTiet is not { Count: > 0 })
            return new(KetQuaNhap.DuLieuSai);

        var ids = new HashSet<int>();
        var dong = new List<ChiTietPhieuNhap>();
        decimal tong = 0;
        foreach (var ct in yeuCau.ChiTiet)
        {
            if (ct is null || ct.SanPhamId <= 0 || !ids.Add(ct.SanPhamId) || ct.SoLuong <= 0
                || ct.DonGia is not (>= 0 and <= TienToiDa) || decimal.Round(ct.DonGia.Value, 2) != ct.DonGia.Value
                || ChuanHoa(ct.GhiChu)?.Length > 250)
                return new(KetQuaNhap.DuLieuSai);

            decimal thanhTien = ct.SoLuong * ct.DonGia.Value;
            if (thanhTien > TienToiDa - tong) return new(KetQuaNhap.DuLieuSai);
            tong += thanhTien;
            dong.Add(new ChiTietPhieuNhap { SanPhamId = ct.SanPhamId, SoLuong = ct.SoLuong,
                DonGia = ct.DonGia.Value, ThanhTien = thanhTien, GhiChu = ChuanHoa(ct.GhiChu) });
        }

        if (loai == LoaiPhieuNhap.NhapNcc && (yeuCau.NhaCungCapId is not > 0
            || !await db.NhaCungCaps.AnyAsync(ncc => ncc.Id == yeuCau.NhaCungCapId && ncc.TrangThai)))
            return new(KetQuaNhap.NhaCungCapKhongHopLe);
        if (loai == LoaiPhieuNhap.NhapDauKy && yeuCau.NhaCungCapId is not null)
            return new(KetQuaNhap.DuLieuSai);

        var dangKinhDoanh = await db.SanPhams.CountAsync(sp =>
            ids.Contains(sp.Id) && sp.TrangThai == TrangThaiSanPham.DangKinhDoanh);
        if (dangKinhDoanh != ids.Count) return new(KetQuaNhap.SanPhamKhongHopLe);

        if (loai == LoaiPhieuNhap.NhapDauKy)
        {
            var ton = await db.TonKhos.AsNoTracking().Where(tk => ids.Contains(tk.IdSanPham))
                .Select(tk => tk.SoLuongTonKho).ToListAsync();
            if (ton.Count != ids.Count) return new(KetQuaNhap.ThieuTonKho);

            // Tồn bằng 0 vẫn có thể là kết quả đã xuất hết. Đối chiếu cả lịch sử và chứng từ đã duyệt.
            if (ton.Any(soLuong => soLuong != 0)
                || await db.LichSuBienDongKhos.AnyAsync(ls => ids.Contains(ls.SanPhamId)
                    && (ls.LoaiBienDong == LoaiBienDongKho.Nhap || ls.LoaiBienDong == LoaiBienDongKho.Xuat))
                || await db.ChiTietPhieuNhaps.AnyAsync(ct => ids.Contains(ct.SanPhamId)
                    && ct.PhieuNhap.TrangThai == TrangThaiPhieuNhap.DaDuyet)
                || await db.ChiTietPhieuXuats.AnyAsync(ct => ids.Contains(ct.SanPhamId)
                    && ct.PhieuXuat.TrangThai == TrangThaiPhieuXuat.DaDuyet))
                return new(KetQuaNhap.KhongDuDieuKienDauKy);
        }
        return new(KetQuaNhap.ThanhCong, dong, tong);
    }

    private void GanNoiDung(PhieuNhap phieu, NoiDungNhap yeuCau, NoiDungHopLe noiDung)
    {
        phieu.NhaCungCapId = yeuCau.NhaCungCapId;
        phieu.GhiChu = ChuanHoa(yeuCau.GhiChu);
        phieu.TongTien = noiDung.TongTien;

        // Giữ dòng có cùng sản phẩm để unique index không xung đột giữa INSERT và DELETE.
        var theoSanPham = noiDung.Dong.ToDictionary(ct => ct.SanPhamId);
        foreach (var cu in phieu.ChiTietPhieuNhaps.ToList())
        {
            if (!theoSanPham.Remove(cu.SanPhamId, out var moi))
            {
                phieu.ChiTietPhieuNhaps.Remove(cu);
                db.ChiTietPhieuNhaps.Remove(cu);
                continue;
            }
            cu.SoLuong = moi.SoLuong;
            cu.DonGia = moi.DonGia;
            cu.ThanhTien = moi.ThanhTien;
            cu.GhiChu = moi.GhiChu;
        }
        foreach (var moi in theoSanPham.Values) phieu.ChiTietPhieuNhaps.Add(moi);
    }

    private static string? ChuanHoa(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private record NoiDungHopLe(KetQuaNhap KetQua, IReadOnlyList<ChiTietPhieuNhap> Dong, decimal TongTien)
    {
        public NoiDungHopLe(KetQuaNhap ketQua) : this(ketQua, [], 0) { }
    }
}
