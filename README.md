# Hệ thống quản lý kho và danh mục siêu thị

Ứng dụng quản lý tài khoản, danh mục, nhà cung cấp, sản phẩm, phiếu nhập/xuất, tồn kho và báo cáo Excel. Frontend dùng Angular, Bootstrap và SSR. Backend dùng ASP.NET Core Web API .NET 8, EF Core và SQL Server. JWT dùng để xác thực, xUnit và Vitest dùng để chạy kiểm thử.

## Cấu trúc

- `src/`, `public/` và `angular.json` là Frontend Angular ở thư mục gốc.
- `backend/WarehouseBackend.sln` chứa API và project kiểm thử.
- `backend/WarehouseBackend/` chứa nghiệp vụ, cấu hình mẫu và migration.
- `backend/WarehouseBackend.Tests/` chứa các ca Unit, Integration, tài liệu kiểm thử và bảng coverage.

Cài .NET 8 SDK và runtime, SQL Server có quyền tạo database phát triển riêng, Node.js 22 LTS tương thích Angular 21 và npm. Các lệnh dưới đây chạy bằng PowerShell từ thư mục gốc.

## Cài đặt

```powershell
dotnet restore backend/WarehouseBackend.sln
npm.cmd ci
```

## Cấu hình Backend và SQL Server

`appsettings.json` để trống chuỗi kết nối và khóa JWT. Mỗi thành viên cung cấp chuỗi kết nối đến database phát triển riêng. Có thể dùng xác thực Windows và đặt tên như `WarehouseStudentDb_Local_TenBan`. Không dùng database chính hoặc demo chung để áp dụng migration.

```powershell
$api = 'backend/WarehouseBackend/WarehouseBackend.csproj'
$ketNoi = Read-Host 'Chuỗi kết nối SQL Server tới database phát triển riêng'
$khoa = Read-Host 'Khóa JWT ngẫu nhiên tối thiểu 32 byte' -AsSecureString
$jwt = [System.Net.NetworkCredential]::new('', $khoa).Password

@{'ConnectionStrings:Default'=$ketNoi; 'Jwt:Key'=$jwt} |
    ConvertTo-Json -Compress | dotnet user-secrets set --project $api
```

Project đã có `UserSecretsId`. User Secrets được nạp khi chạy ở môi trường Development. Nếu dùng biến môi trường trong phiên PowerShell riêng, thay lệnh lưu trên bằng `$env:ConnectionStrings__Default = $ketNoi` và `$env:Jwt__Key = $jwt`. Biến môi trường cùng tên sẽ ưu tiên hơn User Secrets.

Khi cần áp dụng migration cho database phát triển mới, cài công cụ `dotnet-ef` cùng dòng EF Core 8 nếu máy chưa có. Kiểm tra đúng tên database trước khi chạy. Ví dụ yêu cầu database có tiền tố `WarehouseStudentDb_Local_`:

```powershell
$db = [System.Data.SqlClient.SqlConnectionStringBuilder]::new($ketNoi)
if ($db['Initial Catalog'] -notlike 'WarehouseStudentDb_Local_*') {
    throw 'Hãy chọn database phát triển có tên riêng.'
}
$env:ConnectionStrings__Default = $ketNoi
$env:Jwt__Key = $jwt
dotnet ef database update --project $api -- --ef-design-time
```

### Khởi tạo Admin lần đầu

Backend chỉ tạo Admin khi database đã áp dụng migration, chưa có Admin và có cấu hình khởi tạo. Đặt các biến sau trong phiên dùng để chạy Backend lần đầu. Dùng mật khẩu tạm riêng và đổi khi đăng nhập lần đầu.

```powershell
$env:AdminKhoiTao__TenDangNhap = Read-Host 'Tên đăng nhập Admin'
$env:AdminKhoiTao__HoTen = Read-Host 'Họ tên Admin'
$env:AdminKhoiTao__Email = Read-Host 'Email Admin'
$env:AdminKhoiTao__SoDienThoai = Read-Host 'Điện thoại Admin'
$env:AdminKhoiTao__MatKhau = [System.Net.NetworkCredential]::new('', (Read-Host 'Mật khẩu tạm' -AsSecureString)).Password
dotnet run --project $api --launch-profile WarehouseBackend
```

Sau khi tài khoản đã được tạo, đóng terminal khởi tạo hoặc xóa các biến `AdminKhoiTao__*` khỏi phiên trước lần chạy tiếp theo. Dùng cùng khóa JWT khi cần giữ phiên đã phát hành. Xem [README Backend](backend/WarehouseBackend/README.md) để biết các luồng nghiệp vụ và cấu hình bổ sung.

## Tạo bộ dữ liệu demo 09.3 trên máy thành viên

Dùng SQL Server được phép tạo database riêng. Từ thư mục gốc, cài công cụ `dotnet-ef` dòng 8 nếu máy chưa có. Thay tên instance trong ví dụ và chọn database mới, trống có tiền tố `WarehouseStudentDb_Local_`. `database update` có thể tạo database nếu tài khoản SQL có quyền.

```powershell
$project = 'backend/WarehouseBackend/WarehouseBackend.csproj'
$database = 'WarehouseStudentDb_Local_TenBan'
$server = 'localhost\SQLEXPRESS'
$ketNoi = "Server=$server;Database=$database;Integrated Security=True;TrustServerCertificate=True"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet user-secrets set 'ConnectionStrings:Default' $ketNoi --project $project
# Cấu hình Jwt:Key theo mục cấu hình Backend ở trên trước khi chạy lệnh tiếp theo.
dotnet ef database update --project $project --connection $ketNoi -- --ef-design-time
if ($LASTEXITCODE -ne 0) { throw 'Migration thất bại' }

$env:WAREHOUSE_DEMO_SQL = $ketNoi
dotnet run --project backend/WarehouseDemoSeed -- $database
if ($LASTEXITCODE -ne 0) { throw 'Kiểm tra database thất bại' }
dotnet run --project backend/WarehouseDemoSeed -- $database --apply
Remove-Item Env:WAREHOUSE_DEMO_SQL
```

