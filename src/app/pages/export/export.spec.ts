import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { Auth } from '../../core/services/auth';
import { ExportComponent } from './export';

describe('ExportComponent', () => {
  let fixture: ComponentFixture<ExportComponent>;
  let http: HttpTestingController;
  const url = environment.apiUrl + '/exports';
  const rong = { duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 10, thongKe: [] };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ExportComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(),
        { provide: Auth, useValue: { phien: signal({ id: 1, vaiTro: 'NhanVienKho' }) } }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ExportComponent);
    fixture.detectChanges();
    http.expectOne(req => req.url === url && req.method === 'GET').flush(rong);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  function Mo() {
    const dialog: HTMLDialogElement = fixture.nativeElement.querySelector('dialog');
    dialog.showModal = vi.fn(() => { dialog.open = true; });
    dialog.close = vi.fn(() => { dialog.open = false; });
    fixture.componentInstance.Mo('them');
    http.expectOne(req => req.url === url + '/eligible-products')
      .flush([{ id: 7, ma: 'SP7', ten: 'Sản phẩm', donViTinh: 'Hộp', trangThai: 1, soLuongTonKho: 10 }]);
    return dialog;
  }

  it('1. Nên khởi tạo component thành công', () => {
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('2. Nên kết thúc tải và hiển thị danh sách rỗng', () => {
    expect(fixture.componentInstance.dangTai()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Không có phiếu xuất phù hợp.');
  });

  it('3. Nên giữ dữ liệu dòng khi đổi lý do xuất', () => {
    Mo();
    const component = fixture.componentInstance;
    component.form.chiTiet[0].sanPhamId = 7;
    component.form.chiTiet[0].soLuong = 2;
    component.DoiLyDo(1);
    http.expectOne(req => req.url === url + '/eligible-products' && req.params.get('loaiLyDoXuat') === '1').flush([]);
    expect(component.form.chiTiet[0].sanPhamId).toBe(7);
    expect(component.form.chiTiet[0].soLuong).toBe(2);
  });

  it('4. Nên gửi nội dung phiếu thật và tải lại danh sách khi thành công', () => {
    const dialog = Mo();
    const component = fixture.componentInstance;
    component.form.chiTiet[0] = { sanPhamId: 7, soLuong: 2, ghiChu: '' };
    component.Luu();
    const req = http.expectOne({ url, method: 'POST' });
    expect(req.request.body).toEqual({ loaiLyDoXuat: 0, lyDoChiTiet: '', ghiChu: '',
      chiTiet: [{ sanPhamId: 7, soLuong: 2, ghiChu: '' }] });
    req.flush({ phieu: { trangThai: 0 } });
    http.expectOne(req => req.url === url && req.method === 'GET').flush(rong);
    expect(dialog.open).toBe(false);
    expect(component.thongBao()).toContain('Đã lưu');
  });
});
