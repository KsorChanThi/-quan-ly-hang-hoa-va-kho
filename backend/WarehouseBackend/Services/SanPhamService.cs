using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

public sealed class SanPhamService(WarehouseDb db, ILuuAnhSanPham luuAnh, ILogger<SanPhamService> logger) : ISanPhamService
{
    private IQueryable<PhanHoiSanPham> TruyVan() => db.SanPhams.AsNoTracking().Select(sp => new PhanHoiSanPham
    {
        Id = sp.Id, Ma = sp.MaSanPham, Ten = sp.TenSanPham,
        IdDanhMuc = sp.IdDanhMuc, TenDanhMuc = sp.DanhMuc.TenDanhMuc,
        IdDonViTinh = sp.IdDonViTinh, TenDonViTinh = sp.DonViTinh.TenDonViTinh,
        GiaNhap = sp.GiaNhap, GiaBan = sp.GiaBan, TonKhoToiThieu = sp.TonKhoToiThieu,
        SoLuongTonKho = sp.TonKho == null ? 0 : sp.TonKho.SoLuongTonKho,
        MoTa = sp.MoTa, HinhAnh = sp.HinhAnh, TrangThai = sp.TrangThai,
        NgayTao = sp.NgayTao, NgayCapNhat = sp.NgayCapNhat
    });

    public async Task<TrangSanPham?> LayDanhSachAsync(BoLocSanPham boLoc)
    {
        if (boLoc.Trang < 1 || boLoc.KichThuoc is < 1 or > 100 || boLoc.TimKiem?.Length > 250
            || (long)(boLoc.Trang - 1) * boLoc.KichThuoc > int.MaxValue
            || boLoc.IdDanhMuc is <= 0 || boLoc.IdDonViTinh is <= 0
            || (boLoc.TrangThai is { } tt && !Enum.IsDefined(tt)))
            return null;

        var truyVan = TruyVan();
        if (boLoc.TimKiem?.Trim() is { Length: > 0 } tuKhoa)
            truyVan = truyVan.Where(sp => sp.Ma.Contains(tuKhoa) || sp.Ten.Contains(tuKhoa));
        if (boLoc.IdDanhMuc is { } idDanhMuc)
            truyVan = truyVan.Where(sp => sp.IdDanhMuc == idDanhMuc);
        if (boLoc.IdDonViTinh is { } idDonViTinh)
            truyVan = truyVan.Where(sp => sp.IdDonViTinh == idDonViTinh);
        if (boLoc.TrangThai is { } trangThai)
            truyVan = truyVan.Where(sp => sp.TrangThai == trangThai);

        int tong = await truyVan.CountAsync();
        var hang = await truyVan.OrderBy(sp => sp.Id).Skip((boLoc.Trang - 1) * boLoc.KichThuoc)
            .Take(boLoc.KichThuoc).ToListAsync();
        // Thống kê toàn bảng độc lập với bộ lọc và phân trang.
        var nhom = await db.SanPhams.AsNoTracking().GroupBy(sp => sp.TrangThai)
            .Select(n => new ThongKeTrangThaiSanPham(n.Key, n.Count())).ToListAsync();
        var thongKe = Enum.GetValues<TrangThaiSanPham>().Select(tt =>
            nhom.SingleOrDefault(n => n.TrangThai == tt) ?? new ThongKeTrangThaiSanPham(tt, 0)).ToList();
        return new(hang, tong, boLoc.Trang, boLoc.KichThuoc, thongKe);
    }

    public Task<PhanHoiSanPham?> LayTheoIdAsync(int id) => TruyVan().SingleOrDefaultAsync(sp => sp.Id == id);

    public async Task<IReadOnlyList<LuaChonSanPham>> LayDanhSachDangKinhDoanhAsync() =>
        await TruyVan().Where(sp => sp.TrangThai == TrangThaiSanPham.DangKinhDoanh)
            .OrderBy(sp => sp.Ten).ThenBy(sp => sp.Id)
            .Select(sp => new LuaChonSanPham(sp.Id, sp.Ma, sp.Ten, sp.IdDonViTinh, sp.TenDonViTinh, sp.SoLuongTonKho))
            .ToListAsync();

