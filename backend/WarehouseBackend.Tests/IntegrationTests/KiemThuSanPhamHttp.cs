using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "SanPham")]
public sealed class KiemThuSanPhamHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{

    private async Task TaiAnh(int id, byte[] noiDung, int status)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(noiDung);
        file.Headers.ContentType = new("image/png");
        form.Add(file, "hinhAnh", "test.png");
        using var r = await Gui("PUT", $"products/{id}/image", form);
        Assert.Equal(status, (int)r.StatusCode);
    }
    [SqlServerFact]
    public async Task TC083_TaoBanNhapTonKhong()
    {
        var f = await DuLieuKho(kinhDoanh: false);
        var sp = await Goi("GET", $"products/{f.Sp}");
        Assert.Equal(0, So(sp, "trangThai")); Assert.Equal(0, await Ton(f.Sp));
    }

    [SqlServerFact]
    public async Task TC084_TrungMa()
    {
        var f = await DuLieuKho();
        await Goi("POST", "products", SanPham("sp", f.Dm, f.Dv), 409, "DUPLICATE_CODE");
        Assert.Single(Dong(await Goi("GET", "products")));
    }

    [SqlServerFact]
    public async Task TC085_DanhMucNgung()
    {
        var f = await DuLieuKho(kinhDoanh: false);
        await DoiMuc("categories", f.Dm, false);
        await Goi("POST", "products", SanPham("KHAC", f.Dm, f.Dv), 409, "INACTIVE_REFERENCE");
    }

    [SqlServerFact]
    public async Task TC086_DonViNgung()
    {
        var f = await DuLieuKho(kinhDoanh: false);
        await DoiMuc("units", f.Dv, false);
        await Goi("POST", "products", SanPham("KHAC", f.Dm, f.Dv), 409, "INACTIVE_REFERENCE");
    }

    [SqlServerFact]
    public async Task TC087_CapNhatGiaKhongSuaChungTu()
    {
        var f = await DuLieuKho(2);
        var id = Id(Assert.Single(Dong(await Goi("GET", "imports"))));
        await Goi("PUT", $"products/{f.Sp}", SanPham("SP", f.Dm, f.Dv, 60, "Ten moi"));
        Assert.Equal(60m, (await Goi("GET", $"products/{f.Sp}")).GetProperty("giaNhap").GetDecimal());
        var pn = await Goi("GET", $"imports/{id}");
        Assert.Equal(5m, Assert.Single(Dong(pn, "chiTiet")).GetProperty("donGia").GetDecimal());
    }

    [SqlServerFact]
    public async Task TC088_LocPhanTrang()
    {
        var f = await DuLieuKho();
        var thuHai = await Goi("POST", "products", SanPham("SP2", f.Dm, f.Dv), 201);
        await TrangThaiSp(Id(thuHai), 1);
        await DuLieuKho(ma: "KHAC");
        var trang = await Goi("GET", $"products?timKiem=SP&idDanhMuc={f.Dm}&trangThai=1&trang=2&kichThuoc=1");
        Assert.Equal(2, So(trang, "tongKetQua"));
        Assert.Equal(Id(thuHai), Id(Assert.Single(Dong(trang))));
    }

    [SqlServerFact]
    public async Task TC089_KichHoat()
    {
        var f = await DuLieuKho(kinhDoanh: false);
        Assert.Equal(1, So(await TrangThaiSp(f.Sp, 1), "trangThai"));
    }

    [SqlServerFact]
    public async Task TC090_TamNgung()
    {
        var f = await DuLieuKho();
        Assert.Equal(2, So(await TrangThaiSp(f.Sp, 2), "trangThai"));
    }

    [SqlServerFact]
    public async Task TC091_ConTonKhongNgung()
    {
        var f = await DuLieuKho(2);
        await TrangThaiSp(f.Sp, 3, 409, "STOCK_REMAINS");
        Assert.Equal(1, So(await Goi("GET", $"products/{f.Sp}"), "trangThai"));
    }

    [SqlServerFact]
    public async Task TC092_KhongDoiDonViKhiDaNhap()
    {
        var f = await DuLieuKho(2);
        var dv = Id(await Muc("units", "DV2", "Don vi moi"));
        await Goi("PUT", $"products/{f.Sp}", SanPham("SP", f.Dm, dv), 409, "UNIT_IN_USE");
        Assert.Equal(f.Dv, So(await Goi("GET", $"products/{f.Sp}"), "idDonViTinh"));
    }

    [SqlServerFact]
    public async Task TC093_TaiAnhThat()
    {
        var f = await DuLieuKho();
        using var bmp = new SKBitmap(2, 2);
        using var image = SKImage.FromBitmap(bmp);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        await TaiAnh(f.Sp, png.ToArray(), 200);
        Assert.False(string.IsNullOrEmpty((await Goi("GET", $"products/{f.Sp}")).GetProperty("hinhAnh").GetString()));
        using var anh = await Gui("GET", $"products/{f.Sp}/image");
        Assert.Equal("image/png", anh.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await anh.Content.ReadAsByteArrayAsync());
    }

    [SqlServerFact]
    public async Task TC094_TuChoiNoiDungGia()
    {
        var f = await DuLieuKho();
        await TaiAnh(f.Sp, [1, 2, 3, 4], 400);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, (await Goi("GET", $"products/{f.Sp}")).GetProperty("hinhAnh").ValueKind);
        using var anh = await Gui("GET", $"products/{f.Sp}/image");
        Assert.Equal(404, (int)anh.StatusCode);
    }
}
