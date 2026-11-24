import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../environments/environment';
import { DanhBaApi } from '../core/services/danh-ba';
import { SanPhamApi, TrangSanPham } from '../core/services/san-pham';

describe('Hợp đồng HTTP của sản phẩm và danh mục', () => {
  const baseUrl = environment.apiUrl;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('khởi tạo các Service đã thay thế ApiService', () => {
    expect(TestBed.inject(SanPhamApi)).toBeTruthy();
    expect(TestBed.inject(DanhBaApi)).toBeTruthy();
  });

  it('GET danh sách sản phẩm với phân trang và nhận đúng dữ liệu trả về', () => {
    const phanHoi: TrangSanPham = { duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 20, thongKe: [] };
    TestBed.inject(SanPhamApi).LayDanhSach({
      timKiem: 'SP01', idDanhMuc: null, idDonViTinh: null, trangThai: null, trang: 1, kichThuoc: 20
    }).subscribe(data => expect(data).toEqual(phanHoi));

    const req = TestBed.inject(HttpTestingController).expectOne(
      `${baseUrl}/products?trang=1&kichThuoc=20&timKiem=SP01`);
    expect(req.request.method).toBe('GET');
    req.flush(phanHoi);
  });

  it('POST tạo danh mục với đúng mã và tên', () => {
    const yeuCau = { ma: 'NUOC', ten: 'Đồ uống giải khát' };
    const phanHoi = { id: 10, ...yeuCau, trangThai: true, ngayTao: '2026-11-25T02:00:00Z', ngayCapNhat: null };
    TestBed.inject(DanhBaApi).Tao('categories', yeuCau).subscribe(data => expect(data).toEqual(phanHoi));

    const req = TestBed.inject(HttpTestingController).expectOne(`${baseUrl}/categories`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(yeuCau);
    req.flush(phanHoi);
  });
});