    public async Task<PhanHoiThaoTacSanPham> TaoSanPhamAsync(TaoSanPham yeuCau)
    {
        var ma = ChuanHoa(yeuCau.Ma);
        if (ma is null || ma.Length > 50 || !ThongTinHopLe(yeuCau))
            return new(KetQuaSanPham.DuLieuSai);

        await using var giaoDich = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        if (await db.SanPhams.AnyAsync(sp => sp.MaSanPham == ma))
            return new(KetQuaSanPham.TrungMa);
        if (!await DanhMucHoatDongAsync(yeuCau.IdDanhMuc!.Value)
            || !await DonViTinhHoatDongAsync(yeuCau.IdDonViTinh!.Value))
            return new(KetQuaSanPham.LienKetKhongHoatDong);

        var sp = new SanPham { MaSanPham = ma, TrangThai = TrangThaiSanPham.BanNhap, TonKho = new TonKho() };
        GanThongTin(sp, yeuCau);
        db.SanPhams.Add(sp);
        // EF ghi sản phẩm và hàng tồn kho 0 trong cùng giao dịch, không phát sinh biến động kho.
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } loi
            && loi.Message.Contains("IX_SanPhams_MaSanPham", StringComparison.Ordinal))
        {
            db.Entry(sp.TonKho).State = EntityState.Detached;
            db.Entry(sp).State = EntityState.Detached;
            return new(KetQuaSanPham.TrungMa);
        }
        var duLieu = await LayTheoIdAsync(sp.Id);
        await giaoDich.CommitAsync();
        return new(KetQuaSanPham.ThanhCong, duLieu);
    }

    public Task<PhanHoiThaoTacSanPham> CapNhatAsync(int id, ThongTinSanPham yeuCau)
    {
        if (!ThongTinHopLe(yeuCau))
            return Task.FromResult(new PhanHoiThaoTacSanPham(KetQuaSanPham.DuLieuSai));

        return ThaoTacAsync(id, async sp =>
        {
            if (sp.IdDanhMuc != yeuCau.IdDanhMuc && !await DanhMucHoatDongAsync(yeuCau.IdDanhMuc!.Value))
                return KetQuaSanPham.LienKetKhongHoatDong;

            if (sp.IdDonViTinh != yeuCau.IdDonViTinh)
            {
                if (!await DonViTinhHoatDongAsync(yeuCau.IdDonViTinh!.Value))
                    return KetQuaSanPham.LienKetKhongHoatDong;
                if (await LayTonAsync(id) > 0
                    || await db.ChiTietPhieuNhaps.AnyAsync(ct => ct.SanPhamId == id)
                    || await db.ChiTietPhieuXuats.AnyAsync(ct => ct.SanPhamId == id)
                    || await db.LichSuBienDongKhos.AnyAsync(ls => ls.SanPhamId == id))
                    return KetQuaSanPham.DonViTinhBiKhoa;
            }

            GanThongTin(sp, yeuCau);
            sp.NgayCapNhat = DateTime.UtcNow;
            return KetQuaSanPham.ThanhCong;
        });
    }

    public Task<PhanHoiThaoTacSanPham> ThayDoiTrangThaiAsync(int id, TrangThaiSanPham trangThai)
    {
        if (!Enum.IsDefined(trangThai))
            return Task.FromResult(new PhanHoiThaoTacSanPham(KetQuaSanPham.DuLieuSai));

        return ThaoTacAsync(id, async sp =>
        {
            if (sp.TrangThai == trangThai)
                return KetQuaSanPham.ThanhCong;

            bool hopLe = (sp.TrangThai, trangThai) switch
            {
                (TrangThaiSanPham.BanNhap or TrangThaiSanPham.TamNgung, TrangThaiSanPham.DangKinhDoanh) => true,
                (TrangThaiSanPham.DangKinhDoanh, TrangThaiSanPham.TamNgung) => true,
                (TrangThaiSanPham.BanNhap or TrangThaiSanPham.DangKinhDoanh or TrangThaiSanPham.TamNgung,
                    TrangThaiSanPham.DaNgungKinhDoanh) => true,
                _ => false
            };
            if (!hopLe) return KetQuaSanPham.TrangThaiKhongHopLe;

            if (trangThai == TrangThaiSanPham.DangKinhDoanh)
            {
                var thongTin = new ThongTinSanPham(sp.TenSanPham, sp.IdDanhMuc, sp.IdDonViTinh,
                    sp.GiaNhap, sp.GiaBan, sp.TonKhoToiThieu, sp.MoTa);
                if (!ThongTinHopLe(thongTin) || string.IsNullOrWhiteSpace(sp.MaSanPham))
                    return KetQuaSanPham.DuLieuSai;
                if (!await DanhMucHoatDongAsync(sp.IdDanhMuc) || !await DonViTinhHoatDongAsync(sp.IdDonViTinh))
                    return KetQuaSanPham.LienKetKhongHoatDong;
            }
            else
            {
                if (trangThai == TrangThaiSanPham.DaNgungKinhDoanh && await LayTonAsync(id) != 0)
                    return KetQuaSanPham.ConTonKho;

                if (await db.ChiTietPhieuNhaps.AnyAsync(ct =>
                    ct.SanPhamId == id && ct.PhieuNhap.TrangThai == TrangThaiPhieuNhap.ChoDuyet)
                    || (trangThai == TrangThaiSanPham.DaNgungKinhDoanh && await db.ChiTietPhieuXuats.AnyAsync(ct =>
                        ct.SanPhamId == id && ct.PhieuXuat.TrangThai == TrangThaiPhieuXuat.ChoDuyet)))
                    return KetQuaSanPham.CoPhieuChoDuyet;
            }

            sp.TrangThai = trangThai;
            sp.NgayCapNhat = DateTime.UtcNow;
            return KetQuaSanPham.ThanhCong;
        });
    }

    public async Task<PhanHoiThaoTacSanPham> CapNhatHinhAnhAsync(int id, Stream duLieu, long kichThuoc)
    {
        if (!await db.SanPhams.AnyAsync(sp => sp.Id == id))
            return new(KetQuaSanPham.KhongTimThay);

        var anhMoi = await luuAnh.LuuAsync(duLieu, kichThuoc);
        if (anhMoi is null)
            return new(KetQuaSanPham.AnhKhongHopLe);

        try
        {
            var ketQua = await GanAnhAsync(id, anhMoi);
            if (ketQua.KetQua != KetQuaSanPham.ThanhCong)
                luuAnh.Xoa(anhMoi);
            return ketQua;
        }
        catch
        {
            // Nếu kết quả commit không chắc chắn, chỉ dọn ảnh sau khi xác nhận database không trỏ đến nó.
            try
            {
                if (!await db.SanPhams.AsNoTracking().AnyAsync(sp => sp.Id == id && sp.HinhAnh == anhMoi))
                    luuAnh.Xoa(anhMoi);
            }
            catch (Exception loiThuGom)
            {
                logger.LogWarning(loiThuGom, "Chưa xác nhận được trạng thái ảnh mới {MaAnh} sau lỗi lưu database.", anhMoi);
            }
            throw;
        }
    }

    public Task<PhanHoiThaoTacSanPham> XoaHinhAnhAsync(int id) => GanAnhAsync(id, null);

    public async Task<AnhSanPham?> LayHinhAnhAsync(int id)
    {
        var maAnh = await db.SanPhams.AsNoTracking().Where(sp => sp.Id == id)
            .Select(sp => sp.HinhAnh).SingleOrDefaultAsync();
        return maAnh is null ? null : luuAnh.Mo(maAnh);
    }

    private async Task<PhanHoiThaoTacSanPham> GanAnhAsync(int id, string? anhMoi)
    {
        string? anhCu = null;
        var ketQua = await ThaoTacAsync(id, sp =>
        {
            if (sp.HinhAnh != anhMoi)
            {
                anhCu = sp.HinhAnh;
                sp.HinhAnh = anhMoi;
                sp.NgayCapNhat = DateTime.UtcNow;
            }
            return Task.FromResult(KetQuaSanPham.ThanhCong);
        });
        // Ảnh cũ vẫn đọc được cho đến khi transaction đã đổi đường dẫn thành công.
        if (ketQua.KetQua == KetQuaSanPham.ThanhCong && anhCu is not null)
            luuAnh.Xoa(anhCu);
        return ketQua;
    }

    private async Task<PhanHoiThaoTacSanPham> ThaoTacAsync(int id, Func<SanPham, Task<KetQuaSanPham>> capNhat)
    {
        await using var giaoDich = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await KhoaNghiepVuKho.LayAsync(db);
        var sp = await db.SanPhams.SingleOrDefaultAsync(sp => sp.Id == id);
        if (sp is null) return new(KetQuaSanPham.KhongTimThay);
        var ketQua = await capNhat(sp);
        if (ketQua != KetQuaSanPham.ThanhCong) return new(ketQua);

        await db.SaveChangesAsync();
        var duLieu = await LayTheoIdAsync(id);
        await giaoDich.CommitAsync();
        return new(ketQua, duLieu);
    }

    private Task<bool> DanhMucHoatDongAsync(int id) => db.DanhMucs.AnyAsync(dm => dm.Id == id && dm.TrangThai);
    private Task<bool> DonViTinhHoatDongAsync(int id) => db.DonViTinhs.AnyAsync(dvt => dvt.Id == id && dvt.TrangThai);

    private async Task<int> LayTonAsync(int id) =>
        await db.TonKhos.Where(tk => tk.IdSanPham == id).Select(tk => (int?)tk.SoLuongTonKho).SingleOrDefaultAsync() ?? 0;

    private static bool ThongTinHopLe(ThongTinSanPham yeuCau) =>
        ChuanHoa(yeuCau.Ten) is { Length: <= 150 }
        && yeuCau.IdDanhMuc is > 0 && yeuCau.IdDonViTinh is > 0
        && GiaHopLe(yeuCau.GiaNhap) && GiaHopLe(yeuCau.GiaBan)
        && yeuCau.TonKhoToiThieu is >= 0 and <= 10000
        && ChuanHoa(yeuCau.MoTa) is not { Length: > 1000 };

    private static bool GiaHopLe(decimal? gia) =>
        gia is >= 0 and <= 9999999999999999.99m && decimal.Round(gia.Value, 2) == gia.Value;

    private static string? ChuanHoa(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static void GanThongTin(SanPham sp, ThongTinSanPham yeuCau)
    {
        sp.TenSanPham = ChuanHoa(yeuCau.Ten)!;
        sp.IdDanhMuc = yeuCau.IdDanhMuc!.Value;
        sp.IdDonViTinh = yeuCau.IdDonViTinh!.Value;
        sp.GiaNhap = yeuCau.GiaNhap!.Value;
        sp.GiaBan = yeuCau.GiaBan!.Value;
        sp.TonKhoToiThieu = yeuCau.TonKhoToiThieu!.Value;
        sp.MoTa = ChuanHoa(yeuCau.MoTa);
    }
}
