# WarehouseBackend.Tests

Project xUnit .NET 8 dùng cùng solution với `WarehouseBackend`. Các lệnh bên dưới chạy từ thư mục gốc repository.

| Thư mục | Nội dung |
| --- | --- |
| `UnitTests/Controllers` | Ánh xạ kết quả đăng nhập sang mã HTTP và DTO |
| `UnitTests/Services` | Kiểm tra dữ liệu đầu vào, phân trang và quyền xử lý chứng từ |
| `UnitTests/Security` | Ký JWT bằng khóa ngẫu nhiên trong bộ nhớ, kiểm tra claims và dấu phiên |
| `UnitTests/Reports` | Kỳ UTC+7 và dữ liệu Excel |
| `IntegrationTests` | Kiểm tra SQL Server thật với database riêng cho mỗi lần chạy |
| `Helpers` | Điều kiện bật kiểm tra tích hợp |

## Restore, build và Unit Test

```powershell
dotnet restore backend/WarehouseBackend.sln
dotnet build backend/WarehouseBackend.sln -c Debug --no-restore
dotnet build backend/WarehouseBackend.sln -c Release --no-restore
dotnet test backend/WarehouseBackend.Tests/WarehouseBackend.Tests.csproj --list-tests
dotnet test backend/WarehouseBackend.Tests/WarehouseBackend.Tests.csproj --filter 'Loai=Unit' --logger 'trx;LogFileName=unit.trx' --collect 'XPlat Code Coverage' --results-directory backend/WarehouseBackend.Tests/TestResults/Unit
```

Lọc theo module bằng `--filter 'Loai=Unit&FullyQualifiedName~KiemThuBaoCao'`. Có thể thay `KiemThuBaoCao` bằng `KiemThuAuthController`, `KiemThuNghiepVu` hoặc `KiemThuJwt`.

Mở `unit.trx` bằng Visual Studio hoặc đọc nút `ResultSummary` trong XML. Tệp `coverage.cobertura.xml` nằm trong thư mục ID bên dưới `TestResults/Unit`. Thuộc tính gốc `line-rate` và `branch-rate` là tỷ lệ từ 0 đến 1. Coverage của Unit chỉ phản ánh các nhánh được chạy bởi nhóm Unit.

## Integration Test SQL Server

Chỉ bật với SQL Server được phép tạo database kiểm thử. Dùng chuỗi kết nối tới `master` hoặc bỏ tên database. Test dùng database `Warehouse_XUnit_<GUID>` mới, áp dụng migration sẵn có, và giữ lại database thử nghiệm để đối chiếu. Cấu hình trỏ thẳng tới database chính, demo hoặc dùng tệp đính kèm sẽ bị từ chối. Test không đọc appsettings hoặc User Secrets để suy ra kết nối.

```powershell
$env:WAREHOUSE_TEST_SQLSERVER = Read-Host 'Chuỗi kết nối SQL Server kiểm thử tới master'
dotnet test backend/WarehouseBackend.Tests/WarehouseBackend.Tests.csproj --filter 'Loai=Integration' --logger 'trx;LogFileName=integration.trx' --results-directory backend/WarehouseBackend.Tests/TestResults/Integration
Remove-Item Env:WAREHOUSE_TEST_SQLSERVER
```

Thiếu biến môi trường thì test được báo Skip kèm lý do. Với kết quả tích hợp, xem tên database riêng trong đầu ra chi tiết của ca test.

## Bổ sung ca kiểm thử

Đặt lớp theo module, gắn `Trait("Loai", "Unit")` hoặc `Trait("Loai", "Integration")`, đặt tên nghiệp vụ tiếng Việt không dấu và kiểm tra kết quả cụ thể. Unit không cần tiến trình API, Angular, SQL Server hoặc thông tin đăng nhập thật. Các ca kiểm tra khóa, giao dịch và ràng buộc SQL Server dùng database độc lập.

## Kịch bản từ bộ test cũ

Bản gốc ba tệp đã comment được chuyển ra kho lưu trữ. Các kịch bản đăng nhập, dữ liệu sản phẩm, phân quyền xử lý phiếu, tồn sau duyệt, duyệt trùng và thiếu tồn đã được đối chiếu với bộ mới. Những ca lịch sử chưa có tương đương trực tiếp là thêm sản phẩm trùng mã, tìm kiếm sản phẩm, các ca hủy chứng từ hợp lệ và một số biến thể kiểm tra chi tiết chứng từ. Giữ bản cũ để đối chiếu khi mở rộng kiểm thử theo hợp đồng hiện hành.

## Bộ kiểm thử bàn giao 09.1

Xem [danh sách TC001–TC150](DANH-SACH-KIEM-THU-09.1.md) và [coverage theo module](COVERAGE-09.1.md). Các ca TC043–TC150 chạy qua pipeline ASP.NET Core thật bằng Microsoft.AspNetCore.Mvc.Testing. Fixture dùng một database SQL Server theo GUID cho nhóm HTTP, làm sạch riêng các dòng dữ liệu thử nghiệm giữa các ca, giữ lại schema kiểm thử và không xóa database. Ca tích hợp gốc dùng database GUID riêng. Không cấu hình SQL Server thì các ca Integration ghi rõ lý do bỏ qua.

Chạy các lệnh sau từ thư mục gốc. Unit có thể chạy riêng khi chưa có SQL Server. Chỉ đặt biến SQL sau khi đã chọn máy chủ được phép tạo database kiểm thử.

```powershell
$test = 'backend/WarehouseBackend.Tests/WarehouseBackend.Tests.csproj'
$out = 'backend/WarehouseBackend.Tests/TestResults/09.1'

dotnet restore backend/WarehouseBackend.sln
dotnet build backend/WarehouseBackend.sln --no-restore -c Debug -p:OutputPath=bin/09.1-Debug/
dotnet build backend/WarehouseBackend.sln --no-restore -c Release -p:OutputPath=bin/09.1-Release/
dotnet test $test --no-build -p:OutputPath=bin/09.1-Debug/ --list-tests
dotnet test $test --no-build -p:OutputPath=bin/09.1-Debug/ --filter 'Loai=Unit' --logger 'trx;LogFileName=Unit.trx' --collect 'XPlat Code Coverage' --results-directory "$out/Unit"

$env:WAREHOUSE_TEST_SQLSERVER = Read-Host 'Chuỗi kết nối SQL Server thử nghiệm tới master'
try {
    dotnet test $test --no-build -p:OutputPath=bin/09.1-Debug/ --filter 'Loai=Integration' --logger 'trx;LogFileName=Integration.trx' --collect 'XPlat Code Coverage' --results-directory "$out/Integration"
    dotnet test $test --no-build -p:OutputPath=bin/09.1-Debug/ --filter 'Loai=Unit|Loai=Integration' --logger 'trx;LogFileName=Combined.trx' --collect 'XPlat Code Coverage' --results-directory "$out/Combined"
}
finally {
    Remove-Item Env:WAREHOUSE_TEST_SQLSERVER -ErrorAction SilentlyContinue
}

npm.cmd run build
npm.cmd test -- --watch=false
```

Lọc một module tích hợp bằng `--filter 'Loai=Integration&Module=NhapKho'`. Các module mới gồm `BaoMat`, `TaiKhoan`, `DanhMuc`, `DonViTinh`, `NhaCungCap`, `SanPham`, `NhapKho`, `XuatKho`, `TonKho`, `Dashboard`, `BaoCao` và `LienModule`. Các báo cáo TRX và Cobertura nằm trong TestResults và được Git bỏ qua.
