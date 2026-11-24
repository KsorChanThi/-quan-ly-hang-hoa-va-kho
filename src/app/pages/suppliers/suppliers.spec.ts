import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { environment } from '../../../environments/environment';
import { Auth } from '../../core/services/auth';
import { SuppliersComponent } from './suppliers';

describe('SuppliersComponent', () => {
  let fixture: ComponentFixture<SuppliersComponent>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [SuppliersComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(),
        { provide: Auth, useValue: { phien: signal({ vaiTro: 'Admin' }) } }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SuppliersComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  function LayYeuCau() {
    return http.expectOne(req => req.url === `${environment.apiUrl}/suppliers`
      && req.params.get('trang') === '1' && req.params.get('kichThuoc') === '10');
  }

  function HoanTat() {
    LayYeuCau().flush({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 10 });
    fixture.detectChanges();
  }

  it('1. Nên khởi tạo trang quản lý nhà cung cấp thành công', () => {
    HoanTat();
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề', () => {
    HoanTat();
    expect(fixture.nativeElement.querySelector('h4').textContent).toContain('Quản lý nhà cung cấp');
  });

  it('3. Nên hiển thị trạng thái đang tải khi chờ API', () => {
    expect(fixture.nativeElement.textContent).toContain('Đang tải danh sách…');
    expect(fixture.nativeElement.querySelector('button.btn-primary').disabled).toBe(true);
    HoanTat();
  });

  it('4. Nên hiển thị thông báo khi API trả về danh sách rỗng', () => {
    HoanTat();
    expect(fixture.nativeElement.textContent).toContain('Không có nhà cung cấp phù hợp.');
  });

  it('5. Nên mở hộp thoại thêm và hiển thị các trường theo model', async () => {
    HoanTat();
    const dialog: HTMLDialogElement = fixture.nativeElement.querySelector('dialog');
    dialog.showModal = vi.fn(() => { dialog.open = true; });
    fixture.nativeElement.querySelector('button.btn-primary').click();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(dialog.open).toBe(true);
    expect(dialog.querySelector('input[name="ma"]')?.hasAttribute('required')).toBe(true);
    expect(dialog.querySelector('input[name="ten"]')?.hasAttribute('required')).toBe(true);
    expect(dialog.textContent).toContain('Số điện thoại');
  });
});
