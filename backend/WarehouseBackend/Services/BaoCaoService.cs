using System.Data;
using Microsoft.EntityFrameworkCore;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Interfaces;
using WarehouseBackend.Models;

namespace WarehouseBackend.Services;

/// <summary>Dùng cùng bộ truy vấn và số liệu cho giao diện lẫn tập tin Excel.</summary>
public sealed partial class BaoCaoService(WarehouseDb db, TonKhoService tonKho, ThoiGianBaoCao thoiGian,
    ILogger<BaoCaoService> logger) : IBaoCaoService
{
    private const int GioiHanDongExcel = 10000;

    public async Task<KetQuaBaoCao> LayBaoCaoAsync(string loai, BoLocBaoCao loc, bool xuatExcel, CancellationToken huy)
    {
        string[] cheDo = loai switch
        {
            "imports" => ["ChungTu", "SanPham", "NhaCungCap"],
            "exports" => ["ChungTu", "SanPham", "LyDoXuat"],
            "inventory" => ["TonKho"],
            "stock-movements" => ["NhapXuatTon"],
            _ => []
        };
        if (cheDo.Length == 0) return new(null, "REPORT_NOT_FOUND", "Không tìm thấy báo cáo.");
        if (!LocHopLe(loc, xuatExcel) || (loc.CheDo is not null && !cheDo.Contains(loc.CheDo)))
            return new(null, "INVALID_REPORT_FILTER", "Bộ lọc hoặc phân trang không hợp lệ.");

        var ky = loai == "inventory" ? null : thoiGian.LayKy(new(loc.TuNgay, loc.DenNgay, loc.Ky));
        if (loai != "inventory" && ky is null)
            return new(null, "INVALID_REPORT_PERIOD", "Kỳ báo cáo không hợp lệ. Chọn tối đa 366 ngày.");

        try
        {
            // Đọc có khóa chia sẻ trong giao dịch ngắn để bảng và số tổng hợp khớp nhau.
            await using var giaoDich = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, huy);
            var thoiDiem = thoiGian.HienTai;
            var yeuCau = new YeuCauBang(loc, cheDo[0], xuatExcel, huy);
            var (tieuDe, thongKe, bang) = loai switch
            {
                "imports" => await LayNhapAsync(ky!, yeuCau),
                "exports" => await LayXuatAsync(ky!, yeuCau),
                "inventory" => await LayTonAsync(yeuCau),
                _ => await LayNhapXuatTonAsync(ky!, yeuCau)
            };
            var boLoc = await MoTaBoLocAsync(loai, loc, huy);
            await giaoDich.CommitAsync(huy);
            return new(new(tieuDe, ky, thoiDiem, xuatExcel ? 1 : loc.Trang, xuatExcel ? GioiHanDongExcel : loc.KichThuoc,
                boLoc, thongKe, bang));
        }
        catch (VuotGioiHanExcel)
        {
            return new(null, "EXCEL_ROW_LIMIT", $"Một bảng vượt {GioiHanDongExcel:N0} dòng. Hãy thu hẹp bộ lọc rồi xuất lại.");
        }
    }

    private static bool LocHopLe(BoLocBaoCao loc, bool excel) =>
        (excel || (loc.Trang >= 1 && loc.KichThuoc is >= 1 and <= 100 &&
            (long)(loc.Trang - 1) * loc.KichThuoc <= int.MaxValue)) &&
        loc.TimKiem?.Length is not > 250 && loc.MaPhieu?.Length is not > 50 &&
        loc.IdDanhMuc is not <= 0 && loc.NhaCungCapId is not <= 0 &&
        HopLe(loc.LoaiNhap) && HopLe(loc.LyDoXuat) && HopLe(loc.TrangThai) && HopLe(loc.TinhTrang);

    private static bool HopLe<T>(T? giaTri) where T : struct, Enum => giaTri is null || Enum.IsDefined(giaTri.Value);

    private async Task<IReadOnlyList<string>> MoTaBoLocAsync(string loai, BoLocBaoCao loc, CancellationToken huy)
    {
        var ds = new List<string>();
        if (loc.TimKiem?.Trim() is { Length: > 0 } tuKhoa) ds.Add($"Sản phẩm: {tuKhoa}");
        if (loc.IdDanhMuc is int dm)
        {
            var ten = await db.DanhMucs.Where(x => x.Id == dm).Select(x => x.TenDanhMuc).SingleOrDefaultAsync(huy);
            ds.Add($"Danh mục: {ten ?? $"ID {dm}"}");
        }
        if (loai is "imports" or "exports" && loc.MaPhieu?.Trim() is { Length: > 0 } ma) ds.Add($"Mã phiếu: {ma}");
        if (loai == "imports")
        {
            if (loc.LoaiNhap is { } nhap) ds.Add($"Loại nhập: {TenNhap(nhap)}");
            if (loc.NhaCungCapId is int ncc)
            {
                var ten = await db.NhaCungCaps.Where(x => x.Id == ncc).Select(x => x.TenNhaCungCap).SingleOrDefaultAsync(huy);
                ds.Add($"Nhà cung cấp: {ten ?? $"ID {ncc}"}");
            }
        }
        if (loai == "exports" && loc.LyDoXuat is { } xuat) ds.Add($"Lý do xuất: {TenXuat(xuat)}");
        if (loai == "inventory")
        {
            if (loc.TrangThai is { } tt) ds.Add($"Kinh doanh: {TenTrangThai(tt)}");
            if (loc.TinhTrang is { } ton) ds.Add($"Tình trạng tồn: {TenTon(ton)}");
        }
        return ds;
    }

    private static async Task<BangBaoCao?> LayBangAsync<T>(YeuCauBang yc, string ten, string tieuDe,
        IReadOnlyList<CotBaoCao> cot, IQueryable<T> query, Func<T, DongBaoCao> layDong)
    {
        if (!yc.Lay(ten)) return null;
        int tong = await query.CountAsync(yc.Huy);
        var ds = await yc.PhanTrang(query, tong).ToListAsync(yc.Huy);
        return new(ten, tieuDe, cot, ds.Select(layDong).ToArray(), tong);
    }

    private static BangBaoCao[] CacBang(params BangBaoCao?[] bang) => bang.OfType<BangBaoCao>().ToArray();
    private static DateTime? Utc(DateTime? moc) => moc is { } gio ? DateTime.SpecifyKind(gio, DateTimeKind.Utc) : null;
    private static CotBaoCao CotSo(string ten) => new(ten, "number");
    private static CotBaoCao CotTien(string ten) => new(ten, "money");
    private static CotBaoCao CotNgay(string ten) => new(ten, "date");
    private static string TenNhap(LoaiPhieuNhap loai) => loai switch
    {
        LoaiPhieuNhap.NhapNcc => "Nhập nhà cung cấp", LoaiPhieuNhap.NhapDauKy => "Nhập đầu kỳ", _ => "Không xác định"
    };
    private static string TenXuat(LoaiLyDoXuat loai) => loai switch
    {
        LoaiLyDoXuat.BoSungQuay => "Bổ sung quầy", LoaiLyDoXuat.HangHong => "Hàng hỏng",
        LoaiLyDoXuat.SuDungNoiBo => "Sử dụng nội bộ", LoaiLyDoXuat.Khac => "Khác", _ => "Không xác định"
    };
    private static string TenTrangThai(TrangThaiSanPham trangThai) => trangThai switch
    {
        TrangThaiSanPham.BanNhap => "Bản nháp", TrangThaiSanPham.DangKinhDoanh => "Đang kinh doanh",
        TrangThaiSanPham.TamNgung => "Tạm ngừng", TrangThaiSanPham.DaNgungKinhDoanh => "Đã ngừng kinh doanh",
        _ => "Không xác định"
    };
    private static string TenTon(TinhTrangTonKho tinhTrang) => tinhTrang switch
    {
        TinhTrangTonKho.HetHang => "Hết hàng", TinhTrangTonKho.TonThap => "Tồn thấp",
        TinhTrangTonKho.DuHang => "Đủ hàng", _ => "Không xác định"
    };

    private sealed record YeuCauBang(BoLocBaoCao Loc, string MacDinh, bool Excel, CancellationToken Huy)
    {
        public bool Lay(string ten) => Excel || (Loc.CheDo ?? MacDinh) == ten;
        public IQueryable<T> PhanTrang<T>(IQueryable<T> query, int tong)
        {
            if (Excel)
            {
                if (tong > GioiHanDongExcel) throw new VuotGioiHanExcel();
                return query;
            }
            return query.Skip((Loc.Trang - 1) * Loc.KichThuoc).Take(Loc.KichThuoc);
        }
    }

    private sealed class VuotGioiHanExcel : Exception;
    private sealed record CacBangBaoCao(string TieuDe, IReadOnlyList<ChiSoBaoCao> ThongKe, IReadOnlyList<BangBaoCao> Bang);
}
