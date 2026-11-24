using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "XuatKho")]
public sealed class KiemThuXuatKhoHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC112_LapChoDuyet()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        Assert.Equal(0, TrangThaiPhieu(px)); Assert.Equal(AdminId, Id(px.GetProperty("phieu").GetProperty("nguoiLap")));
    }

    [SqlServerFact]
    public async Task TC113_KhongChiTiet()
    {
        var f = await DuLieuKho(10);
        await Xuat(0, [], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "exports")));
    }

    [SqlServerFact]
    public async Task TC114_TrungSanPham()
    {
        var f = await DuLieuKho(10);
        await Xuat(0, [DongXuat(f.Sp, 2), DongXuat(f.Sp, 3)], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "exports")));
    }

    [SqlServerFact]
    public async Task TC115_SoLuongKhongDuong()
    {
        var f = await DuLieuKho(10);
        await Xuat(0, [DongXuat(f.Sp, 0)], 400, "INVALID_INPUT");
        await Xuat(0, [DongXuat(f.Sp, -1)], 400, "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "exports")));
    }

    [SqlServerFact]
    public async Task TC116_VuotTonKhiLap()
    {
        var f = await DuLieuKho(10);
        var loi = await Xuat(0, [DongXuat(f.Sp, 11)], 409, "INSUFFICIENT_STOCK");
        Assert.Equal(f.Sp, So(Assert.Single(Dong(loi, "thieuTon")), "sanPhamId"));
        Assert.Equal(10, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC117_KhongGiuTonTruoc()
    {
        var f = await DuLieuKho(10);
        await Xuat(0, [DongXuat(f.Sp, 8)]);
        await Xuat(0, [DongXuat(f.Sp, 8)]);
        Assert.Equal(10, await Ton(f.Sp));
        Assert.Equal(2, So(await Goi("GET", "exports?trangThai=0"), "tongKetQua"));
    }

    [SqlServerFact]
    public async Task TC118_TamNgungDuocXuLyHangHong()
    {
        var f = await DuLieuKho(10);
        await TrangThaiSp(f.Sp, 2);
        Assert.Equal(0, TrangThaiPhieu(await Xuat(1, [DongXuat(f.Sp, 3)])));
    }

    [SqlServerFact]
    public async Task TC119_TamNgungKhongBoSungQuay()
    {
        var f = await DuLieuKho(10);
        await TrangThaiSp(f.Sp, 2);
        await Xuat(0, [DongXuat(f.Sp, 3)], 409, "INVALID_PRODUCT");
    }

    [SqlServerFact]
    public async Task TC120_SuaChoDuyet()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        var moi = await Goi("PUT", $"exports/{id}", new { loaiLyDoXuat = 0, chiTiet = new[] { DongXuat(f.Sp, 7) }, phienBan = px.GetProperty("phienBan") });
        Assert.Equal(7, So(Assert.Single(Dong(moi, "chiTiet")), "soLuong"));
        Assert.Equal(10, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC121_KhongSuaDaDuyet()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        await Duyet("exports", id);
        await Goi("PUT", $"exports/{id}", new { loaiLyDoXuat = 0, chiTiet = new[] { DongXuat(f.Sp, 7) }, phienBan = px.GetProperty("phienBan") }, 409, "EXPORT_ALREADY_PROCESSED");
        Assert.Equal(7, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC122_DuyetGiamTon()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        Assert.Equal(1, TrangThaiPhieu(await Duyet("exports", id))); Assert.Equal(7, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC123_XuatHetTon()
    {
        var f = await DuLieuKho(10);
        var id = IdPhieu(await Xuat(0, [DongXuat(f.Sp, 10)]));
        Assert.Equal(1, TrangThaiPhieu(await Duyet("exports", id))); Assert.Equal(0, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC124_KhongDuTonKhiDuyet()
    {
        var f = await DuLieuKho(10);
        var truoc = IdPhieu(await Xuat(0, [DongXuat(f.Sp, 9)]));
        var sau = IdPhieu(await Xuat(0, [DongXuat(f.Sp, 2)]));
        await Duyet("exports", truoc);
        await Duyet("exports", sau, 409, "INSUFFICIENT_STOCK");
        Assert.Equal(0, TrangThaiPhieu(await Goi("GET", $"exports/{sau}"))); Assert.Equal(1, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC125_LichSuXuatCoDau()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        await Duyet("exports", id);
        var ls = Assert.Single(Dong(await Goi("GET", $"inventory/{f.Sp}/history?loaiBienDong=1")));
        Assert.Equal(id, Id(ls.GetProperty("chungTu")));
        Assert.Equal(-3, So(ls, "soLuongThayDoi")); Assert.Equal(10, So(ls, "tonTruoc")); Assert.Equal(7, So(ls, "tonSau"));
    }

    [SqlServerFact]
    public async Task TC126_KhongDuyetHaiLan()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        await Duyet("exports", id);
        await Duyet("exports", id, 409, "EXPORT_ALREADY_PROCESSED");
        Assert.Equal(7, await Ton(f.Sp));
        Assert.Single(Dong(await Goi("GET", $"inventory/{f.Sp}/history?loaiBienDong=1")));
    }

    [SqlServerFact]
    public async Task TC127_TuChoi()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        var kq = await Goi("POST", $"exports/{id}/reject", new { lyDo = "Ly do test" });
        Assert.Equal(2, TrangThaiPhieu(kq));
        Assert.Equal("Ly do test", kq.GetProperty("lyDoTuChoi").GetString());
        Assert.Equal(10, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC128_Huy()
    {
        var f = await DuLieuKho(10);
        var px = await Xuat(0, [DongXuat(f.Sp, 3)]);
        var id = IdPhieu(px);
        var kq = await Goi("POST", $"exports/{id}/cancel", new { lyDo = "Ly do test" });
        Assert.Equal(3, TrangThaiPhieu(kq));
        Assert.Equal("Ly do test", kq.GetProperty("lyDoHuy").GetString());
        Assert.Equal(10, await Ton(f.Sp));
    }
}
