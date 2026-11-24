using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "LienModule")]
public sealed class KiemThuLienModuleHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC149_DuyetDongThoiHaiNhapDauKy()
    {
        var f = await DuLieuKho(0);
        var a = IdPhieu(await Nhap(1, null, [DongNhap(f.Sp, 4)]));
        var b = IdPhieu(await Nhap(1, null, [DongNhap(f.Sp, 9)]));
        var r = await Task.WhenAll(Gui("POST", $"imports/{a}/approve"), Gui("POST", $"imports/{b}/approve"));
        using var thanhCong = Assert.Single(r, x => (int)x.StatusCode == 200);
        using var loi = Assert.Single(r, x => (int)x.StatusCode == 409);
        Assert.Contains("OPENING_STOCK_NOT_ALLOWED", await loi.Content.ReadAsStringAsync());
        var ls = Assert.Single(Dong(await Goi("GET", $"inventory/{f.Sp}/history")));
        Assert.Equal(So(ls, "soLuongThayDoi"), await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC150_RollbackKhiGhiLichSuThatBai()
    {
        var f = await DuLieuKho(0);
        var b = await DuLieuKho(ma: "SP2");
        var id = IdPhieu(await Nhap(0, f.Ncc, [DongNhap(f.Sp, 2), DongNhap(b.Sp, 3)]));
        await using var db = MoDb();
        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.LichSuBienDongKhos ADD CONSTRAINT CK_KiemThuLoiLichSu CHECK (SoLuongThayDoi <> 3);
            """);
        try
        {
            await Duyet("imports", id, 500, "INTERNAL_ERROR");
            Assert.Equal(0, TrangThaiPhieu(await Goi("GET", $"imports/{id}")));
            Assert.Equal(0, await Ton(f.Sp)); Assert.Equal(0, await Ton(b.Sp));
            Assert.Empty(Dong(await Goi("GET", "inventory/history")));
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.LichSuBienDongKhos DROP CONSTRAINT CK_KiemThuLoiLichSu");
        }
    }
}
