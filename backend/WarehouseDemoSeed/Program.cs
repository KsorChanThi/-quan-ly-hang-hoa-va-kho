using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using WarehouseBackend.Data;
using WarehouseBackend.DTOs;
using WarehouseBackend.Models;
using WarehouseBackend.Services;

if (args.Length is not (1 or 2) || args.Length == 2 && args[1] != "--apply")
    throw new ArgumentException("Nhập tên database, thêm --apply để ghi. Mặc định chỉ kiểm tra.");

var ketNoi = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("WAREHOUSE_DEMO_SQL")
    ?? throw new InvalidOperationException("Thiếu WAREHOUSE_DEMO_SQL."));
var dich = args[0];
YeuCau(dich == ketNoi.InitialCatalog && (dich.StartsWith("WarehouseStudentDb_Rehearsal_", StringComparison.Ordinal)
    || dich.StartsWith("WarehouseStudentDb_Local_", StringComparison.Ordinal)
    || dich == "WarehouseStudentDb" && ketNoi.DataSource.Equals(@"LAPTOP-GD0M5UV1\SQLEXPRESS01", StringComparison.OrdinalIgnoreCase)),
    "Database đích không thuộc phạm vi seed.");
var ghi = args.Length == 2;
const string tienTo = "D093-";
var dongHo = new DongHoDemo();
await using var db = new WarehouseDb(new DbContextOptionsBuilder<WarehouseDb>().UseSqlServer(ketNoi.ConnectionString)
    .AddInterceptors(dongHo).Options);
await db.Database.OpenConnectionAsync();
if (ghi)
{
    // Khóa phiên ngăn hai công cụ seed cùng khởi tạo. Các Service vẫn dùng khóa giao dịch nghiệp vụ riêng.
    await db.Database.ExecuteSqlRawAsync("""
        DECLARE @k int;
        EXEC @k = sys.sp_getapplock @Resource=N'Warehouse.Demo093', @LockMode='Exclusive',
            @LockOwner='Session', @LockTimeout=0;
        IF @k < 0 THROW 51009, 'Demo seed is already running.', 1;
        """);
}
YeuCau(await db.Database.SqlQuery<string>($"SELECT DB_NAME() AS [Value]").SingleAsync() == dich, "Sai database thực tế.");
var migration = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
YeuCau(migration.Length == 7 && migration.SequenceEqual(db.Database.GetMigrations()), "Schema chưa khớp 7 migration.");
var tong = await db.SanPhams.CountAsync() + await db.TaiKhoans.CountAsync() + await db.DanhMucs.CountAsync()
    + await db.DonViTinhs.CountAsync() + await db.NhaCungCaps.CountAsync() + await db.TonKhos.CountAsync()
    + await db.PhieuNhaps.CountAsync() + await db.PhieuXuats.CountAsync() + await db.ChiTietPhieuNhaps.CountAsync()
    + await db.ChiTietPhieuXuats.CountAsync() + await db.LichSuBienDongKhos.CountAsync();
if (tong != 0)
{
    await KiemTraDemo.XacMinhAsync(db);
    Console.WriteLine("DEMO_PRESENT | 0 writes");
    return;
}
Console.WriteLine($"READY | {dich} | 7 migrations | 11 empty tables");
if (!ghi) return;

// Lưu thông tin đăng nhập riêng trên máy trước khi ghi và giữ nguyên nếu chạy lại.
var baoCao = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "WarehouseDemo093", dich + "-" + Convert.ToHexString(SHA256.HashData(
        System.Text.Encoding.UTF8.GetBytes(ketNoi.DataSource)))[..8] + ".txt");
Directory.CreateDirectory(Path.GetDirectoryName(baoCao)!);
var vaiTro = new[] { VaiTroTaiKhoan.Admin, VaiTroTaiKhoan.ThuKho, VaiTroTaiKhoan.ThuKho,
    VaiTroTaiKhoan.NhanVienKho, VaiTroTaiKhoan.NhanVienKho, VaiTroTaiKhoan.NhanVienKho };
