# Warehouse Backend

ASP.NET Core Web API .NET 8, Entity Framework Core và SQL Server. Frontend Angular dùng API phát triển tại `http://localhost:5088/api`.

## Cấu hình và chạy trên Windows

Đứng ở thư mục gốc dự án. Cấu hình trong cùng terminal dùng để chạy API. Có thể đặt các giá trị này qua biến môi trường hoặc kho secret của môi trường triển khai.

```powershell
$env:ConnectionStrings__Default = Read-Host 'Chuỗi kết nối SQL Server'
$env:Jwt__Key = [System.Net.NetworkCredential]::new('', (Read-Host 'Khóa JWT tối thiểu 32 byte' -AsSecureString)).Password
dotnet ef migrations list --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
```

## Sao lưu và áp dụng migration cho database chính

1. Trong SSMS, kết nối đúng SQL Server theo `ConnectionStrings__Default`. Cấu hình hiện tại đã được kiểm tra trên `LAPTOP-GD0M5UV1\SQLEXPRESS01`, database `WarehouseStudentDb`, dùng xác thực Windows. Xác nhận tên server và database bằng truy vấn dưới đây. Lịch sử đã kiểm tra hiện ở `20261123191551_InitialCreate`.

```sql
SELECT SERVERPROPERTY('ServerName') AS TenServer, DB_NAME() AS TenDatabase;
SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
```

2. Chọn một tên tệp `.bak` mới trong thư mục trên máy SQL Server mà tài khoản dịch vụ SQL Server có quyền ghi. Chạy sao lưu đầy đủ và xác minh bản sao. Thay đường dẫn ví dụ trong cả hai lệnh bằng đường dẫn thực tế. Hẹn thời điểm bảo trì và hạn chế ghi dữ liệu trong lúc sao lưu, áp dụng migration và kiểm tra.

```sql
BACKUP DATABASE [WarehouseStudentDb]
TO DISK = N'C:\SQLBackups\WarehouseStudentDb_pre_auth_2026-11-25.bak'
WITH COPY_ONLY, CHECKSUM;

RESTORE VERIFYONLY
FROM DISK = N'C:\SQLBackups\WarehouseStudentDb_pre_auth_2026-11-25.bak'
WITH CHECKSUM;
```

`COPY_ONLY` giữ nguyên chuỗi sao lưu định kỳ. `RESTORE VERIFYONLY` kiểm tra bản sao mà không khôi phục dữ liệu. Nếu cần xác nhận khả năng phục hồi, thử khôi phục sang database riêng. [Microsoft Learn về COPY_ONLY](https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/copy-only-backups-sql-server) · [Microsoft Learn về checksum](https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/enable-or-disable-backup-checksums-during-backup-or-restore-sql-server)

3. Dùng đúng cấu hình kết nối đã kiểm tra để xuất SQL trước khi chạy. Chiều nâng cấp của migration này thêm cột `BatBuocDoiMatKhau` mặc định `false`, ghi một dòng lịch sử EF và thực thi trong giao dịch. Chiều hạ cấp xóa cột cùng các giá trị của cột. Mọi quyết định khôi phục database chính cần được xử lý riêng sau khi đánh giá dữ liệu phát sinh kể từ bản sao lưu.

```powershell
dotnet ef migrations script 20261123191551_InitialCreate 20261124172021_BoSungBatBuocDoiMatKhau --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
```

4. Sau khi sao lưu đã được xác minh và người dùng xác nhận, áp dụng đúng migration đích. Kiểm tra lại lịch sử EF và cột mới, rồi kiểm thử đăng nhập bằng tài khoản hiện có. Thử đổi mật khẩu hoặc kiểm tra trạng thái khóa trên database chính chỉ với tài khoản đã được phép sử dụng cho trường hợp đó.

```powershell
dotnet ef database update 20261124172021_BoSungBatBuocDoiMatKhau --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
```

```sql
SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT COL_LENGTH('dbo.TaiKhoans', 'BatBuocDoiMatKhau') AS DoDaiCot;
```

## Khởi động API

