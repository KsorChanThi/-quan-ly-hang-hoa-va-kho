using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "DanhMuc")]
public sealed class KiemThuDanhMucHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC062_TaoVaDoc()
    {
        var a = await Muc("categories", "MA", "Ten");
        var b = await Goi("GET", $"categories/{Id(a)}");
        Assert.Equal("MA", b.GetProperty("ma").GetString());
        Assert.True(b.GetProperty("trangThai").GetBoolean());
    }

    [SqlServerFact]
    public async Task TC063_TrungMa()
    {
        await Muc("categories", "ABC", "Ten mot");
        await Muc("categories", "abc", "Ten hai", status: 409, loi: "DUPLICATE_CODE");
        Assert.Single(Dong(await Goi("GET", "categories")));
    }

    [SqlServerFact]
    public async Task TC064_TrungTen()
    {
        await Muc("categories", "MA1", "Trung ten");
        await Muc("categories", "MA2", "TRUNG TEN", status: 409, loi: "DUPLICATE_NAME");
        Assert.Single(Dong(await Goi("GET", "categories")));
    }

    [SqlServerFact]
    public async Task TC065_CapNhatGiuMa()
    {
        var a = await Muc("categories", "DM", "Ten cu");
        await Goi("PUT", $"categories/{Id(a)}", new { ten = "Ten moi" });
        var b = await Goi("GET", $"categories/{Id(a)}");
        Assert.Equal("DM", b.GetProperty("ma").GetString());
        Assert.Equal("Ten moi", b.GetProperty("ten").GetString());
    }

    [SqlServerFact]
    public async Task TC066_LocVaDangHoatDong()
    {
        var a = await Muc("categories", "LOC1", "Loc mot");
        var b = await Muc("categories", "LOC2", "Loc hai");
        await Muc("categories", "KHAC", "Khac");
        await DoiMuc("categories", Id(b), false);
        var kq = await Goi("GET", "categories?timKiem=LOC&trangThai=true");
        Assert.Equal(1, So(kq, "tongKetQua"));
        Assert.Equal(Id(a), Id(Assert.Single(Dong(kq))));
        Assert.DoesNotContain((await Goi("GET", "categories/active")).EnumerateArray(), x => Id(x) == Id(b));
    }

    [SqlServerFact]
    public async Task TC067_DangDuocSuDung()
    {
        var f = await DuLieuKho();
        await Goi("PATCH", $"categories/{f.Dm}/status", new { trangThai = false }, 409, "ITEM_IN_USE");
        Assert.True((await Goi("GET", $"categories/{f.Dm}")).GetProperty("trangThai").GetBoolean());
    }
}
