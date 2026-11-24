using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "NhapKho")]
public sealed class KiemThuNhapKhoHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC095_LapNhaCungCapChuaTangTon()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        Assert.Equal(0, TrangThaiPhieu(pn));
        Assert.Equal(f.Ncc, Id(pn.GetProperty("phieu").GetProperty("nhaCungCap")));
        Assert.Equal(0, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC096_NhapDauKyKhongNhaCungCap()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(1, null, [DongNhap(f.Sp, 4)]);
        Assert.Equal(0, TrangThaiPhieu(pn));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, pn.GetProperty("phieu").GetProperty("nhaCungCap").ValueKind);
    }

    [SqlServerFact]
    public async Task TC097_KhongChiTiet()
    {
        var f = await DuLieuKho();
        await Nhap(0, f.Ncc, [], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "imports")));
    }

    [SqlServerFact]
    public async Task TC098_TrungSanPham()
    {
        var f = await DuLieuKho();
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 2), DongNhap(f.Sp, 3)], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "imports")));
    }

    [SqlServerFact]
    public async Task TC099_SoLuongSai()
    {
        var f = await DuLieuKho();
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 0)], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "imports")));
    }

    [SqlServerFact]
    public async Task TC100_GiaAm()
    {
        var f = await DuLieuKho();
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 1, -1)], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "imports")));
    }

    [SqlServerFact]
    public async Task TC101_NhaCungCapNgung()
    {
        var f = await DuLieuKho();
        await DoiMuc("suppliers", f.Ncc, false);
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 2)], 409, "INVALID_SUPPLIER");
    }

    [SqlServerFact]
    public async Task TC102_SanPhamBanNhap()
    {
        var f = await DuLieuKho(kinhDoanh: false);
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 2)], 409, "INVALID_PRODUCT");
    }

    [SqlServerFact]
    public async Task TC103_TinhTienHaiDong()
    {
        var f = await DuLieuKho();
        var b = await DuLieuKho(ma: "SP2");
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3, 12.25m), DongNhap(b.Sp, 2, 1.5m)]);
        Assert.Equal(39.75m, pn.GetProperty("phieu").GetProperty("tongTien").GetDecimal());
        var dong = Dong(pn, "chiTiet");
        Assert.Equal(36.75m, dong.Single(x => So(x, "sanPhamId") == f.Sp).GetProperty("thanhTien").GetDecimal());
        Assert.Equal(3m, dong.Single(x => So(x, "sanPhamId") == b.Sp).GetProperty("thanhTien").GetDecimal());
    }

    [SqlServerFact]
    public async Task TC104_SuaChoDuyet()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        var moi = await Goi("PUT", $"imports/{id}", new { nhaCungCapId = f.Ncc, chiTiet = new[] { DongNhap(f.Sp, 7) }, phienBan = pn.GetProperty("phienBan") });
        Assert.Equal(7, So(Assert.Single(Dong(moi, "chiTiet")), "soLuong"));
        Assert.Equal(0, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC105_KhongSuaDaDuyet()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        await Duyet("imports", id);
        await Goi("PUT", $"imports/{id}", new { nhaCungCapId = f.Ncc, chiTiet = new[] { DongNhap(f.Sp, 7) }, phienBan = pn.GetProperty("phienBan") }, 409, "IMPORT_ALREADY_PROCESSED");
        Assert.Equal(3, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC106_DuyetNhapNhaCungCap()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        Assert.Equal(1, TrangThaiPhieu(await Duyet("imports", id)));
        Assert.Equal(3, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC107_LichSuNhap()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        await Duyet("imports", id);
        var ls = Assert.Single(Dong(await Goi("GET", $"inventory/{f.Sp}/history")));
        Assert.Equal(f.Sp, So(ls, "sanPhamId")); Assert.Equal(id, Id(ls.GetProperty("chungTu"))); Assert.Equal(3, So(ls, "soLuongThayDoi"));
        Assert.Equal(0, So(ls, "tonTruoc")); Assert.Equal(3, So(ls, "tonSau"));
    }

    [SqlServerFact]
    public async Task TC108_DuyetLaiHttp()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        await Duyet("imports", id);
        await Duyet("imports", id, 409, "IMPORT_ALREADY_PROCESSED");
        Assert.Equal(3, await Ton(f.Sp));
        Assert.Single(Dong(await Goi("GET", $"inventory/{f.Sp}/history")));
    }

    [SqlServerFact]
    public async Task TC109_NhapDauKyLaiSauXuatHet()
    {
        var f = await DuLieuKho();
        await NhapVaDuyet(f.Sp, 2);
        await Duyet("exports", IdPhieu(await Xuat(0, [DongXuat(f.Sp, 2)])));
        Assert.Equal(0, await Ton(f.Sp));
        await Nhap(1, null, [DongNhap(f.Sp, 2)], 409, "OPENING_STOCK_NOT_ALLOWED");
    }

    [SqlServerFact]
    public async Task TC110_TuChoi()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        var kq = await Goi("POST", $"imports/{id}/reject", new { lyDo = "Ly do test" });
        Assert.Equal(2, TrangThaiPhieu(kq));
        Assert.Equal("Ly do test", kq.GetProperty("lyDoTuChoi").GetString());
        Assert.Equal(0, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC111_Huy()
    {
        var f = await DuLieuKho();
        var pn = await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]);
        var id = IdPhieu(pn);
        var kq = await Goi("POST", $"imports/{id}/cancel", new { lyDo = "Ly do test" });
        Assert.Equal(3, TrangThaiPhieu(kq));
        Assert.Equal("Ly do test", kq.GetProperty("lyDoHuy").GetString());
        Assert.Equal(0, await Ton(f.Sp));
    }
}