Nếu chưa có Admin, cung cấp đủ thông tin để API tạo Admin đầu tiên. Mật khẩu tạm là thông tin nhạy cảm và phải được đổi khi đăng nhập lần đầu. Khi đã có Admin, quá trình này giữ nguyên tài khoản hiện có.

```powershell
$env:AdminKhoiTao__TenDangNhap = Read-Host 'Tên đăng nhập'
$env:AdminKhoiTao__HoTen = Read-Host 'Họ tên'
$env:AdminKhoiTao__Email = Read-Host 'Email'
$env:AdminKhoiTao__SoDienThoai = Read-Host 'Điện thoại'
$env:AdminKhoiTao__MatKhau = [System.Net.NetworkCredential]::new('', (Read-Host 'Mật khẩu tạm' -AsSecureString)).Password
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Sau lần khởi tạo đầu tiên, bỏ cấu hình `AdminKhoiTao__*` khỏi môi trường chạy. Duy trì cùng khóa JWT qua các lần khởi động nếu cần giữ phiên đăng nhập. Swagger ở `http://localhost:5088/swagger`. Chạy `npm start` trong terminal khác để mở giao diện tại `http://localhost:4200`.

## Kiểm tra đăng nhập

1. Mở `/admin/dashboard` khi chưa có phiên và kiểm tra chuyển về `/login`.
2. Gửi `POST /api/auth/login` với `tenDangNhap` và `matKhau`. Tên không tồn tại hoặc sai mật khẩu trả `401 INVALID_CREDENTIALS`. Tài khoản bị khóa chỉ trả `403 ACCOUNT_LOCKED` khi mật khẩu đúng.
3. Với tài khoản mới, giao diện chuyển tới `/doi-mat-khau`. Thử gọi API quản trị bằng JWT tạm để kiểm tra giới hạn truy cập.
4. Gửi `POST /api/auth/change-password` với Bearer token, `matKhauHienTai` và `matKhauMoi`. Đăng nhập và đổi mật khẩu trả đối tượng phiên có `token` và `batBuocDoiMatKhau`; JWT cũ mất hiệu lực sau khi đổi mật khẩu.
5. Kiểm tra tên và vai trò trên Topbar. Đăng xuất rồi mở lại trang quản trị để kiểm tra phiên đã được xóa.


## Nhiệm vụ 02 — Chạy module tài khoản trên database thử nghiệm

Chỉ dùng database SQL Server dành riêng cho kiểm thử và đặt `ConnectionStrings__Default` trỏ đúng database đó. Thiết lập `Jwt__Key` trong terminal theo phần cấu hình ở trên, sau đó áp dụng migration tới phiên bản quản lý tài khoản.

