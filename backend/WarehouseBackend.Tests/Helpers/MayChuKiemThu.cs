using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WarehouseBackend.Controllers;
using WarehouseBackend.Data;
using WarehouseBackend.Models;
using Xunit;

namespace WarehouseBackend.Tests;

[CollectionDefinition("HTTP SQL")]
public sealed class NhomHttpSql : ICollectionFixture<MayChuKiemThu>;

public sealed class MayChuKiemThu : WebApplicationFactory<AuthController>, IAsyncLifetime
{
    private SqlConnectionStringBuilder? _sql;
    private readonly string _anh = Path.Combine(Path.GetTempPath(), $"Warehouse_XUnit_Anh_{Guid.NewGuid():N}");
    public string Khoa { get; } = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    private string ChuoiKetNoi => _sql?.ConnectionString ?? throw new InvalidOperationException("Chưa cấu hình SQL thử nghiệm.");
    public WarehouseDb MoDb() => new(new DbContextOptionsBuilder<WarehouseDb>().UseSqlServer(ChuoiKetNoi).Options);

    public async Task InitializeAsync()
    {
        var input = Environment.GetEnvironmentVariable("WAREHOUSE_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(input)) return;
        _sql = new SqlConnectionStringBuilder(input);
        if ((!string.IsNullOrEmpty(_sql.InitialCatalog) && !string.Equals(_sql.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
            || !string.IsNullOrEmpty(_sql.AttachDBFilename))
            throw new InvalidOperationException("Chỉ chấp nhận kết nối thử nghiệm đến master.");
        _sql.InitialCatalog = $"Warehouse_XUnit_{Guid.NewGuid():N}";
        await using var db = MoDb();
        await db.Database.MigrateAsync();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Truyền cấu hình sớm vì Program kiểm tra JWT trước khi gọi Build.
        builder.ConfigureHostConfiguration(c => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ChuoiKetNoi,
            ["Jwt:Key"] = Khoa, ["Jwt:Issuer"] = "WarehouseTest", ["Jwt:Audience"] = "WarehouseTest",
            ["Jwt:ExpireMinutes"] = "30", ["SanPhamAnh:ThuMuc"] = _anh
        }));
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDb>();
        if (db.Database.GetDbConnection().Database != _sql!.InitialCatalog)
        {
            host.Dispose();
            throw new InvalidOperationException("Host không trỏ tới database kiểm thử đã cấp.");
        }
        return host;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");

    public async Task DonDuLieuCaTruocAsync()
    {
        await using var db = MoDb();
        var ten = _sql!.InitialCatalog;
        // Chỉ dọn các dòng fixture trong database theo GUID của phiên test; không xóa database.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            IF DB_NAME() <> {ten} OR DB_NAME() NOT LIKE 'Warehouse[_]XUnit[_]%' THROW 51000, 'Unsafe test target', 1;
            DELETE FROM dbo.LichSuBienDongKhos;
            DELETE FROM dbo.ChiTietPhieuNhaps;
            DELETE FROM dbo.ChiTietPhieuXuats;
            DELETE FROM dbo.PhieuNhaps;
            DELETE FROM dbo.PhieuXuats;
            DELETE FROM dbo.TonKhos;
            DELETE FROM dbo.SanPhams;
            DELETE FROM dbo.NhaCungCaps;
            DELETE FROM dbo.DanhMucs;
            DELETE FROM dbo.DonViTinhs;
            DELETE FROM dbo.TaiKhoans;
            """);
    }

    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();
}

public abstract class KiemThuHttp(MayChuKiemThu mayChu) : IAsyncLifetime
{
    private HttpClient _http = null!;
    protected MayChuKiemThu MayChu => mayChu;
    protected const string MatKhau = "Fixture-Test9";
    protected const string MatKhauMoi = "Fixture-New7";
    protected string Token { get; private set; } = "";
    protected int AdminId { get; private set; }
    protected WarehouseDb MoDb() => mayChu.MoDb();

    public async Task InitializeAsync()
    {
        await mayChu.DonDuLieuCaTruocAsync();
        AdminId = await TaoTaiKhoan("admin-test", VaiTroTaiKhoan.Admin);
        _http = mayChu.CreateClient();
        Token = (await DangNhap("admin-test")).GetProperty("token").GetString()!;
    }

    public Task DisposeAsync()
    {
        _http?.Dispose();
        return Task.CompletedTask;
    }

    protected async Task<int> TaoTaiKhoan(string ten, VaiTroTaiKhoan vaiTro = VaiTroTaiKhoan.NhanVienKho, bool khoa = false, bool tam = false)
    {
        await using var db = MoDb();
        var tk = new TaiKhoan
        {
            TenDangNhap = ten, HoTen = ten, Email = ten + "@example.test", SoDienThoai = "0901234567",
            VaiTro = vaiTro, TrangThai = !khoa, BatBuocDoiMatKhau = tam, PhienBanXacThuc = Guid.NewGuid()
        };
        tk.MatKhauHash = new PasswordHasher<TaiKhoan>().HashPassword(tk, MatKhau);
        db.TaiKhoans.Add(tk);
        await db.SaveChangesAsync();
        return tk.Id;
    }

    protected Task<JsonElement> DangNhap(string ten, string matKhau = MatKhau, int status = 200, string? maLoi = null) =>
        Goi("POST", "auth/login", new { tenDangNhap = ten, matKhau }, status, maLoi, "");

    protected async Task<JsonElement> Goi(string verb, string path, object? body = null, int status = 200, string? maLoi = null, string? token = null)
    {
        using var ketQua = await Gui(verb, path, body is null ? null : JsonContent.Create(body), token);
        var json = await ketQua.Content.ReadAsStringAsync();
        Assert.True(status == (int)ketQua.StatusCode, $"{verb} {path}: cần {status}, thực tế {(int)ketQua.StatusCode}; {(status >= 400 || !ketQua.IsSuccessStatusCode ? json : "")}");
        if (string.IsNullOrEmpty(json)) return default;
        using var doc = JsonDocument.Parse(json);
        var data = doc.RootElement.Clone();
        if (maLoi is not null) Assert.Equal(maLoi, data.GetProperty("code").GetString());
        return data;
    }

    protected async Task<HttpResponseMessage> Gui(string verb, string path, HttpContent? content = null, string? token = null)
    {
        using var request = new HttpRequestMessage(new HttpMethod(verb), "/api/" + path) { Content = content };
        var khoa = token ?? Token;
        if (khoa.Length > 0) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", khoa);
        return await _http.SendAsync(request);
    }

    protected static int So(JsonElement json, string ten) => json.GetProperty(ten).GetInt32();
    protected static int Id(JsonElement json) => So(json, "id");
    protected static int IdPhieu(JsonElement json) => Id(json.GetProperty("phieu"));
    protected static int TrangThaiPhieu(JsonElement json) => So(json.GetProperty("phieu"), "trangThai");
    protected Task<JsonElement> Muc(string loai, string ma, string ten, string? maSoThue = null, int status = 201, string? loi = null) =>
        Goi("POST", loai, new { ma, ten, maSoThue }, status, loi);
    protected Task<JsonElement> DoiMuc(string loai, int id, bool trangThai) => Goi("PATCH", $"{loai}/{id}/status", new { trangThai });
    protected async Task<(int Sp, int Dm, int Dv, int Ncc)> DuLieuKho(int ton = 0, bool kinhDoanh = true, string ma = "SP")
    {
        var dm = Id(await Muc("categories", ma + "DM", ma + " danh muc"));
        var dv = Id(await Muc("units", ma + "DV", ma + " don vi"));
        var ncc = Id(await Muc("suppliers", ma + "NCC", ma + " nha cung cap"));
        var sp = Id(await Goi("POST", "products", SanPham(ma, dm, dv), 201));
        if (kinhDoanh) await TrangThaiSp(sp, 1);
        if (ton > 0) await NhapVaDuyet(sp, ton);
        return (sp, dm, dv, ncc);
    }

    protected static object SanPham(string ma, int dm, int dv, int gia = 5, string ten = "San pham") =>
        new { ma, ten, idDanhMuc = dm, idDonViTinh = dv, giaNhap = gia, giaBan = 10, tonKhoToiThieu = 5 };
    protected Task<JsonElement> TrangThaiSp(int id, int trangThai, int status = 200, string? loi = null) =>
        Goi("PATCH", $"products/{id}/status", new { trangThai }, status, loi);
    protected static object DongNhap(int id, int sl, decimal gia = 5) => new { sanPhamId = id, soLuong = sl, donGia = gia };
    protected static object DongXuat(int id, int sl) => new { sanPhamId = id, soLuong = sl };
    protected Task<JsonElement> Nhap(int loai, int? ncc, object[] chiTiet, int status = 201, string? loi = null) =>
        Goi("POST", "imports", new { loaiPhieuNhap = loai, nhaCungCapId = ncc, chiTiet }, status, loi);
    protected Task<JsonElement> Xuat(int lyDo, object[] chiTiet, int status = 201, string? loi = null) =>
        Goi("POST", "exports", new { loaiLyDoXuat = lyDo, chiTiet }, status, loi);
    protected async Task<int> NhapVaDuyet(int sp, int sl)
    {
        var id = IdPhieu(await Nhap(1, null, [DongNhap(sp, sl)]));
        await Duyet("imports", id);
        return id;
    }
    protected Task<JsonElement> Duyet(string loai, int id, int status = 200, string? loi = null) =>
        Goi("POST", $"{loai}/{id}/approve", status: status, maLoi: loi);
    protected async Task<int> Ton(int id) => So(await Goi("GET", $"inventory/{id}"), "soLuongTonKho");
    protected static JsonElement[] Dong(JsonElement data, string ten = "duLieu") => data.GetProperty(ten).EnumerateArray().ToArray();
}
