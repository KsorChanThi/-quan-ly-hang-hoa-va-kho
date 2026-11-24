using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "NhaCungCap")]
public sealed class KiemThuNhaCungCapHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC076_TaoVaDoc()
    {
        var a = await Muc("suppliers", "MA", "Ten");
        var b = await Goi("GET", $"suppliers/{Id(a)}");
        Assert.Equal("MA", b.GetProperty("ma").GetString());
        Assert.True(b.GetProperty("trangThai").GetBoolean());
    }

    [SqlServerFact]
    public async Task TC077_TrungMa()
    {
        await Muc("suppliers", "ABC", "Ten mot");
        await Muc("suppliers", "abc", "Ten hai", status: 409, loi: "DUPLICATE_CODE");
        Assert.Single(Dong(await Goi("GET", "suppliers")));
    }

    [SqlServerFact]
    public async Task TC078_TrungMaSoThue()
    {
        await Muc("suppliers", "N1", "Mot", "0123456789");
        await Muc("suppliers", "N2", "Hai", "0123456789", 409, "DUPLICATE_TAX_CODE");
        Assert.Single(Dong(await Goi("GET", "suppliers")));
    }

    [SqlServerFact]
    public async Task TC079_NhieuMucKhongMaSoThue()
    {
        await Muc("suppliers", "N1", "Mot");
        await Muc("suppliers", "N2", "Hai");
        Assert.Equal(2, Dong(await Goi("GET", "suppliers")).Length);
    }

    [SqlServerFact]
    public async Task TC080_CapNhatGiuMa()
    {
        var a = await Muc("suppliers", "NCC", "Ten cu");
        await Goi("PUT", $"suppliers/{Id(a)}", new { ten = "Ten moi" });
        var b = await Goi("GET", $"suppliers/{Id(a)}");
        Assert.Equal("NCC", b.GetProperty("ma").GetString());
        Assert.Equal("Ten moi", b.GetProperty("ten").GetString());
    }

    [SqlServerFact]
    public async Task TC081_LocVaDangHoatDong()
    {
        var a = await Muc("suppliers", "LOC1", "Loc mot");
        var b = await Muc("suppliers", "LOC2", "Loc hai");
        await Muc("suppliers", "KHAC", "Khac");
        await DoiMuc("suppliers", Id(b), false);
        var kq = await Goi("GET", "suppliers?timKiem=LOC&trangThai=true");
        Assert.Equal(1, So(kq, "tongKetQua"));
        Assert.Equal(Id(a), Id(Assert.Single(Dong(kq))));
        Assert.DoesNotContain((await Goi("GET", "suppliers/active")).EnumerateArray(), x => Id(x) == Id(b));
    }

    [SqlServerFact]
    public async Task TC082_CoPhieuChoDuyet()
    {
        var f = await DuLieuKho();
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 2)]);
        await Goi("PATCH", $"suppliers/{f.Ncc}/status", new { trangThai = false }, 409, "ITEM_IN_USE");
    }
}
