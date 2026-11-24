using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WarehouseBackend.Data;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

// Chỉ DbContext của công cụ seed có interceptor này. Service vẫn kiểm tra và ghi chứng từ trong giao dịch hiện tại.
internal sealed class DongHoDemo : SaveChangesInterceptor
{
    public DateTime Utc { get; set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        foreach (var entry in eventData.Context!.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            foreach (var p in entry.Properties.Where(p => (p.Metadata.ClrType == typeof(DateTime)
                || p.Metadata.ClrType == typeof(DateTime?)) && p.CurrentValue is DateTime
                && (entry.State == EntityState.Added || p.IsModified)))
                p.CurrentValue = Utc;

            if (entry.State == EntityState.Added)
            {
                if (entry.Entity is PhieuNhap nhap)
                    nhap.MaPhieuNhap = $"PN-{Utc:yyyyMMdd}-{nhap.MaPhieuNhap.Split('-')[2]}";
                if (entry.Entity is PhieuXuat xuat)
                    xuat.MaPhieuXuat = $"PX-{Utc:yyyyMMdd}-{xuat.MaPhieuXuat.Split('-')[2]}";
            }
        }
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}

internal sealed class KhongLuuAnh : ILuuAnhSanPham
{
    public Task<string?> LuuAsync(Stream duLieu, long kichThuoc) => throw new NotSupportedException();
    public AnhSanPham? Mo(string maAnh) => null;
    public void Xoa(string maAnh) => throw new NotSupportedException();
}

internal static class KiemTraDemo
{
    public static async Task XacMinhAsync(WarehouseDb db)
    {
        // Đọc từ DB để kiểm tra mỗi dòng đã duyệt tương ứng đúng một biến động.
        var taiKhoan = await db.TaiKhoans.AsNoTracking().Select(t => new { t.TenDangNhap, t.VaiTro }).ToListAsync();
        var muc = await db.DanhMucs.AsNoTracking().ToListAsync();
        var donVi = await db.DonViTinhs.AsNoTracking().ToListAsync();
        var ncc = await db.NhaCungCaps.AsNoTracking().ToListAsync();
        var sp = await db.SanPhams.AsNoTracking().Include(s => s.TonKho).ToListAsync();
        var nhap = await db.PhieuNhaps.AsNoTracking().Include(n => n.ChiTietPhieuNhaps).ToListAsync();
        var xuat = await db.PhieuXuats.AsNoTracking().Include(x => x.ChiTietPhieuXuats).ToListAsync();
        var lichSu = await db.LichSuBienDongKhos.AsNoTracking().OrderBy(l => l.ThoiGian).ThenBy(l => l.Id).ToListAsync();

        Kiem(taiKhoan.Count == 6 && taiKhoan.All(t => t.TenDangNhap.StartsWith("demo093."))
            && taiKhoan.Count(t => t.VaiTro == VaiTroTaiKhoan.Admin) == 1
            && taiKhoan.Count(t => t.VaiTro == VaiTroTaiKhoan.ThuKho) == 2
            && taiKhoan.Count(t => t.VaiTro == VaiTroTaiKhoan.NhanVienKho) == 3, "tài khoản");
        Kiem(muc.Count == 8 && muc.All(m => m.MaDanhMuc.StartsWith("D093-"))
            && donVi.Count == 8 && donVi.All(d => d.MaDonViTinh.StartsWith("D093-"))
            && ncc.Count == 10 && ncc.All(n => n.MaNhaCungCap.StartsWith("D093-")) && ncc.Count(n => n.TrangThai) == 8, "danh bạ");
        Kiem(sp.Count == 60 && sp.All(s => s.MaSanPham.StartsWith("D093-") && s.TonKho is not null), "sản phẩm");
        Kiem(nhap.Count == 35 && nhap.All(p => p.GhiChu?.StartsWith("D093-N") == true)
            && xuat.Count == 45 && xuat.All(p => p.GhiChu?.StartsWith("D093-X") == true), "chứng từ");
        Kiem(nhap.Count(p => p.LoaiPhieuNhap == LoaiPhieuNhap.NhapDauKy && p.TrangThai == TrangThaiPhieuNhap.DaDuyet) == 6
            && nhap.Where(p => p.LoaiPhieuNhap == LoaiPhieuNhap.NhapDauKy).All(p => p.NhaCungCapId is null)
            && xuat.Select(p => p.LoaiLyDoXuat).Distinct().Count() == 4, "loại chứng từ");
        var nhomNhap = Enum.GetValues<TrangThaiPhieuNhap>().Select(tt => nhap.Count(n => n.TrangThai == tt)).ToArray();
        var nhomXuat = Enum.GetValues<TrangThaiPhieuXuat>().Select(tt => xuat.Count(x => x.TrangThai == tt)).ToArray();
        Kiem(nhomNhap.SequenceEqual(new[] { 5, 24, 3, 3 }) && nhomXuat.SequenceEqual(new[] { 5, 32, 4, 4 }), "trạng thái chứng từ");

        var lsNhap = lichSu.ToLookup(l => l.PhieuNhapId);
        var lsXuat = lichSu.ToLookup(l => l.PhieuXuatId);
        foreach (var p in nhap)
        {
            Kiem(p.ChiTietPhieuNhaps.Count > 0 && p.ChiTietPhieuNhaps.All(d => d.SoLuong > 0 && d.DonGia >= 0 && d.ThanhTien == d.SoLuong * d.DonGia)
                && p.TongTien == p.ChiTietPhieuNhaps.Sum(d => d.ThanhTien), "tổng tiền " + p.MaPhieuNhap);
            var daDuyet = p.TrangThai == TrangThaiPhieuNhap.DaDuyet;
            Kiem(lsNhap[p.Id].Count() == (daDuyet ? p.ChiTietPhieuNhaps.Count : 0), "số biến động nhập");
            if (daDuyet)
                foreach (var d in p.ChiTietPhieuNhaps)
                    Kiem(lsNhap[p.Id].Count(l => l.SanPhamId == d.SanPhamId && l.PhieuXuatId is null
                        && l.LoaiBienDong == LoaiBienDongKho.Nhap && l.SoLuongThayDoi == d.SoLuong
                        && l.ThoiGian == p.NgayXuLy && l.NguoiThucHienId == p.NguoiXuLyId && p.NgayLap <= l.ThoiGian
                        && (p.LoaiPhieuNhap != LoaiPhieuNhap.NhapDauKy || l.TonTruoc == 0 &&
                            lichSu.First(v => v.SanPhamId == l.SanPhamId).Id == l.Id)) == 1, "đối chiếu dòng nhập");
        }
        foreach (var p in xuat)
        {
            var daDuyet = p.TrangThai == TrangThaiPhieuXuat.DaDuyet;
            Kiem(p.ChiTietPhieuXuats.Count > 0 && lsXuat[p.Id].Count() == (daDuyet ? p.ChiTietPhieuXuats.Count : 0), "số biến động xuất");
            if (daDuyet)
                foreach (var d in p.ChiTietPhieuXuats)
                    Kiem(d.SoLuong > 0 && lsXuat[p.Id].Count(l => l.SanPhamId == d.SanPhamId && l.PhieuNhapId is null
                        && l.LoaiBienDong == LoaiBienDongKho.Xuat && l.SoLuongThayDoi == -d.SoLuong
                        && l.ThoiGian == p.NgayXuLy && l.NguoiThucHienId == p.NguoiXuLyId && p.NgayLap <= l.ThoiGian) == 1, "đối chiếu dòng xuất");
        }
        Kiem(lichSu.Count == 85 && lichSu.All(l => l.PhieuNhapId.HasValue != l.PhieuXuatId.HasValue), "tổng lịch sử");
        Kiem(await db.TonKhos.CountAsync() == sp.Count, "số bản ghi tồn");
        var theoSp = lichSu.ToLookup(l => l.SanPhamId);
        foreach (var s in sp)
        {
            var soLuong = 0;
            foreach (var l in theoSp[s.Id])
            {
                Kiem(l.ThoiGian >= s.NgayTao && l.TonTruoc == soLuong
                    && l.TonSau == soLuong + l.SoLuongThayDoi && l.TonSau >= 0, "chuỗi tồn " + s.MaSanPham);
                soLuong = l.TonSau;
            }
            Kiem(s.TonKho!.SoLuongTonKho == soLuong, "tồn cuối " + s.MaSanPham);
            Kiem(s.TrangThai != TrangThaiSanPham.DaNgungKinhDoanh || soLuong == 0, "hàng đã ngừng");
        }
        var dangBan = sp.Where(s => s.TrangThai == TrangThaiSanPham.DangKinhDoanh).ToArray();
        var du = dangBan.Count(s => s.TonKho!.SoLuongTonKho > s.TonKhoToiThieu);
        var thap = dangBan.Count(s => s.TonKho!.SoLuongTonKho > 0 && s.TonKho.SoLuongTonKho <= s.TonKhoToiThieu);
        var het = dangBan.Count(s => s.TonKho!.SoLuongTonKho == 0);
        Kiem(du == 36 && thap == 8 && het == 4 && sp.Count(s => s.TrangThai == TrangThaiSanPham.BanNhap) == 5
            && sp.Count(s => s.TrangThai == TrangThaiSanPham.TamNgung && s.TonKho!.SoLuongTonKho > 0) == 5
            && sp.Count(s => s.TrangThai == TrangThaiSanPham.DaNgungKinhDoanh) == 2, "phân bố tồn và trạng thái");
        Console.WriteLine($"VERIFIED | users={taiKhoan.Count} categories={muc.Count} units={donVi.Count} suppliers={ncc.Count} products={sp.Count} stock={sp.Count} imports={nhap.Count} importLines={nhap.Sum(p => p.ChiTietPhieuNhaps.Count)} exports={xuat.Count} exportLines={xuat.Sum(p => p.ChiTietPhieuXuats.Count)} history={lichSu.Count}");
        Console.WriteLine($"CURRENT_STOCK | du={du} thap={thap} het={het}");
        foreach (var m in muc)
            Console.WriteLine($"CATEGORY | {m.TenDanhMuc} | {string.Join(", ", sp.Where(s => s.IdDanhMuc == m.Id).GroupBy(s => s.TrangThai).OrderBy(g => g.Key).Select(g => $"{g.Key}={g.Count()}"))}");
    }

    private static void Kiem(bool hopLe, string phamVi)
    {
        if (!hopLe) throw new InvalidOperationException("Dữ liệu chưa khớp bộ demo 09.3. Kiểm tra " + phamVi);
    }
}
