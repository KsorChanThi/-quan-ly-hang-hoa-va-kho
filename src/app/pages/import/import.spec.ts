import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { Auth } from '../../core/services/auth';
import { ImportComponent } from './import';

describe('ImportComponent', () => {
  let fixture: ComponentFixture<ImportComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ImportComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(),
        { provide: Auth, useValue: { phien: signal({ id: 1, vaiTro: 'Admin' }) } }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ImportComponent);
    fixture.detectChanges();
    http.expectOne(req => req.url === `${environment.apiUrl}/suppliers`)
      .flush({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 100 });
  });

  afterEach(() => http.verify());

  function HoanTat(): void {
    http.expectOne(req => req.url === `${environment.apiUrl}/imports`)
      .flush({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 10, thongKe: [], tongDaNhap: 0 });
    fixture.detectChanges();
  }

  it('1. Nên khởi tạo trang Nhập kho thành công', () => {
    HoanTat();
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Lịch sử nhập kho"', () => {
    HoanTat();
    expect(fixture.nativeElement.querySelector('h4')?.textContent).toContain('Lịch sử nhập kho');
  });

  it('3. Nên hiển thị trạng thái Đang tải khi chờ API', () => {
    expect(fixture.nativeElement.textContent).toContain('Đang tải lịch sử nhập kho…');
    HoanTat();
  });

  it('4. Nên hiển thị thông báo rỗng khi không có phiếu', () => {
    HoanTat();
    expect(fixture.nativeElement.textContent).toContain('Không có phiếu nhập phù hợp.');
  });

  it('5. Nên hiển thị đủ các trường nhập liệu trong hộp thoại', async () => {
    HoanTat();
    const dialog: HTMLDialogElement = fixture.nativeElement.querySelector('dialog');
    dialog.showModal = vi.fn(() => { dialog.open = true; });
    fixture.nativeElement.querySelector('button.btn-success').click();
    http.expectOne(`${environment.apiUrl}/suppliers/active`).flush([]);
    http.expectOne(`${environment.apiUrl}/products/active`).flush([]);
    fixture.detectChanges();
    await fixture.whenStable();
    expect(dialog.open).toBe(true);
    expect(dialog.querySelector('select[name="loaiPhieu"]')).toBeTruthy();
    expect(dialog.querySelector('select[name="nhaCungCap"]')).toBeTruthy();
    expect(dialog.querySelector('select[aria-label="Sản phẩm dòng 1"]')).toBeTruthy();
    expect(dialog.querySelector('input[aria-label="Số lượng dòng 1"]')).toBeTruthy();
    expect(dialog.querySelector('input[aria-label="Đơn giá dòng 1"]')).toBeTruthy();
    expect(dialog.textContent).toContain('Tổng dự kiến');
  });
});
