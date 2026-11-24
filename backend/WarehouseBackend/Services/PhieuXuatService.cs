using System.Data;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class PhieuXuatService(WarehouseDb db) : IPhieuXuatService
{
    private static readonly Expression<Func<PhieuXuat, PhanHoiPhieuXuat>> _chieuPhieu = px => new(
        px.Id, px.MaPhieuXuat, px.LoaiLyDoXuat, px.TrangThai, new(px.NguoiLap.Id, px.NguoiLap.HoTen),
        px.NgayLap, px.NgayCapNhat, px.ChiTietPhieuXuats.Count);

    public async Task<TrangPhieuXuat?> LayDanhSachAsync(BoLocPhieuXuat boLoc)
    {
        if (boLoc.Trang < 1 || boLoc.KichThuoc is < 1 or > 100 || boLoc.TimKiem?.Length > 250
            || (long)(boLoc.Trang - 1) * boLoc.KichThuoc > int.MaxValue
            || boLoc.TuNgay > boLoc.DenNgay
            || (boLoc.TrangThai is { } tt && !Enum.IsDefined(tt))
            || (boLoc.LoaiLyDoXuat is { } loai && !Enum.IsDefined(loai)))
            return null;

        var tatCa = db.PhieuXuats.AsNoTracking();
        var truyVan = tatCa;
        if (boLoc.TimKiem?.Trim() is { Length: > 0 } tuKhoa)
            truyVan = truyVan.Where(px => px.MaPhieuXuat.Contains(tuKhoa) || px.NguoiLap.HoTen.Contains(tuKhoa));
        if (boLoc.LoaiLyDoXuat is { } lyDo)
            truyVan = truyVan.Where(px => px.LoaiLyDoXuat == lyDo);
        if (boLoc.TrangThai is { } trangThai)
            truyVan = truyVan.Where(px => px.TrangThai == trangThai);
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
        var nhom = await tatCa.GroupBy(pn => pn.TrangThai).Select(g => new ThongKeXuat(g.Key, g.Count())).ToListAsync();
        var thongKe = Enum.GetValues<TrangThaiPhieuXuat>().Select(tt =>
            nhom.SingleOrDefault(n => n.TrangThai == tt) ?? new ThongKeXuat(tt, 0)).ToList();
        return new(duLieu, tong, boLoc.Trang, boLoc.KichThuoc, thongKe);
    }

    public Task<ChiTietXuatKho?> LayTheoIdAsync(int id) =>
        db.PhieuXuats.AsNoTracking().Where(px => px.Id == id).Select(px => new ChiTietXuatKho(
            new PhanHoiPhieuXuat(px.Id, px.MaPhieuXuat, px.LoaiLyDoXuat, px.TrangThai,
                new DinhDanhXuat(px.NguoiLap.Id, px.NguoiLap.HoTen), px.NgayLap, px.NgayCapNhat, px.ChiTietPhieuXuats.Count),
            px.NguoiXuLy == null ? null : new DinhDanhXuat(px.NguoiXuLy.Id, px.NguoiXuLy.HoTen),
            px.NguoiHuy == null ? null : new DinhDanhXuat(px.NguoiHuy.Id, px.NguoiHuy.HoTen),
            px.NgayXuLy, px.NgayHuy, px.GhiChu, px.LyDoChiTiet, px.LyDoTuChoi, px.LyDoHuy, px.PhienBan,
            px.ChiTietPhieuXuats.OrderBy(ct => ct.Id).Select(ct => new PhanHoiDongXuat(
                ct.SanPhamId, ct.SanPham.MaSanPham, ct.SanPham.TenSanPham, ct.SanPham.DonViTinh.TenDonViTinh,
                ct.SoLuong, ct.GhiChu)).ToList())).SingleOrDefaultAsync();

    public async Task<IReadOnlyList<LuaChonSanPhamXuat>?> LaySanPhamPhuHopAsync(LoaiLyDoXuat? loaiLyDoXuat)
    {
        if (loaiLyDoXuat is not { } lyDo || !Enum.IsDefined(lyDo)) return null;
        return await db.SanPhams.AsNoTracking().Where(PhuHopLyDo(lyDo))
            .Where(sp => sp.TonKho != null && sp.TonKho.SoLuongTonKho > 0)
            .OrderBy(sp => sp.TenSanPham).ThenBy(sp => sp.Id)
            .Select(sp => new LuaChonSanPhamXuat(sp.Id, sp.MaSanPham, sp.TenSanPham,
                sp.DonViTinh.TenDonViTinh, sp.TrangThai, sp.TonKho!.SoLuongTonKho)).ToListAsync();
    }

    public async Task<KetQuaPhieuXuat> TaoPhieuXuatAsync(NguoiThucHienXuat nguoi, NoiDungXuat yeuCau)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        var kiemTra = await KiemTraAsync(yeuCau);
        if (kiemTra.TrangThai != KetQuaXuat.ThanhCong) return kiemTra;

        var phieu = new PhieuXuat
        {
            MaPhieuXuat = $"PX-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}", NguoiLapId = nguoi.Id
        };
        GanNoiDung(phieu, yeuCau);
        db.PhieuXuats.Add(phieu);
        await db.SaveChangesAsync();
        var duLieu = await LayTheoIdAsync(phieu.Id);
        await giaoDich.CommitAsync();
        return new(KetQuaXuat.ThanhCong, duLieu);
    }

    public Task<KetQuaPhieuXuat> CapNhatPhieuXuatAsync(int id, NguoiThucHienXuat nguoi, NoiDungXuat yeuCau) =>
        XuLyAsync(id, async phieu =>
        {
            if (phieu.NguoiLapId != nguoi.Id) return new(KetQuaXuat.KhongCoQuyen);
            if (yeuCau.PhienBan is not null && !phieu.PhienBan.SequenceEqual(yeuCau.PhienBan))
                return new(KetQuaXuat.PhienBanCu);
            var kiemTra = await KiemTraAsync(yeuCau);
            if (kiemTra.TrangThai != KetQuaXuat.ThanhCong) return kiemTra;
            GanNoiDung(phieu, yeuCau);
            phieu.NgayCapNhat = DateTime.UtcNow;
            return kiemTra;
        });

    public Task<KetQuaPhieuXuat> DuyetPhieuXuatAsync(int id, NguoiThucHienXuat nguoi)
    {
        if (!nguoi.CoQuyenXuLy) return Task.FromResult(new KetQuaPhieuXuat(KetQuaXuat.KhongCoQuyen));
        return XuLyAsync(id, async phieu =>
        {
            var yeuCau = new NoiDungXuat(phieu.LoaiLyDoXuat, phieu.LyDoChiTiet, phieu.GhiChu,
                phieu.ChiTietPhieuXuats.Select(ct => (DongXuat?)new DongXuat(ct.SanPhamId, ct.SoLuong, ct.GhiChu)).ToList());
            var kiemTra = await KiemTraAsync(yeuCau);
            if (kiemTra.TrangThai != KetQuaXuat.ThanhCong) return kiemTra;

            var ids = phieu.ChiTietPhieuXuats.Select(ct => ct.SanPhamId).ToArray();
            var tonKho = await db.TonKhos.Where(tk => ids.Contains(tk.IdSanPham)).ToDictionaryAsync(tk => tk.IdSanPham);
            var ngay = DateTime.UtcNow;
            // KiemTraAsync đã xác minh tồn cho mọi dòng dưới khóa chung trước khi cập nhật.
            foreach (var ct in phieu.ChiTietPhieuXuats)
            {
                var ton = tonKho[ct.SanPhamId];
                int truoc = ton.SoLuongTonKho;
                ton.SoLuongTonKho -= ct.SoLuong;
                ton.NgayCapNhat = ngay;
                db.LichSuBienDongKhos.Add(new LichSuBienDongKho
                {
                    SanPhamId = ct.SanPhamId, PhieuXuatId = id, LoaiBienDong = LoaiBienDongKho.Xuat,
                    SoLuongThayDoi = -ct.SoLuong, TonTruoc = truoc, TonSau = ton.SoLuongTonKho,
                    NguoiThucHienId = nguoi.Id, ThoiGian = ngay, GhiChu = GhiChuBienDong(phieu)
                });
            }
            phieu.NguoiXuLyId = nguoi.Id;
            phieu.NgayXuLy = ngay;
            phieu.TrangThai = TrangThaiPhieuXuat.DaDuyet;
            return kiemTra;
        });
    }

    public Task<KetQuaPhieuXuat> TuChoiPhieuXuatAsync(int id, NguoiThucHienXuat nguoi, string? lyDo) =>
        KetThucKhongXuatAsync(id, nguoi, lyDo, tuChoi: true);

    public Task<KetQuaPhieuXuat> HuyPhieuXuatAsync(int id, NguoiThucHienXuat nguoi, string? lyDo) =>
        KetThucKhongXuatAsync(id, nguoi, lyDo, tuChoi: false);

    private Task<KetQuaPhieuXuat> KetThucKhongXuatAsync(int id, NguoiThucHienXuat nguoi, string? lyDo, bool tuChoi)
    {
        var noiDung = ChuanHoa(lyDo);
        if (noiDung is null || noiDung.Length > 500) return Task.FromResult(new KetQuaPhieuXuat(KetQuaXuat.DuLieuSai));

        return XuLyAsync(id, phieu =>
        {
            if (!nguoi.CoQuyenXuLy && (tuChoi || phieu.NguoiLapId != nguoi.Id))
                return Task.FromResult(new KetQuaPhieuXuat(KetQuaXuat.KhongCoQuyen));

            if (tuChoi)
            {
                phieu.TrangThai = TrangThaiPhieuXuat.TuChoi;
                phieu.NguoiXuLyId = nguoi.Id;
                phieu.NgayXuLy = DateTime.UtcNow;
                phieu.LyDoTuChoi = noiDung;
            }
            else
            {
                phieu.TrangThai = TrangThaiPhieuXuat.DaHuy;
                phieu.NguoiHuyId = nguoi.Id;
                phieu.NgayHuy = DateTime.UtcNow;
                phieu.LyDoHuy = noiDung;
            }
            return Task.FromResult(new KetQuaPhieuXuat(KetQuaXuat.ThanhCong));
        });
    }

    private async Task<KetQuaPhieuXuat> XuLyAsync(int id, Func<PhieuXuat, Task<KetQuaPhieuXuat>> xuLy)
    {
        // Cùng thứ tự khóa với sản phẩm và danh bạ. Đọc chứng từ sau khi lấy khóa để thấy lần sửa gần nhất.
        await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        var phieu = await db.PhieuXuats.Include(pn => pn.ChiTietPhieuXuats).SingleOrDefaultAsync(pn => pn.Id == id);
        if (phieu is null) return new(KetQuaXuat.KhongTimThay);
        if (phieu.TrangThai != TrangThaiPhieuXuat.ChoDuyet) return new(KetQuaXuat.DaXuLy);

        var ketQua = await xuLy(phieu);
        if (ketQua.TrangThai != KetQuaXuat.ThanhCong) return ketQua;

        // Phiếu, tồn kho và lịch sử cùng commit. Dispose rollback nếu bất kỳ thao tác nào ném lỗi.
        await db.SaveChangesAsync();
        var duLieu = await LayTheoIdAsync(id);
        await giaoDich.CommitAsync();
        return new(KetQuaXuat.ThanhCong, duLieu);
    }

    private async Task<KetQuaPhieuXuat> KiemTraAsync(NoiDungXuat yeuCau)
    {
        var lyDoChiTiet = ChuanHoa(yeuCau.LyDoChiTiet);
        if (yeuCau.LoaiLyDoXuat is not { } lyDo || !Enum.IsDefined(lyDo) || lyDoChiTiet?.Length > 250
            || (lyDo == LoaiLyDoXuat.Khac && lyDoChiTiet is null)
            || ChuanHoa(yeuCau.GhiChu)?.Length > 500 || yeuCau.ChiTiet is not { Count: > 0 })
            return new(KetQuaXuat.DuLieuSai);

        var soLuong = new Dictionary<int, int>();
        foreach (var ct in yeuCau.ChiTiet)
        {
            if (ct is null || ct.SanPhamId <= 0 || ct.SoLuong <= 0 || ChuanHoa(ct.GhiChu)?.Length > 250
                || !soLuong.TryAdd(ct.SanPhamId, ct.SoLuong))
                return new(KetQuaXuat.DuLieuSai);
        }

        var ids = soLuong.Keys.ToArray();
        var sanPham = await db.SanPhams.AsNoTracking().Where(PhuHopLyDo(lyDo)).Where(sp => ids.Contains(sp.Id))
            .Select(sp => new { sp.Id, sp.MaSanPham, sp.TenSanPham,
                Ton = sp.TonKho == null ? (int?)null : sp.TonKho.SoLuongTonKho }).OrderBy(sp => sp.Id).ToListAsync();
        if (sanPham.Count != ids.Length) return new(KetQuaXuat.SanPhamKhongHopLe);
        if (sanPham.Any(sp => sp.Ton is null)) return new(KetQuaXuat.ThieuBanGhiTon);
        var thieu = sanPham.Where(sp => sp.Ton!.Value < soLuong[sp.Id])
            .Select(sp => new ThieuTonXuat(sp.Id, sp.MaSanPham, sp.TenSanPham, soLuong[sp.Id], sp.Ton!.Value)).ToList();
        return thieu.Count > 0 ? new(KetQuaXuat.KhongDuTon, ThieuTon: thieu) : new(KetQuaXuat.ThanhCong);
    }

    // Tái sử dụng cùng quy tắc cho danh sách lựa chọn, lập, sửa và duyệt.
    private static Expression<Func<SanPham, bool>> PhuHopLyDo(LoaiLyDoXuat lyDo) =>
        sp => sp.TrangThai == TrangThaiSanPham.DangKinhDoanh
            || (sp.TrangThai == TrangThaiSanPham.TamNgung && lyDo != LoaiLyDoXuat.BoSungQuay);

    private void GanNoiDung(PhieuXuat phieu, NoiDungXuat yeuCau)
    {
        phieu.LoaiLyDoXuat = yeuCau.LoaiLyDoXuat!.Value;
        phieu.LyDoChiTiet = ChuanHoa(yeuCau.LyDoChiTiet);
        phieu.GhiChu = ChuanHoa(yeuCau.GhiChu);
        var theoSanPham = yeuCau.ChiTiet!.ToDictionary(ct => ct!.SanPhamId, ct => ct!);
        // Giữ dòng cũ nếu cùng sản phẩm để tránh xung đột unique index khi chỉnh sửa.
        foreach (var cu in phieu.ChiTietPhieuXuats.ToList())
        {
            if (!theoSanPham.Remove(cu.SanPhamId, out var moi))
            {
                phieu.ChiTietPhieuXuats.Remove(cu);
                db.ChiTietPhieuXuats.Remove(cu);
                continue;
            }
            cu.SoLuong = moi.SoLuong;
            cu.GhiChu = ChuanHoa(moi.GhiChu);
        }
        foreach (var moi in theoSanPham.Values)
            phieu.ChiTietPhieuXuats.Add(new() { SanPhamId = moi.SanPhamId, SoLuong = moi.SoLuong, GhiChu = ChuanHoa(moi.GhiChu) });
    }

    private static string GhiChuBienDong(PhieuXuat phieu) => phieu.LoaiLyDoXuat switch
    {
        LoaiLyDoXuat.BoSungQuay => "Bổ sung quầy",
        LoaiLyDoXuat.HangHong => "Hàng hỏng",
        LoaiLyDoXuat.SuDungNoiBo => "Sử dụng nội bộ",
        _ => phieu.LyDoChiTiet ?? "Xuất kho"
    };

    private static string? ChuanHoa(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