```powershell
dotnet ef database update 20261124173857_BaoVePhienTaiKhoan --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Đặt các biến `AdminKhoiTao__*` trước khi chạy API nếu database thử nghiệm chưa có Admin. Chạy `npm start`, đăng nhập và đổi mật khẩu tạm lần đầu. Admin mở `/admin/tai-khoan` để xem, cấp và quản lý tài khoản. Mọi người dùng đã đổi mật khẩu tạm có thể mở `/admin/ho-so` từ menu Topbar.

Thử lọc, phân trang và thêm một tài khoản. Kiểm tra báo lỗi khi tạo tên đăng nhập hoặc email trùng khác hoa thường. Thử cập nhật, khóa, mở khóa và đặt lại mật khẩu. Đăng nhập bằng tài khoản nhân viên để kiểm tra giới hạn truy cập, chỉnh sửa hồ sơ và đổi mật khẩu.

Migration mới thêm `PhienBanXacThuc` để token đã bị thu hồi không có hiệu lực trở lại khi mở khóa hoặc khôi phục vai trò. Nó cũng đặt đối chiếu không phân biệt hoa thường cho tên đăng nhập và email. Khi dự kiến triển khai lên một database có dữ liệu, cần kiểm tra xung đột tên đăng nhập/email theo collation mới trước khi áp dụng. Các JWT phát hành trước migration sẽ cần đăng nhập lại.


## Nhiệm vụ 03 — Danh mục, đơn vị tính và nhà cung cấp

Dùng database SQL Server thử nghiệm đã áp dụng migration Nhiệm vụ 01 và 02. Kiểm tra nhóm trùng theo `Latin1_General_100_CI_AS` trước khi cập nhật, gồm mã của cả ba bảng, tên danh mục, tên đơn vị tính và mã số thuế nhà cung cấp có giá trị. Khi thấy nhóm trùng, dừng để đối chiếu dữ liệu. Không xóa, gộp hoặc sửa bản ghi tự động.

Từ thư mục gốc, đặt `ConnectionStrings__Default` của database thử nghiệm và `Jwt__Key` theo hướng dẫn trên. Sau đó chạy:

```powershell
dotnet ef database update 20261124175156_BaoVeDuLieuDanhBa --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
npm start
```

Chạy `npm start` trong terminal riêng. Mở `/admin/categories`, `/admin/units` và `/admin/suppliers`. Admin và Thủ kho có quyền thay đổi dữ liệu. Nhân viên kho xem danh sách, xem chi tiết, tìm kiếm và lọc.

Mỗi API `/api/categories`, `/api/units` và `/api/suppliers` hỗ trợ `GET` danh sách, `GET /{id}`, `POST`, `PUT /{id}` và `PATCH /{id}/status`. Danh sách nhận `timKiem`, `trangThai`, `trang` và `kichThuoc` tối đa 100. Thay đổi trạng thái gửi `{ "trangThai": false }` để ngừng hoặc `true` để khôi phục.

Các endpoint `GET /api/categories/active`, `GET /api/units/active` và `GET /api/suppliers/active` trả toàn bộ lựa chọn đang hoạt động gồm `id`, `ma` và `ten`. Các module tạo liên kết trong tương lai dùng danh sách này và kiểm tra lại trạng thái ở Backend khi ghi liên kết. Các liên kết đã có vẫn giữ nguyên khi đối tượng ngừng hoạt động.


## Nhiệm vụ 04 — Sản phẩm và ảnh sản phẩm

Dùng database thử nghiệm đã áp dụng migration của Nhiệm vụ 03. Trước khi áp dụng, kiểm tra mã sản phẩm theo collation mới. Nếu có nhóm trùng, dừng để đối chiếu dữ liệu.

```sql
SELECT MaSanPham COLLATE Latin1_General_100_CI_AS AS Ma, COUNT(*) AS SoLuong
FROM dbo.SanPhams
GROUP BY MaSanPham COLLATE Latin1_General_100_CI_AS
HAVING COUNT(*) > 1;
```

Đặt `ConnectionStrings__Default` trỏ tới database thử nghiệm và cấu hình `Jwt__Key` theo hướng dẫn trên. Khi cần, đặt `SanPhamAnh__ThuMuc` trỏ tới thư mục lưu ảnh riêng mà tiến trình API có quyền đọc và ghi. Mặc định ứng dụng lưu tại `backend/WarehouseBackend/App_Data/AnhSanPham`. Thư mục này nằm ngoài web root và được bỏ qua trong Git.

```powershell
dotnet ef database update 20261124180418_MaSanPhamKhongPhanBietHoaThuong --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Chạy `npm start` trong terminal riêng rồi mở `/admin/products`. Admin và Thủ kho có quyền ghi. Nhân viên kho có thể xem, tìm kiếm, lọc và xem số lượng tồn kho. Sản phẩm mới ở trạng thái Bản nháp và có tồn kho bằng 0.

`GET /api/products` nhận `timKiem`, `idDanhMuc`, `idDonViTinh`, `trangThai`, `trang` và `kichThuoc`. `GET /api/products/active` trả toàn bộ sản phẩm đang kinh doanh. `POST /api/products`, `PUT /api/products/{id}` và `PATCH /api/products/{id}/status` lần lượt tạo, sửa và chuyển trạng thái. `GET /api/products/{id}` trả giá, danh mục, đơn vị tính, tồn kho và trạng thái. `GET|PUT|DELETE /api/products/{id}/image` đọc, thay và gỡ ảnh. Khi tải ảnh, gửi trường `hinhAnh` bằng multipart/form-data. JPEG, PNG và WebP được giải mã và mã hóa lại. Tệp đầu vào tối đa 5 MB, ảnh giải mã tối đa 16 triệu pixel.

### Quy ước cho các module nhập, xuất và tồn kho sau này