Lần chạy mặc định chỉ kiểm tra. `--apply` chỉ tạo dữ liệu trên database trống và có đủ migration. Chạy lại khi bộ demo còn nguyên vẹn sẽ xác minh dữ liệu và báo `0 writes`. Công cụ dừng nếu gặp dữ liệu lạ hoặc bộ demo chưa hoàn chỉnh. Dừng Backend trong lúc tạo dữ liệu để tránh thao tác đồng thời. Nếu bị gián đoạn giữa chừng, giữ nguyên database để kiểm tra và dùng một database phát triển mới cho lần thử tiếp theo. Công cụ không tự chạy khi mở Backend.

Thông tin đăng nhập được sinh ngẫu nhiên vào thư mục cục bộ `%LOCALAPPDATA%\WarehouseDemo093`. Xem đường dẫn `LOGIN_REPORT` trong đầu ra công cụ. Giữ file này riêng và cập nhật bản lưu nếu bạn đổi mật khẩu lần đầu. Áp dụng các bước **Chạy ứng dụng** và **Chạy kiểm thử** bên dưới. Các Integration Test luôn dùng database SQL Server riêng theo hướng dẫn của project test.

## Chạy Backend và Frontend

```powershell
# Terminal 1
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend

# Terminal 2
npm.cmd start
```

Mở [giao diện đăng nhập](http://localhost:4200/login) hoặc [Swagger](http://localhost:5088/swagger).

## Kiểm thử và build

```powershell
$test = 'backend/WarehouseBackend.Tests/WarehouseBackend.Tests.csproj'
dotnet build backend/WarehouseBackend.sln -c Debug --no-restore
dotnet build backend/WarehouseBackend.sln -c Release --no-restore
dotnet test $test --filter 'Loai=Unit' --collect 'XPlat Code Coverage' --logger trx

npm.cmd run build
npm.cmd test -- --watch=false
```

Để chạy Integration, cung cấp `WAREHOUSE_TEST_SQLSERVER` trỏ tới `master` trên SQL Server được phép tạo database thử nghiệm. Các ca này tạo database theo GUID. Dùng [README project test](backend/WarehouseBackend.Tests/README.md) để chạy Integration, Combined, lọc theo module và xem TRX/Cobertura. Hồ sơ gồm [150 ca Backend](backend/WarehouseBackend.Tests/DANH-SACH-KIEM-THU-09.1.md) và [coverage theo module](backend/WarehouseBackend.Tests/COVERAGE-09.1.md).

<details><summary>Lịch sử kiểm thử từ Nhiệm vụ 01</summary>

Số liệu dưới đây là mốc lịch sử. Xem hồ sơ kiểm thử hiện tại ở phần trên.

## Nhiệm vụ 01 — Các Unit Test Angular chuyển sang đợt kiểm thử sau

Bộ test hiện có ghi nhận 54 đạt và 5 thất bại. Các lỗi dưới đây thuộc kỳ vọng của test hoặc trạng thái của trang nghiệp vụ. Luồng xác thực và bố cục quản trị đã được kiểm tra trên Chrome với database thử nghiệm ở Nhiệm vụ 01.

| Tệp | Tên test | Nguyên nhân | Liên quan Nhiệm vụ 01 |
| --- | --- | --- | --- |
| `src/app/app.spec.ts` | `should render title` | Test tìm `h1` mặc định của Angular. Template gốc hiện chỉ render `router-outlet`. | Không. Đây là kỳ vọng cũ của app shell, không phải lỗi hiển thị màn hình quản trị. |
| `src/app/pages/dashboard/dashboard.spec.ts` | `4. Nên render đúng các con số thống kê (Tổng sản phẩm, Sắp hết hàng)` | Fixture sửa trực tiếp trạng thái sau lần render đầu, khiến kiểm tra Angular báo `NG0100` khi nội dung chuyển từ `...` sang `150`. | Không liên quan xác thực hoặc layout. Thay đổi địa chỉ API không tạo ra lỗi cập nhật fixture. |
| `src/app/pages/dashboard/dashboard.spec.ts` | `5. Nên hiển thị thông báo rỗng khi không có hoạt động gần đây` | Fixture đổi trạng thái tải sau lần render đầu, khiến kiểm tra Angular báo `NG0100` khi nội dung chuyển từ `...` sang `0`. | Không liên quan xác thực hoặc layout. Đây là lỗi cập nhật fixture. |
| `src/app/pages/export/export.spec.ts` | `2. Nên có state mặc định: không loading và danh sách rỗng` | `ngOnInit` gọi GET và bật `isLoading`. Test kỳ vọng `false` trước khi xử lý xong yêu cầu và không mock HTTP. | Không liên quan xác thực. Lỗi do thời điểm kiểm tra trạng thái trang xuất kho. |
| `src/app/pages/export/export.spec.ts` | `4. Nên gọi console.log và alert khi chạy hàm saveExport()` | Test kỳ vọng log đồng bộ của bản cũ. Component hiện gửi POST và thông báo khi API trả thành công, còn test không mock phản hồi. | Không liên quan xác thực. Cần cập nhật test theo hành vi lưu của trang xuất kho. |

</details>
