using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;
using System.IO.Compression;
using System.Xml.Linq;
namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "BaoCao")]
public sealed class KiemThuBaoCaoHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    private static System.Text.Json.JsonElement[] Hang(System.Text.Json.JsonElement baoCao) =>
        Dong(Assert.Single(Dong(baoCao, "bang")));

    [SqlServerFact]
    public async Task TC144_NhapTheoKyChiPhieuDuyet()
    {
        var f = await DuLieuKho(0);
        var nay = IdPhieu(await Nhap(0, f.Ncc, [DongNhap(f.Sp, 2)]));
        var cu = IdPhieu(await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)]));
        await Duyet("imports", nay); await Duyet("imports", cu);
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 4)]);
        await using var db = MoDb();
        var homQua = DateTime.UtcNow.AddDays(-1);
        await db.PhieuNhaps.Where(x => x.Id == cu).ExecuteUpdateAsync(s => s.SetProperty(x => x.NgayXuLy, homQua));
        var dong = Hang(await Goi("GET", "reports/imports?ky=hom-nay&cheDo=ChungTu"));
        Assert.Equal(nay, So(Assert.Single(dong), "phieuId"));
    }

    [SqlServerFact]
    public async Task TC145_TongXuatTheoSanPham()
    {
        var f = await DuLieuKho(9);
        await Duyet("exports", IdPhieu(await Xuat(0, [DongXuat(f.Sp, 2)])));
        await Duyet("exports", IdPhieu(await Xuat(0, [DongXuat(f.Sp, 3)])));
        await Xuat(0, [DongXuat(f.Sp, 1)]);
        var a = Assert.Single(Hang(await Goi("GET", "reports/exports?ky=hom-nay&cheDo=SanPham")));
        Assert.Equal("SP", a.GetProperty("giaTri")[0].GetString());
        Assert.Equal(5, a.GetProperty("giaTri")[4].GetInt32());
    }

    [SqlServerFact]
    public async Task TC146_TonHienTai()
    {
        var f = await DuLieuKho(6);
        var a = Assert.Single(Hang(await Goi("GET", "reports/inventory")));
        Assert.Equal("SP", a.GetProperty("giaTri")[0].GetString());
        Assert.Equal(await Ton(f.Sp), a.GetProperty("giaTri")[4].GetInt32());
    }

    [SqlServerFact]
    public async Task TC147_SoLieuNhapXuatTon()
    {
        var f = await DuLieuKho(6);
        await using (var db = MoDb())
        {
            var homQua = DateTime.UtcNow.AddDays(-1);
            await db.LichSuBienDongKhos.Where(x => x.SanPhamId == f.Sp).ExecuteUpdateAsync(s => s.SetProperty(x => x.ThoiGian, homQua));
            await db.SanPhams.Where(x => x.Id == f.Sp).ExecuteUpdateAsync(s => s.SetProperty(x => x.NgayTao, homQua.AddMinutes(-1)));
        }
        await Duyet("imports", IdPhieu(await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3)])));
        await Duyet("exports", IdPhieu(await Xuat(0, [DongXuat(f.Sp, 2)])));
        var a = Assert.Single(Hang(await Goi("GET", "reports/stock-movements?ky=hom-nay")));
        Assert.Equal(new[] { 6, 3, 2, 7 }, a.GetProperty("giaTri").EnumerateArray().Skip(4).Take(4).Select(x => x.GetInt32()).ToArray());
    }

    [SqlServerFact]
    public async Task TC148_ExcelTheoBoLocThat()
    {
        await DuLieuKho(7, ma: "MATCH");
        await DuLieuKho(8, ma: "OTHER");
        using var r = await Gui("GET", "reports/inventory/excel?timKiem=MATCH");
        Assert.Equal(200, (int)r.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", r.Content.Headers.ContentType?.MediaType);
        using var zip = new ZipArchive(await r.Content.ReadAsStreamAsync(), ZipArchiveMode.Read);
        using var data = zip.GetEntry("xl/worksheets/sheet2.xml")!.Open();
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        var sheet = XDocument.Load(data);
        var cells = sheet.Descendants(ns + "c").ToDictionary(x => (string)x.Attribute("r")!);
        Assert.Equal("MATCH", cells["A8"].Value);
        Assert.Equal("7", cells["E8"].Value);
        Assert.False(cells.ContainsKey("A9"));
        Assert.Contains("MATCH", sheet.Descendants(ns + "t").Single(x => x.Value.Contains("Bộ lọc")).Value);
    }
}