- `BanNhap` và `DaNgungKinhDoanh` không được dùng để lập phiếu nhập hoặc xuất thông thường.
- `DangKinhDoanh` được dùng để nhập và xuất kho.
- `TamNgung` không được dùng để lập phiếu nhập mới. Phiếu xuất vẫn có thể lập để xử lý tồn hiện có theo lý do hợp lệ.
- Kiểm tra lại điều kiện tại lúc duyệt phiếu. Giữ nguyên giá và các liên kết lịch sử.
- Mở transaction, lấy khóa SQL Server `Warehouse.NghiepVuKho` qua `KhoaNghiepVuKho.LayAsync`, rồi mới đọc hoặc khóa các hàng nghiệp vụ. Đọc trạng thái sản phẩm, danh mục, đơn vị tính, tồn kho và phiếu trong giao dịch. Các thao tác tạo hoặc duyệt phiếu, cập nhật tồn và thay đổi trạng thái liên quan cần dùng cùng thứ tự khóa.


## Nhiệm vụ 05 — Phiếu nhập kho

Dùng database SQL Server thử nghiệm đã áp dụng migration Nhiệm vụ 01–04. Thiết lập `ConnectionStrings__Default` và `Jwt__Key` như phần cấu hình ở trên. Migration mới chỉ thêm `PhieuNhaps.NgayCapNhat` dạng nullable, giữ `NULL` cho chứng từ cũ.

```powershell
dotnet ef migrations script 20261124180418_MaSanPhamKhongPhanBietHoaThuong 20261124182246_ThoiDiemCapNhatPhieuNhap --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet ef database update 20261124182246_ThoiDiemCapNhatPhieuNhap --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Chạy `npm start` trong terminal riêng, đăng nhập rồi mở `/admin/import`. Dùng tài khoản Nhân viên kho để lập phiếu nhà cung cấp và thử sửa hoặc hủy phiếu của chính mình. Dùng Admin hoặc Thủ kho để lập phiếu đầu kỳ, duyệt, từ chối và hủy phiếu chờ duyệt. Kiểm tra số lượng từ `/admin/products` sau khi duyệt.

- `GET /api/imports` lọc theo mã phiếu, tên nhà cung cấp hoặc người lập, loại phiếu, trạng thái, nhà cung cấp và khoảng ngày lập UTC. Kết quả sắp xếp theo ngày lập và ID mới nhất. Thống kê dùng toàn bộ phiếu, còn giá trị đã nhập chỉ tính phiếu đã duyệt.
- `GET /api/imports/{id}` đọc chi tiết. `POST /api/imports` lập phiếu. `PUT /api/imports/{id}` sửa nội dung. Gửi phiên bản `phienBan` lấy từ chi tiết để phát hiện bản sửa cũ.
- `POST /api/imports/{id}/approve`, `POST /api/imports/{id}/reject` và `POST /api/imports/{id}/cancel` xử lý phiếu. Từ chối và hủy cần `{ "lyDo": "..." }`.
- Mã phiếu gồm tiền tố `PN-`, ngày UTC và GUID. Unique index hiện có bảo vệ tính duy nhất. Đơn giá và thành tiền trong chi tiết là giá của chứng từ. Tên sản phẩm, đơn vị tính và nhà cung cấp đọc từ quan hệ hiện tại, do model chưa lưu snapshot tên.

### Giao dịch duyệt và quy ước cho Nhiệm vụ 06

Mở transaction ở mức `Serializable`, lấy khóa `Warehouse.NghiepVuKho` bằng `KhoaNghiepVuKho.LayAsync` trước khi đọc phiếu và các dữ liệu nghiệp vụ. Đọc lại chứng từ và xác minh toàn bộ sản phẩm, nhà cung cấp, tiền, tồn kho và điều kiện đầu kỳ. Tính tồn trước và tồn sau theo từng sản phẩm, ghi một dòng lịch sử cho mỗi dòng phiếu, rồi cập nhật người duyệt, thời điểm và trạng thái. Lưu và commit trong cùng giao dịch. Khi thiếu bản ghi tồn hoặc có lỗi giữa chừng, giữ nguyên phiếu và dữ liệu kho.

Nhập đầu kỳ kiểm tra tồn bằng 0, lịch sử biến động nhập/xuất và chi tiết phiếu nhập/xuất đã duyệt. Kiểm tra ở lúc lập, sửa và duyệt. Hủy hoặc từ chối chỉ cập nhật thông tin xử lý phiếu.

Xuất kho phải lấy cùng khóa trước khi đọc phiếu, sản phẩm và tồn kho, kiểm tra quyền và trạng thái dưới khóa, rồi trừ tồn, ghi biến động và kết thúc chứng từ trong cùng transaction. Dùng thuộc tính `rowversion` hiện có và kiểm tra không âm hoặc vượt giới hạn kiểu dữ liệu. Giữ đơn giá lịch sử và giá hiện hành của sản phẩm theo đúng nghiệp vụ.


## Nhiệm vụ 06 — Phiếu xuất kho

Dùng database thử nghiệm đã áp dụng migration Nhiệm vụ 01–05. Thiết lập `ConnectionStrings__Default` và `Jwt__Key` theo phần cấu hình. Xem SQL nâng cấp trước khi áp dụng.

```powershell
dotnet ef migrations script 20261124182246_ThoiDiemCapNhatPhieuNhap 20261124184539_ThoiDiemCapNhatPhieuXuat --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet ef database update 20261124184539_ThoiDiemCapNhatPhieuXuat --project backend/WarehouseBackend/WarehouseBackend.csproj -- --ef-design-time
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Chạy `npm start` trong terminal riêng và mở `/admin/export`. Tạo phiếu bằng sản phẩm đang kinh doanh còn tồn. Thử lý do Hàng hỏng trên sản phẩm tạm ngưng còn tồn, sau đó đổi sang Bổ sung quầy để xem cảnh báo. Khi duyệt thành công, tải lại `/admin/products` để đối chiếu tồn thực tế.

