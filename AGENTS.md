# QUY ĐỊNH PHÁT TRIỂN DỰ ÁN

## 1. Mục tiêu

Hoàn thiện hệ thống quản lý kho và danh mục sản phẩm cho siêu thị bằng Angular, ASP.NET Core Web API, Entity Framework Core và SQL Server.

Ưu tiên phát triển từng chức năng hoàn chỉnh từ Frontend đến Backend, đảm bảo có thể chạy và thao tác thực tế.

## 2. Nguyên tắc chỉnh sửa source code

- Đọc và phân tích source code hiện tại trước khi chỉnh sửa.
- Không tự ý thay đổi công nghệ, kiến trúc hoặc thiết kế cơ sở dữ liệu.
- Sử dụng 11 Model nghiệp vụ mới làm căn cứ phát triển.
- Không sử dụng lại các Model và DTO cũ nếu đã có thành phần thay thế.
- Không chỉnh sửa những chức năng ngoài phạm vi nhiệm vụ nếu không cần thiết.
- Tái sử dụng code hiện tại nếu phù hợp.
- Không xóa dữ liệu hoặc reset database.
- Mọi thay đổi Model phải có lý do và Migration tương ứng.

## 3. Quy ước đặt tên

- Sử dụng tiếng Việt không dấu cho tên Model, DTO, phương thức và biến nghiệp vụ.
- Tên class, interface và phương thức sử dụng PascalCase.
- Tên biến cục bộ và tham số sử dụng camelCase.
- Tên trường private sử dụng tiền tố `_`.
- Phương thức bất đồng bộ sử dụng hậu tố Async.
- Giữ các tên kỹ thuật thông dụng như Controller, Service, Interface, JWT và HttpClient.
- Giữ đường dẫn API hiện tại nếu phù hợp.
- DTO TypeScript phải tương thích với JSON do Backend cung cấp.

## 4. Quy định comment

- Comment bằng tiếng Việt.
- Giải thích mục đích của class, phương thức và các bước nghiệp vụ quan trọng.
- Giải thích các đoạn code phức tạp, kiểm tra điều kiện, xử lý ngoại lệ và kiểm soát đồng thời.
- Không comment máy móc những câu lệnh hiển nhiên.
- Trong Program.cs, phân nhóm và comment rõ các cấu hình Swagger, JWT, Database, Dependency Injection, CORS, Seeding và Middleware.

## 5. Kiến trúc Backend

- Controller tiếp nhận request, kiểm tra quyền và chuyển kết quả nghiệp vụ thành HTTP Response.
- Service xử lý nghiệp vụ.
- Interface định nghĩa hợp đồng dịch vụ.
- DTO định nghĩa dữ liệu đầu vào, đầu ra và kết quả nghiệp vụ.
- Model biểu diễn thực thể dữ liệu.
- WarehouseDb quản lý truy vấn và lưu trữ dữ liệu.
- Sử dụng Constructor Dependency Injection.
- Không đưa logic nghiệp vụ phức tạp vào Controller.
- Không bổ sung Repository Pattern, CQRS, MediatR hoặc AutoMapper khi chưa được yêu cầu.
- Sử dụng async/await cho các thao tác cơ sở dữ liệu bất đồng bộ.

## 6. Kiến trúc Frontend

- Giữ phong cách giao diện hiện tại.
- Component xử lý giao diện và tương tác người dùng.
- Angular Service chịu trách nhiệm gọi API.
- Sử dụng TypeScript interface hoặc kiểu dữ liệu rõ ràng thay cho any khi có thể.
- Sử dụng environment để cấu hình API URL.
- Không ghi cứng URL API trong từng Component.
- Sử dụng AuthInterceptor để gắn JWT vào request gửi đến Backend.
- Sử dụng AuthGuard và cơ chế phân quyền route.
- Xử lý trạng thái loading, thành công, thất bại và dữ liệu rỗng.
- Không sử dụng dữ liệu giả để che giấu lỗi kết nối API.
- Đảm bảo tương thích với cấu hình SSR hiện tại.

## 7. Quy định nghiệp vụ và bảo mật

- Không cho phép đăng ký tài khoản công khai.
- Admin cấp và quản lý tài khoản nhân viên.
- Mật khẩu phải được băm trước khi lưu.
- Không trả MatKhauHash về Frontend.
- Kiểm tra quyền truy cập tại Backend.
- Không tin tưởng vai trò, người lập phiếu hoặc trạng thái do Frontend tự gửi.
- Phiếu nhập và phiếu xuất mới có trạng thái Chờ duyệt.
- Chỉ cập nhật tồn kho khi duyệt phiếu thành công.
- Không cho phép tồn kho âm.
- Không cho phép duyệt cùng một phiếu nhiều lần.
- Thao tác cập nhật phiếu, tồn kho và lịch sử biến động phải đảm bảo tính nguyên tử.
- Không xóa cứng tài khoản và dữ liệu đã phát sinh lịch sử nghiệp vụ.
- Không ghi mật khẩu, JWT secret hoặc thông tin nhạy cảm vào source code.

## 8. Khả năng kiểm thử

Giai đoạn hiện tại ưu tiên tích hợp chức năng, chưa yêu cầu viết Unit Test mới.

Tuy nhiên, code phải được thiết kế để có thể kiểm thử sau này:

- Tách Service và Controller.
- Sử dụng Interface và Dependency Injection.
- Trả kết quả nghiệp vụ rõ ràng.
- Không phụ thuộc trực tiếp vào HTTP Context trong Service.
- Hạn chế phương thức quá dài và logic lồng nhau.
- Không xóa hoặc vô hiệu hóa test cũ chỉ để che giấu lỗi.

## 9. Yêu cầu sau mỗi nhiệm vụ

- Kiểm tra sự tương thích giữa API và Frontend.
- Chạy build Backend và Frontend.
- Kiểm tra Migration nếu có thay đổi Model.
- Liệt kê các file đã tạo, sửa hoặc xóa.
- Mô tả những chức năng đã hoàn thành.
- Cung cấp hướng dẫn chạy và kiểm thử thủ công.
- Báo cáo trung thực các lỗi còn tồn tại hoặc các phần chưa thể kiểm tra.
- Không tuyên bố chức năng hoạt động thành công nếu chưa thực hiện kiểm tra tương ứng.