var tenTk = new[] { "admin", "thukho1", "thukho2", "nhanvien1", "nhanvien2", "nhanvien3" };
var tenNguoi = new[] { "Quản trị demo", "Thủ kho ca sáng", "Thủ kho ca chiều", "Nhân viên kho 1", "Nhân viên kho 2", "Nhân viên kho 3" };
var matKhau = tenTk.Select(_ => MatKhauMoi()).ToArray();
var tam = MatKhauMoi();
using (var tep = new StreamWriter(new FileStream(baoCao, FileMode.CreateNew, FileAccess.Write, FileShare.None)))
    for (var i = 0; i < tenTk.Length; i++)
        tep.WriteLine($"demo093.{tenTk[i]}\t{vaiTro[i]}\t{matKhau[i]}");
Console.WriteLine($"LOGIN_REPORT={baoCao}");

var hasher = new PasswordHasher<TaiKhoan>();
var taiKhoan = new TaiKhoanService(db, hasher);
var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["Jwt:Key"] = MatKhauMoi(), ["Jwt:Issuer"] = "DemoTool",
    ["Jwt:Audience"] = "DemoTool", ["Jwt:ExpireMinutes"] = "5"
}).Build();
var auth = new AuthService(db, hasher, new JwtService(cfg));
var tk = new int[6];
var danhMuc = new DanhMucService(db);
var donVi = new DonViTinhService(db);
var nhaCungCap = new NhaCungCapService(db);
var sanPham = new SanPhamService(db, new KhongLuuAnh(), NullLogger<SanPhamService>.Instance);
var nhap = new PhieuNhapService(db);
var xuat = new PhieuXuatService(db);
var hienTai = DateTime.UtcNow;
dongHo.Utc = hienTai.AddDays(-89);
for (var i = 0; i < tk.Length; i++)
{
    var ten = $"demo093.{tenTk[i]}";
    var ketQua = await taiKhoan.TaoTaiKhoanAsync(new(ten, i == 0 ? tam : matKhau[i], tenNguoi[i],
        $"{ten}@example.invalid", $"00000000{i:00}", vaiTro[i]), i == 0 ? null : tk[0]);
    tk[i] = Lay(ketQua.TrangThai, ketQua.DuLieu, ten).Id;
    if (i == 0)
        YeuCau((await auth.DoiMatKhauAsync(tk[0], new(tam, matKhau[0]))).TrangThai == TrangThaiDoiMatKhau.ThanhCong,
            "Không kích hoạt được Admin demo.");
}
string[] tenDanhMuc = ["Sữa và chế phẩm từ sữa", "Nước giải khát", "Thực phẩm khô", "Bánh kẹo",
    "Gia vị và dầu ăn", "Thực phẩm đóng hộp", "Hóa mỹ phẩm", "Đồ dùng gia đình"];
string[] tenDonVi = ["Hộp", "Chai", "Lon", "Gói", "Túi", "Thùng", "Cái", "Kg"];
string[] tenNcc = ["Sữa Đồng Cỏ", "Nước Mát", "Gạo Hạt Vàng", "Bánh Ngọt Mỗi Ngày", "Bếp Việt",
    "Thực Phẩm Đóng Hộp An Bình", "Chăm Sóc Nhà Cửa", "Gia Dụng Gọn Gàng", "Thực Phẩm Hương Quê", "Tạp Hóa Bình Minh"];
var muc = new int[8];
var dvt = new int[8];
var ncc = new int[10];
for (var i = 0; i < 8; i++)
{
    var kqMuc = await danhMuc.TaoAsync(new($"{tienTo}DM{i + 1:00}", tenDanhMuc[i], "Danh mục trình diễn", null, null, null, null, null));
    muc[i] = Lay(kqMuc.TrangThai, kqMuc.DuLieu, "danh mục").Id;
    var kqDvt = await donVi.TaoAsync(new($"{tienTo}DV{i + 1:00}", tenDonVi[i], null, null, null, null, null, null));
    dvt[i] = Lay(kqDvt.TrangThai, kqDvt.DuLieu, "đơn vị").Id;
}
for (var i = 0; i < ncc.Length; i++)
{
    var kq = await nhaCungCap.TaoAsync(new($"{tienTo}NCC{i + 1:00}", tenNcc[i], "Nhà cung cấp giả lập",
        $"00000009{i:00}", $"00000009{i:00}", $"ncc{i + 1}@example.invalid", $"Kho demo số {i + 1}", "Liên hệ demo"));
    ncc[i] = Lay(kq.TrangThai, kq.DuLieu, "nhà cung cấp").Id;
}
foreach (var id in ncc.Skip(8))
    YeuCau((await nhaCungCap.ThayDoiTrangThaiAsync(id, false)).TrangThai == TrangThaiDanhBa.ThanhCong, "Không ngừng được NCC demo.");

