using System.IO.Compression;
using System.Xml.Linq;
using WarehouseBackend.DTOs;
using WarehouseBackend.Services;
using Xunit;

namespace WarehouseBackend.Tests;

[Trait("Loai", "Unit")]
public class KiemThuBaoCao
{
    private sealed class DongHoCoDinh : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 24, 18, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public void HomNay_TheoLichVietNam()
    {
        var ky = Assert.IsType<KyBaoCao>(new ThoiGianBaoCao(new DongHoCoDinh()).LayKy(new(null, null, "hom-nay")));
        Assert.Equal(new DateOnly(2026, 11, 25), ky.TuNgay);
        Assert.Equal(new DateTime(2026, 11, 24, 17, 0, 0, DateTimeKind.Utc), ky.BatDauUtc);
        Assert.Equal(ky.BatDauUtc.AddDays(1), ky.KetThucUtc);
        Assert.Equal(DateTimeKind.Utc, ky.BatDauUtc.Kind);
    }

    [Theory]
    [InlineData("bay-ngay", 7)]
    [InlineData("thang-nay", 30)]
    public void KyMacDinh_SoNgay(string loai, int soNgay)
    {
        var ky = Assert.IsType<KyBaoCao>(new ThoiGianBaoCao(new DongHoCoDinh()).LayKy(new(null, null, loai)));
        Assert.Equal(soNgay, ky.DenNgay.DayNumber - ky.TuNgay.DayNumber + 1);
    }

    [Theory]
    [InlineData(365, true)]
    [InlineData(366, false)]
    [InlineData(-1, false)]
    public void KyTuyChon_GioiHan366Ngay(int chenhLech, bool hopLe)
    {
        var dau = new DateOnly(2024, 1, 1);
        Assert.Equal(hopLe, new ThoiGianBaoCao(new DongHoCoDinh()).LayKy(new(dau, dau.AddDays(chenhLech), "tuy-chon")) is not null);
    }

    [Fact]
    public void Excel_GiuMaVaKhongTaoCongThuc()
    {
        var baoCao = new PhanHoiBaoCao("Test", null, new DongHoCoDinh().GetUtcNow(), 1, 20, [], [],
            [new("TonKho", "Tồn kho", [new("Mã"), new("Tên"), new("Tồn", "number")], [new(["0001", "=1+1", 25])], 1)]);
        var (stream, ten) = new XuatExcelService().TaoTep("inventory", baoCao, default);
        using (stream)
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        {
            Assert.EndsWith(".xlsx", ten);
            using var xml = zip.GetEntry("xl/worksheets/sheet2.xml")!.Open();
            var doc = XDocument.Load(xml);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            XElement O(string id) => doc.Descendants(ns + "c").Single(x => (string?)x.Attribute("r") == id);
            Assert.Equal("inlineStr", (string?)O("A8").Attribute("t"));
            Assert.Equal("0001", O("A8").Value);
            Assert.Equal("=1+1", O("B8").Value);
            Assert.Empty(doc.Descendants(ns + "f"));
            Assert.Equal("25", O("C8").Element(ns + "v")?.Value);
        }
    }
}