- `GET /api/exports` hỗ trợ lọc ngày lập UTC, lý do và trạng thái. Kết quả ưu tiên phiếu mới nhất và thống kê số phiếu toàn bộ theo trạng thái. Cột số dòng đếm sản phẩm trong phiếu để tránh cộng các đơn vị tính khác nhau.
- `GET /api/exports/eligible-products?loaiLyDoXuat=0` trả toàn bộ lựa chọn còn tồn theo lý do. Giá trị lý do lần lượt là `0` bổ sung quầy, `1` hàng hỏng, `2` nội bộ, `3` khác. Lý do Khác yêu cầu `lyDoChiTiet`. Endpoint `/api/products/active` giữ hợp đồng cũ cho nhập kho.
- `GET /api/exports/{id}` đọc chi tiết, `POST /api/exports` tạo phiếu và `PUT /api/exports/{id}` cập nhật. Form gửi `phienBan` từ chi tiết để phát hiện bản sửa cũ. Phiếu mới có mã `PX-` theo ngày UTC và GUID.
- `POST /api/exports/{id}/approve`, `/reject` và `/cancel` xử lý phiếu chờ duyệt. Từ chối và hủy nhận `{ "lyDo": "..." }`. Thiếu tồn trả `409 INSUFFICIENT_STOCK` kèm `thieuTon` theo dòng, giữ phiếu ở trạng thái chờ duyệt.
- Migration chỉ thêm `PhieuXuats.NgayCapNhat` dạng nullable, giữ NULL cho phiếu cũ. Tên sản phẩm và đơn vị tính trong chi tiết đọc từ quan hệ hiện tại. Model lưu số lượng xuất từng dòng.

### Quy ước cho Nhiệm vụ 07

Tạo và sửa phiếu kiểm tra tồn thực tế, giữ nguyên tồn trong database. Khi duyệt, mở giao dịch Serializable, lấy khóa SQL Server `Warehouse.NghiepVuKho` rồi đọc lại phiếu, sản phẩm và tồn. Trừ tồn từng dòng, ghi biến động âm có liên kết `PhieuXuatId`, rồi lưu trạng thái và commit cùng giao dịch. Thiếu tồn, mất điều kiện nghiệp vụ hoặc thiếu bản ghi tồn đều giữ nguyên dữ liệu. Tồn hiển thị lấy từ `TonKho`, lịch sử dùng công thức `TonSau = TonTruoc + SoLuongThayDoi`. Các thao tác ghi tồn hoặc lịch sử sau này phải dùng chung thứ tự khóa và kiểm tra lại dữ liệu trong giao dịch.


