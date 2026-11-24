using Xunit;
using WarehouseBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace WarehouseBackend.Tests;

[Collection("HTTP SQL")]
[Trait("Loai", "Integration")]
[Trait("Module", "Dashboard")]
public sealed class KiemThuDashboardHttp(MayChuKiemThu mayChu) : KiemThuHttp(mayChu)
{
    [SqlServerFact]
    public async Task TC139_TongQuanHangHoa()
    {
        await DuLieuKho(); await DuLieuKho(8, ma: "SP2");
        var tk = (await Goi("GET", "dashboard/summary")).GetProperty("tonKho");
        Assert.Equal(2, So(tk, "tongSanPham")); Assert.Equal(1, So(tk, "duHang")); Assert.Equal(1, So(tk, "hetHang"));
    }

    [SqlServerFact]
    public async Task TC140_PhieuDuyetTrongKy()
    {
        var f = await DuLieuKho(7);
        await Duyet("exports", IdPhieu(await Xuat(0, [DongXuat(f.Sp, 1)])));
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 1)]);
        await Xuat(0, [DongXuat(f.Sp, 1)]);
        var hd = await Goi("GET", "dashboard/activity?ky=hom-nay");
        Assert.Equal(1, So(hd, "soPhieuNhap")); Assert.Equal(1, So(hd, "soPhieuXuat"));
    }

    [SqlServerFact]
    public async Task TC141_ChiGiaTriDaDuyet()
    {
        var f = await DuLieuKho(0);
        var id = IdPhieu(await Nhap(0, f.Ncc, [DongNhap(f.Sp, 3, 7)]));
        await Duyet("imports", id);
        await Nhap(0, f.Ncc, [DongNhap(f.Sp, 9, 100)]);
        var hd = await Goi("GET", "dashboard/activity?ky=hom-nay");
        Assert.Equal(21m, hd.GetProperty("giaTriNhap").GetDecimal());
    }

    [SqlServerFact]
    public async Task TC142_CanhBaoGioiHan()
    {
        var f = await DuLieuKho(0);
        for (int i = 1; i <= 6; i++)
        {
            var sp = Id(await Goi("POST", "products", SanPham($"CB{i}", f.Dm, f.Dv), 201));
            await TrangThaiSp(sp, 1);
        }
        var kq = await Goi("GET", "dashboard/summary");
        var cb = Dong(kq, "canhBao");
        Assert.Equal(5, cb.Length);
        Assert.Equal(7, So(kq.GetProperty("tonKho"), "tongCanhBao"));
        Assert.All(cb, x => Assert.Equal(0, So(x, "soLuongTonKho")));
    }

    [SqlServerFact]
    public async Task TC143_GanDayMoiNhatVaGioiHan()
    {
        var f = await DuLieuKho(0);
        var cuoi = 0;
        for (int i = 0; i < 11; i++)
        {
            cuoi = IdPhieu(await Nhap(0, f.Ncc, [DongNhap(f.Sp, 1)]));
            await Duyet("imports", cuoi);
        }
        var ls = Dong(await Goi("GET", "dashboard/recent-activities"));
        Assert.Equal(10, ls.Length);
        Assert.Equal(cuoi, Id(ls[0].GetProperty("chungTu")));
        var ngay = ls.Select(x => x.GetProperty("thoiGian").GetDateTime()).ToArray();
        Assert.Equal(ngay.OrderDescending().ToArray(), ngay);
    }
}