string[][] hang =
[
    ["Sữa tươi không đường", "Sữa tươi ít đường", "Sữa chua dâu", "Sữa chua nếp cẩm", "Sữa đặc", "Sữa đậu nành", "Sữa bột nguyên kem", "Phô mai lát"],
    ["Nước khoáng", "Trà xanh", "Nước cam", "Nước dừa", "Soda chanh", "Nước táo", "Cà phê sữa lon", "Trà đào"],
    ["Gạo thơm", "Gạo lứt", "Bún khô", "Miến dong", "Mì trứng", "Yến mạch", "Nui ống", "Đậu xanh"],
    ["Bánh quy bơ", "Bánh gạo", "Bánh xốp cacao", "Kẹo gừng", "Kẹo bạc hà", "Bánh trứng", "Kẹo dẻo trái cây", "Socola đen"],
    ["Nước mắm", "Nước tương", "Dầu đậu nành", "Dầu mè", "Muối biển", "Đường vàng", "Tiêu xay"],
    ["Cá mòi sốt cà", "Cá ngừ ngâm dầu", "Bắp hạt đóng hộp", "Đậu Hà Lan hộp", "Thịt hộp", "Pate gan", "Nấm hộp"],
    ["Nước rửa tay", "Dầu gội", "Sữa tắm", "Nước giặt", "Kem đánh răng", "Xà phòng", "Nước lau sàn"],
    ["Khăn giấy", "Miếng rửa chén", "Bàn chải", "Túi đựng rác", "Hộp đựng thực phẩm", "Găng tay", "Giấy bạc"]
];
int[][] donViTheoHang =
[
    [0,0,0,0,2,1,0,3], [1,1,1,1,2,1,2,1], [7,7,3,3,3,4,3,4],
    [0,3,0,3,3,0,4,3], [1,1,1,1,4,4,3], [2,2,2,2,2,0,2],
    [1,1,1,4,3,6,1], [5,3,6,4,6,3,0]
];
var sp = new List<int>();
for (var m = 0; m < hang.Length; m++)
    for (var i = 0; i < hang[m].Length; i++)
    {
        var stt = sp.Count;
        var gia = 12000 + stt * 850;
        var kq = await sanPham.TaoSanPhamAsync(new($"{tienTo}SP{stt + 1:000}", hang[m][i], muc[m],
            dvt[donViTheoHang[m][i]], gia, gia + 5000, 10, $"Hàng hóa demo · {tenDanhMuc[m]}"));
        var id = Lay(kq.KetQua, kq.DuLieu, $"sản phẩm {stt + 1}").Id;
        sp.Add(id);
        if (stt < 53) await DoiTrangThaiAsync(id, TrangThaiSanPham.DangKinhDoanh);
        if (stt >= 58) await DoiTrangThaiAsync(id, TrangThaiSanPham.DaNgungKinhDoanh);
    }

// 24 phiếu đã duyệt phủ 53 sản phẩm, trong đó 6 phiếu đầu kỳ được lập trước mọi lần nhập khác.
for (var i = 0; i < 24; i++)
{
    dongHo.Utc = i == 23 ? hienTai.AddMinutes(-20) : hienTai.AddDays(-88 + 3 * i);
    var dauKy = i < 6;
    var dong = Enumerable.Range(i, 53).Where(j => j < 53 && j % 24 == i)
        .Select(j => new DongNhap(sp[j], j is >= 36 and < 44 ? 11 : 30, 12000 + j * 850, null)).ToArray();
    await TaoNhapAsync(i, dong, dauKy, 1);
}
for (var i = 24; i < 35; i++)
{
    dongHo.Utc = hienTai.AddDays(-16).AddMinutes(i);
    await TaoNhapAsync(i, [new(sp[i - 24], 12, 17000 + i * 100, null)], false, i < 29 ? 0 : i < 32 ? 2 : 3);
}
foreach (var id in sp.Skip(48).Take(5)) await DoiTrangThaiAsync(id, TrangThaiSanPham.TamNgung);