## Nhiệm vụ 07 — Tồn kho, cảnh báo và lịch sử biến động

Dùng SQL Server thử nghiệm đã áp dụng `20261124184539_ThoiDiemCapNhatPhieuXuat`. Nhiệm vụ này không có migration mới. Thiết lập `ConnectionStrings__Default` và `Jwt__Key` như phần cấu hình, rồi chạy:

```powershell
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Chạy `npm start` trong terminal riêng. Mở `/admin/inventory` để truy vấn tồn, `/admin/inventory/alerts` để xem cảnh báo, `/admin/inventory/history` để xem lịch sử và `/admin/inventory/{productId}` để xem tồn cùng lịch sử riêng. Chọn mã chứng từ để mở chi tiết phiếu nhập hoặc xuất theo quyền hiện tại.

- `GET /api/inventory` tìm theo mã/tên và lọc `idDanhMuc`, `trangThai`, `tinhTrang`. `GET /api/inventory/{productId}` trả sản phẩm và dòng tồn chính thức từ `TonKhos`. Tình trạng `0` là hết hàng, `1` là tồn dương không vượt ngưỡng, `2` là đủ hàng, `3` là dữ liệu bất thường. Dòng tồn bị thiếu trả số lượng và ngày cập nhật bằng NULL. Lỗi được nhận diện riêng và ghi log, không tạo hoặc sửa dữ liệu.
- `GET /api/inventory/summary` đếm trên toàn bộ sản phẩm và tách các nhóm của sản phẩm đang kinh doanh. Các sản phẩm bất thường có số đếm riêng. `GET /api/inventory/alerts` chỉ lấy sản phẩm đang kinh doanh hết hàng hoặc tồn thấp, hỗ trợ tìm theo mã/tên, danh mục và loại cảnh báo. Hết hàng đứng trước tồn thấp, sau đó sắp theo ID.
- `GET /api/inventory/history` và `GET /api/inventory/{productId}/history` lọc `timKiem`, `sanPhamId`, `maChungTu`, `loaiBienDong`, `nguoiThucHienId`, `tuNgay`, `denNgay`. Khoảng ngày dùng UTC và tính cả hai đầu. Kết quả sắp theo thời điểm rồi ID giảm dần. ID lịch sử dạng chuỗi để giữ nguyên chính xác giá trị SQL bigint trên JavaScript. Các API danh sách nhận `trang` và `kichThuoc` tối đa 100.
- Lịch sử trả nguyên số có dấu, tồn trước và tồn sau đã lưu. Chỉ mở liên kết khi bản ghi có đúng quan hệ phiếu nhập hoặc phiếu xuất. Tên sản phẩm, đơn vị tính và người thực hiện đọc từ liên kết hiện tại, do model chưa lưu snapshot tên.
- Truy vấn dùng `AsNoTracking`; giao dịch đọc ngắn ở mức Serializable giữ nhất quán số đếm và trang. Không lấy khóa ứng dụng độc quyền, không dùng `NOLOCK` và không sinh dữ liệu khi đọc. Giữ index hiện có theo sản phẩm và thời điểm; chưa bổ sung index mới.

### Quy ước cho Nhiệm vụ 08

Tái sử dụng `/api/inventory/summary` cho các số đếm tồn và cảnh báo toàn hệ thống. Dùng API lịch sử khi cần danh sách chứng từ/biến động, giữ nguyên quy ước UTC và dấu số lượng. Không cộng số lượng thuộc các đơn vị khác nhau, không dùng chứng từ chờ duyệt để tính tồn hoặc xuất nhập thực tế, và tách dữ liệu bất thường ra khỏi thống kê hợp lệ.

## Nhiệm vụ 08 — Dashboard và báo cáo kho

Cấu hình API và JWT như phần **Cấu hình và chạy trên Windows**, với `ConnectionStrings__Default` trỏ tới SQL Server thử nghiệm đã áp dụng đến `20261124184539_ThoiDiemCapNhatPhieuXuat`. Nhiệm vụ này giữ schema và snapshot hiện tại. Không chạy migration, khởi tạo Admin hoặc thử thao tác ghi trên `WarehouseStudentDb`.

```powershell
dotnet build backend/WarehouseBackend/WarehouseBackend.csproj
dotnet build backend/WarehouseBackend/WarehouseBackend.csproj -c Release
dotnet run --project backend/WarehouseBackend/WarehouseBackend.csproj --launch-profile WarehouseBackend
```

Dùng terminal khác chạy `npm start` và mở `http://localhost:4200`. Để chạy bản SSR từ đầu ra `npm run build` trên máy local, đặt `$env:NG_ALLOWED_HOSTS = "localhost"` và `$env:PORT = "4200"` trong terminal riêng, rồi chạy `npm run serve:ssr:He-thong-quan-ly-kho-va-danh-muc-cua-sieu-thi`. Swagger ở `http://localhost:5088/swagger`.

