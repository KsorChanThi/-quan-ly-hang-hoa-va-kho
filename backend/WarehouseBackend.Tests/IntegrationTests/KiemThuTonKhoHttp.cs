using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "TonKho")]
public sealed class KiemThuTonKhoHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC129_DanhSachKhopsTon()
    {
        var f = await DuLieuKho(7);
        var a = Assert.Single(Dong(await Goi("GET", "inventory")));
        Assert.Equal(f.Sp, Id(a)); Assert.Equal(7, So(a, "soLuongTonKho"));
    }

    [SqlServerFact]
    public async Task TC130_ChiTietTheoId()
    {
        var f = await DuLieuKho(4);
        var kq = await Goi("GET", $"inventory/{f.Sp}");
        Assert.Equal(f.Sp, Id(kq)); Assert.Equal("SP", kq.GetProperty("ma").GetString()); Assert.Equal(5, So(kq, "tonKhoToiThieu"));
        await Goi("GET", "inventory/2147483647", status: 404);
    }

    [SqlServerFact]
    public async Task TC131_HetHang()
    {
        var f = await DuLieuKho(0);
        Assert.Equal(0, So(await Goi("GET", $"inventory/{f.Sp}"), "tinhTrang"));
    }

    [SqlServerFact]
    public async Task TC132_DuoiNguong()
    {
        var f = await DuLieuKho(4);
        Assert.Equal(1, So(await Goi("GET", $"inventory/{f.Sp}"), "tinhTrang"));
    }

    [SqlServerFact]
    public async Task TC133_BangNguong()
    {
        var f = await DuLieuKho(5);
        Assert.Equal(1, So(await Goi("GET", $"inventory/{f.Sp}"), "tinhTrang"));
    }

    [SqlServerFact]
    public async Task TC134_TrenNguong()
    {
        var f = await DuLieuKho(6);
        Assert.Equal(2, So(await Goi("GET", $"inventory/{f.Sp}"), "tinhTrang"));
    }

    [SqlServerFact]
    public async Task TC135_KhongCanhBaoKhiNgung()
    {
        var f = await DuLieuKho(0);
        await TrangThaiSp(f.Sp, 2);
        Assert.Empty(Dong(await Goi("GET", "inventory/alerts")));
    }

    [SqlServerFact]
    public async Task TC136_LocLichSuSanPham()
    {
        var f = await DuLieuKho(6);
        var b = await DuLieuKho(8, ma: "SP2");
        var ds = Dong(await Goi("GET", $"inventory/history?sanPhamId={b.Sp}"));
        Assert.Equal(b.Sp, So(Assert.Single(ds), "sanPhamId"));
    }

    [SqlServerFact]
    public async Task TC137_ChuoiLichSuLienTuc()
    {
        var f = await DuLieuKho(6);
        await Duyet("exports", IdPhieu(await Xuat(0, [DongXuat(f.Sp, 2)])));
        var ls = Dong(await Goi("GET", $"inventory/{f.Sp}/history")).Reverse().ToArray();
        Assert.Equal(2, ls.Length);
        Assert.All(ls, e => Assert.Equal(So(e, "tonTruoc") + So(e, "soLuongThayDoi"), So(e, "tonSau")));
        Assert.Equal(So(ls[0], "tonSau"), So(ls[1], "tonTruoc"));
        Assert.Equal(await Ton(f.Sp), So(ls[1], "tonSau"));
    }

    [SqlServerFact]
    public async Task TC138_TongHopBaMucTon()
    {
        await DuLieuKho(); await DuLieuKho(5, ma: "SP2"); await DuLieuKho(6, ma: "SP3");
        var tk = await Goi("GET", "inventory/summary");
        Assert.Equal(3, So(tk, "tongSanPham"));
        Assert.Equal(1, So(tk, "hetHang")); Assert.Equal(1, So(tk, "tonThap")); Assert.Equal(1, So(tk, "duHang")); Assert.Equal(2, So(tk, "tongCanhBao"));
    }
}
