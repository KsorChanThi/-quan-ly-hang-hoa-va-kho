# Code Coverage Backend — Nhiệm vụ 09.1

Ba báo cáo dùng cùng cấu hình mặc định của Coverlet, gồm migration và mã sinh tự động. Combined là lượt chạy riêng để hợp nhất coverage. Phân nhóm theo tệp source. Thành phần dùng chung xếp vào DungChung.

| Bộ chạy | Module | Dòng đạt/tổng | Line | Nhánh đạt/tổng | Branch |
| --- | --- | ---: | ---: | ---: | ---: |
| Unit | **Tổng** | 480/9720 | 4.94% | 272/1575 | 17.27% |
| Unit | BaoCao | 193/533 | 36.21% | 93/456 | 20.39% |
| Unit | BaoMat | 72/249 | 28.92% | 21/69 | 30.43% |
| Unit | DanhMuc | 14/38 | 36.84% | 3/8 | 37.50% |
| Unit | Dashboard | 2/47 | 4.26% | 0/10 | 0.00% |
| Unit | DonViTinh | 0/34 | 0.00% | 0/4 | 0.00% |
| Unit | DungChung | 25/313 | 7.99% | 19/72 | 26.39% |
| Unit | Migration | 0/6954 | 0.00% | 0/0 | — |
| Unit | NhaCungCap | 20/61 | 32.79% | 23/32 | 71.88% |
| Unit | NhapKho | 31/320 | 9.69% | 24/168 | 14.29% |
| Unit | SanPham | 27/381 | 7.09% | 49/188 | 26.06% |
| Unit | TaiKhoan | 64/332 | 19.28% | 10/142 | 7.04% |
| Unit | TonKho | 9/171 | 5.26% | 11/148 | 7.43% |
| Unit | XuatKho | 23/287 | 8.01% | 19/148 | 12.84% |
| Integration | **Tổng** | 8448/9720 | 86.91% | 976/1575 | 61.97% |
| Integration | BaoCao | 493/533 | 92.50% | 272/456 | 59.65% |
| Integration | BaoMat | 212/249 | 85.14% | 42/69 | 60.87% |
| Integration | DanhMuc | 37/38 | 97.37% | 4/8 | 50.00% |
| Integration | Dashboard | 47/47 | 100.00% | 6/10 | 60.00% |
| Integration | DonViTinh | 34/34 | 100.00% | 4/4 | 100.00% |
| Integration | DungChung | 303/313 | 96.81% | 54/72 | 75.00% |
| Integration | Migration | 6014/6954 | 86.48% | 0/0 | — |
| Integration | NhaCungCap | 60/61 | 98.36% | 17/32 | 53.13% |
| Integration | NhapKho | 282/320 | 88.13% | 111/168 | 66.07% |
| Integration | SanPham | 305/381 | 80.05% | 121/188 | 64.36% |
| Integration | TaiKhoan | 264/332 | 79.52% | 74/142 | 52.11% |
| Integration | TonKho | 153/171 | 89.47% | 90/148 | 60.81% |
| Integration | XuatKho | 244/287 | 85.02% | 90/148 | 60.81% |
| Combined | **Tổng** | 8470/9720 | 87.14% | 1080/1575 | 68.57% |
| Combined | BaoCao | 498/533 | 93.43% | 287/456 | 62.94% |
| Combined | BaoMat | 218/249 | 87.55% | 51/69 | 73.91% |
| Combined | DanhMuc | 38/38 | 100.00% | 7/8 | 87.50% |
| Combined | Dashboard | 47/47 | 100.00% | 6/10 | 60.00% |
| Combined | DonViTinh | 34/34 | 100.00% | 4/4 | 100.00% |
| Combined | DungChung | 305/313 | 97.44% | 61/72 | 84.72% |
| Combined | Migration | 6014/6954 | 86.48% | 0/0 | — |
| Combined | NhaCungCap | 61/61 | 100.00% | 28/32 | 87.50% |
| Combined | NhapKho | 283/320 | 88.44% | 124/168 | 73.81% |
| Combined | SanPham | 307/381 | 80.58% | 146/188 | 77.66% |
| Combined | TaiKhoan | 266/332 | 80.12% | 76/142 | 53.52% |
| Combined | TonKho | 154/171 | 90.06% | 98/148 | 66.22% |
| Combined | XuatKho | 245/287 | 85.37% | 101/148 | 68.24% |

Unit giữ nguyên 480/9.720 dòng và 272/1.575 nhánh so với 09.0. Coverlet ghi 0,0493 và 0,1726 trong XML; bảng tính từ số nguyên và làm tròn thành 4,94% và 17,27%.