| Chức năng | Route Angular | API GET |
| --- | --- | --- |
| Dashboard | `/admin/dashboard` | `/api/dashboard/summary`, `/api/dashboard/activity`, `/api/dashboard/recent-activities` |
| Nhập kho | `/admin/reports/imports` | `/api/reports/imports` |
| Xuất kho | `/admin/reports/exports` | `/api/reports/exports` |
| Tồn hiện tại | `/admin/reports/inventory` | `/api/reports/inventory` |
| Nhập – xuất – tồn | `/admin/reports/stock-movements` | `/api/reports/stock-movements` |

`/admin/reports` chuyển tới báo cáo nhập. Dashboard dùng được với Admin, ThuKho và NhanVienKho. Các trang báo cáo và hậu tố `/excel` của bốn API báo cáo chỉ dành cho Admin và ThuKho. JWT tạm vẫn phải đổi mật khẩu theo chính sách hiện hành. Liên kết chứng từ mở màn hình nhập/xuất với `phieuId` thực tế.

### Ngày và bộ lọc

- Các kỳ `hom-nay`, `bay-ngay`, `thang-nay`, `tuy-chon` được xác định ở UTC+7. Mặc định là tháng hiện tại. Truyền `tuNgay`, `denNgay` dạng `yyyy-MM-dd` cho kỳ tùy chọn, tối đa 366 ngày. Backend chuyển 00:00 ngày đầu và 00:00 ngày kế sau ngày cuối sang UTC, sau đó lọc theo `>=` và `<`.
- Danh sách nhận `trang`, `kichThuoc` (tối đa 100). `cheDo` là `ChungTu` mặc định, `SanPham`, `NhaCungCap` cho nhập và `ChungTu`, `SanPham`, `LyDoXuat` cho xuất. `timKiem` lọc mã hoặc tên sản phẩm, `idDanhMuc` lọc danh mục. Nhập có thêm `maPhieu`, `loaiNhap`, `nhaCungCapId`. Xuất có `maPhieu` và `lyDoXuat`. Tồn hiện tại dùng `trangThai`, `tinhTrang` và trả thời điểm truy vấn.
- Chỉ số Dashboard hiện tại dùng chung thống kê/cảnh báo của Nhiệm vụ 07. Hai số chờ duyệt tính theo trạng thái hiện tại. Biểu đồ hoạt động theo ngày, chuyển sang nhóm tháng từ 63 ngày và điền 0 cho khoảng thiếu hoạt động.

### Nguồn số liệu