// Xuất qua chứng từ để 8 mặt hàng chạm ngưỡng, 4 mặt hàng hết tồn, và giữ 36 mặt hàng đủ hàng.
for (var i = 0; i < 45; i++)
{
    dongHo.Utc = i switch
    {
        < 8 => hienTai.AddDays(-49 + 3 * i),
        11 or 31 => hienTai.AddMinutes(-15),
        < 32 => hienTai.AddDays(-18 + i / 2.0),
        _ => hienTai.AddMinutes(i - 45)
    };
    var lyDo = (LoaiLyDoXuat)(i % 4);
    var j = i switch { < 12 => 36 + i, 13 => 48, < 32 => i - 12, _ => i - 32 };
    var sl = i is >= 8 and < 12 ? 30 : 1;
    var lap = new NguoiThucHienXuat(tk[3 + i % 3], false);
    var duyet = new NguoiThucHienXuat(tk[i % 3], true);
    var kq = await xuat.TaoPhieuXuatAsync(lap, new(lyDo,
        lyDo == LoaiLyDoXuat.Khac ? "Chuẩn bị hàng cho buổi trình diễn" : null,
        $"{tienTo}X{i + 1:00}", [new(sp[j], sl, null)]));
    var id = Lay(kq.TrangThai, kq.DuLieu, $"phiếu xuất {i + 1}").Phieu.Id;
    dongHo.Utc = dongHo.Utc.AddSeconds(1);
    if (i < 32) YeuCau((await xuat.DuyetPhieuXuatAsync(id, duyet)).TrangThai == KetQuaXuat.ThanhCong, $"Duyệt xuất {i + 1}");
    else if (i >= 41) YeuCau((await xuat.HuyPhieuXuatAsync(id, lap, "Thay đổi kế hoạch bổ sung hàng")).TrangThai == KetQuaXuat.ThanhCong, $"Hủy xuất {i + 1}");
    else if (i >= 37) YeuCau((await xuat.TuChoiPhieuXuatAsync(id, duyet, "Cần xác nhận lại nhu cầu")).TrangThai == KetQuaXuat.ThanhCong, $"Từ chối xuất {i + 1}");
    db.ChangeTracker.Clear();
}
await KiemTraDemo.XacMinhAsync(db);
Console.WriteLine("DEMO_CREATED");

async Task DoiTrangThaiAsync(int id, TrangThaiSanPham trangThai) =>
    YeuCau((await sanPham.ThayDoiTrangThaiAsync(id, trangThai)).KetQua == KetQuaSanPham.ThanhCong, $"Trạng thái SP {id}");
async Task TaoNhapAsync(int i, DongNhap[] dong, bool dauKy, int trangThai)
{
    var lap = dauKy ? new NguoiThucHienNhap(tk[1], true) : new(tk[3 + i % 3], false);
    var duyet = new NguoiThucHienNhap(tk[i % 3], true);
    var kq = await nhap.TaoPhieuNhapAsync(lap, new(dauKy ? LoaiPhieuNhap.NhapDauKy : LoaiPhieuNhap.NhapNcc,
        dauKy ? null : ncc[i % 8], $"{tienTo}N{i + 1:00}", dong));
    var id = Lay(kq.TrangThai, kq.DuLieu, $"phiếu nhập {i + 1}").Phieu.Id;
    dongHo.Utc = dongHo.Utc.AddSeconds(1);
    var xuLy = trangThai switch
    {
        1 => await nhap.DuyetPhieuNhapAsync(id, duyet),
        2 => await nhap.TuChoiPhieuNhapAsync(id, duyet, "Chờ xác minh chứng từ nhà cung cấp"),
        3 => await nhap.HuyPhieuNhapAsync(id, lap, "Lịch giao hàng thay đổi"),
        _ => kq
    };
    YeuCau(xuLy.TrangThai == KetQuaNhap.ThanhCong, $"Xử lý nhập {i + 1} · {xuLy.TrangThai}");
    db.ChangeTracker.Clear();
}

static string MatKhauMoi() => "Aa9!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
static T Lay<T>(Enum ketQua, T? duLieu, string thaoTac) where T : class
{
    YeuCau(ketQua.ToString() == "ThanhCong" && duLieu is not null, $"{thaoTac} · {ketQua}");
    return duLieu!;
}
static void YeuCau(bool hopLe, string thongBao)
{
    if (!hopLe) throw new InvalidOperationException(thongBao);
}
