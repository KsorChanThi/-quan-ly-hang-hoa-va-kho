import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { Auth } from '../../core/services/auth';
import { ProductsComponent } from './products';

describe('ProductsComponent', () => {
  let fixture: ComponentFixture<ProductsComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ProductsComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(),
        { provide: Auth, useValue: { phien: signal({ vaiTro: 'Admin' }) } }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ProductsComponent);
    fixture.detectChanges();
    for (const path of ['categories', 'units']) {
      http.expectOne(req => req.url === `${environment.apiUrl}/${path}`)
        .flush({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 100 });
    }
  });

  afterEach(() => http.verify());

  function HoanTat(tonKhoThap = false): void {
    const duLieu = tonKhoThap ? [{
      id: 1, ma: 'SP01', ten: 'Sản phẩm thử', tenDanhMuc: 'Thực phẩm',
      tenDonViTinh: 'Hộp', giaBan: 20000, soLuongTonKho: 0, tonKhoToiThieu: 2, trangThai: 1,
    }] : [];
    http.expectOne(req => req.url === `${environment.apiUrl}/products`)
      .flush({ duLieu, tongKetQua: duLieu.length, trang: 1, kichThuoc: 10, thongKe: [] });
    fixture.detectChanges();
  }

  it('nên khởi tạo component thành công', () => {
    HoanTat();
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('nên hiển thị đúng tiêu đề trang', () => {
    HoanTat();
    expect(fixture.nativeElement.textContent).toContain('Quản lý sản phẩm');
  });

  it('nên có nút Thêm sản phẩm', () => {
    HoanTat();
    const addButton = fixture.nativeElement.querySelector('.btn-primary');
    expect(addButton?.textContent).toContain('+ Thêm sản phẩm');
    expect(addButton.disabled).toBe(false);
  });

  it('nên hiển thị cảnh báo tồn kho thấp', () => {
    HoanTat(true);
    expect(fixture.nativeElement.querySelector('.badge').textContent).toContain('Tồn kho thấp');
  });

  it('nên hiển thị trạng thái loading khi chưa có dữ liệu', () => {
    expect(fixture.nativeElement.textContent).toContain('Đang tải sản phẩm…');
    HoanTat();
  });
});
