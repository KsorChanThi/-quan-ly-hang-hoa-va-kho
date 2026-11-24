using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "DonViTinh")]
public sealed class KiemThuDonViTinhHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC068_TaoVaDoc()
    {
        var a = await Muc("units", "MA", "Ten");
        var b = await Goi("GET", $"units/{Id(a)}");
        Assert.Equal("MA", b.GetProperty("ma").GetString());
        Assert.True(b.GetProperty("trangThai").GetBoolean());
    }

    [SqlServerFact]
    public async Task TC069_ThieuTen()
    {
        await Muc("units", "DV", "", status: 400, loi: "INVALID_INPUT");
        Assert.Empty(Dong(await Goi("GET", "units")));
    }

    [SqlServerFact]
    public async Task TC070_TrungMa()
    {
        await Muc("units", "ABC", "Ten mot");
        await Muc("units", "abc", "Ten hai", status: 409, loi: "DUPLICATE_CODE");
        Assert.Single(Dong(await Goi("GET", "units")));
    }

    [SqlServerFact]
    public async Task TC071_TrungTen()
    {
        await Muc("units", "MA1", "Trung ten");
        await Muc("units", "MA2", "TRUNG TEN", status: 409, loi: "DUPLICATE_NAME");
        Assert.Single(Dong(await Goi("GET", "units")));
    }

    [SqlServerFact]
    public async Task TC072_CapNhatGiuMa()
    {
        var a = await Muc("units", "DV", "Ten cu");
        await Goi("PUT", $"units/{Id(a)}", new { ten = "Ten moi" });
        var b = await Goi("GET", $"units/{Id(a)}");
        Assert.Equal("DV", b.GetProperty("ma").GetString());
        Assert.Equal("Ten moi", b.GetProperty("ten").GetString());
    }

    [SqlServerFact]
    public async Task TC073_TimKiemVaPhanTrang()
    {
        await Muc("units", "HOP1", "Hop mot");
        var b = await Muc("units", "HOP2", "Hop hai");
        await Muc("units", "KHAC", "Khac");
        var trang = await Goi("GET", "units?timKiem=HOP&trang=2&kichThuoc=1");
        Assert.Equal(2, So(trang, "tongKetQua"));
        Assert.Equal(2, So(trang, "trang"));
        Assert.Equal(Id(b), Id(Assert.Single(Dong(trang))));
    }

    [SqlServerFact]
    public async Task TC074_NgungVaKichHoat()
    {
        var id = Id(await Muc("units", "DV", "Hop"));
        Assert.False((await DoiMuc("units", id, false)).GetProperty("trangThai").GetBoolean());
        Assert.Empty((await Goi("GET", "units/active")).EnumerateArray());
        Assert.True((await DoiMuc("units", id, true)).GetProperty("trangThai").GetBoolean());
    }

    [SqlServerFact]
    public async Task TC075_DangDuocSuDung()
    {
        var f = await DuLieuKho();
        await Goi("PATCH", $"units/{f.Dv}/status", new { trangThai = false }, 409, "ITEM_IN_USE");
        Assert.True((await Goi("GET", $"units/{f.Dv}")).GetProperty("trangThai").GetBoolean());
    }
}