- Nhập và xuất chỉ lấy phiếu `DaDuyet` theo `NgayXuLy`. Nhập toàn chứng từ dùng `TongTien`. Khi lọc theo sản phẩm hoặc danh mục, tổng giá trị chứng từ trong báo cáo chỉ gồm `ThanhTien` của dòng phù hợp. Bảng sản phẩm luôn dùng thành tiền đã lưu. Nhập đầu kỳ tách khỏi nhà cung cấp. Xuất dùng số lượng dương ở chi tiết phiếu và số phiếu theo lý do.
- Tồn hiện tại dùng `TonKho` và công thức phân nhóm của Nhiệm vụ 07. Các dòng thiếu hoặc bất thường trả số tồn không xác định và được ghi log. Thống kê báo cáo tồn đếm theo toàn bộ tập lọc.
- Nhập – xuất – tồn dùng sổ biến động. Mốc đầu ưu tiên tồn sau của bản ghi trước kỳ, kế đến là tồn trước của biến động đầu tiên khả tín. Sản phẩm chưa tạo đầu kỳ chỉ có thể bắt đầu từ 0 nếu dữ liệu phù hợp. Sản phẩm chưa từng có lịch sử, có dòng tồn và tồn hiện tại bằng 0 có thể xác định tồn đầu/cuối bằng 0. Kết quả tính theo tồn đầu + nhập − xuất và đối chiếu với mốc thực tế; bản ghi theo thứ tự thời điểm rồi ID. Số liệu thiếu căn cứ hoặc đứt chuỗi để trống dưới dạng `null` trong API, ghi log và hiện **Không xác định** trên giao diện và Excel. Trường tồn đầu đã có mốc đáng tin vẫn được giữ khi phần trong kỳ thiếu nhất quán. Tồn hiện tại được dùng để kiểm tra độ tin cậy ở cuối sổ, không thay thế tồn cuối lịch sử.
- Tên hiển thị của sản phẩm, danh mục, đơn vị, nhà cung cấp và người dùng lấy từ quan hệ hiện tại. Các truy vấn sử dụng giao dịch đọc Serializable để thống nhất dữ liệu, không lấy khóa ứng dụng của luồng nhập/xuất. Báo cáo kỳ đọc mốc và luồng biến động cho sản phẩm của trang hoặc tập xuất. Index lịch sử hiện có là `(SanPhamId, ThoiGian)`. Chưa thêm index trạng thái/thời điểm duyệt khi chưa có kế hoạch thực thi và số đo trên dữ liệu đại diện.

### Tệp Excel

Bốn API `/excel` trả workbook XLSX với MIME `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` và tên tải xuống theo kỳ/thời điểm. Báo cáo nhập có `TongHop`, `ChungTu`, `SanPham`, `NhaCungCap`. Báo cáo xuất có `TongHop`, `ChungTu`, `SanPham`, `LyDoXuat`. Hai báo cáo còn lại có `TongHop` và `TonKho` hoặc `NhapXuatTon`.

Excel xuất toàn bộ kết quả phù hợp, tối đa **10.000 dòng mỗi bảng** nhằm giới hạn dữ liệu truy vấn và bộ nhớ cho workbook. Khi vượt giới hạn, API trả 400 `EXCEL_ROW_LIMIT`; thu hẹp bộ lọc trước khi thử lại. Workbook dùng `ZipArchive` và XML từ .NET, không cần package ngoài. Các mã và văn bản dùng ô chuỗi, số lượng và tiền dùng ô số. File ghi thời điểm tạo và phạm vi lọc. Dữ liệu có thể thay đổi giữa lúc xem và xuất.

### Kiểm tra thủ công

1. Trên database thử nghiệm, đăng nhập bằng ba vai trò và thử mở Dashboard. Với NhanVienKho, thử mở trực tiếp route báo cáo và gọi API báo cáo/Excel. Với JWT tạm, thử truy cập trước khi đổi mật khẩu.
2. Tạo phiếu chờ duyệt rồi duyệt trên database thử nghiệm. So sánh số chờ duyệt, số phiếu trong kỳ, tồn hiện tại và sổ biến động với màn hình chứng từ. Kiểm tra hai kỳ liền nhau ở ranh giới 00:00 Việt Nam.
3. Thử bộ lọc mã sản phẩm trên phiếu nhập có nhiều dòng, chuyển bảng sang nhóm nhà cung cấp và đối chiếu tiền với các dòng khớp. Xuất Excel ở trang thứ hai để xác nhận có đủ hàng theo bộ lọc.
4. Đối chiếu tồn đầu, nhập, xuất, tồn cuối từng sản phẩm. Kiểm tra một kỳ rỗng và sản phẩm có dữ liệu tồn không xác định. Mở bốn workbook và kiểm tra sheet, ô số, mã sản phẩm dạng chữ và ngày giờ UTC+7.