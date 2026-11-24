import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, it, expect, beforeEach } from 'vitest';
import { of } from 'rxjs';
import { BaoCaoApi } from '../../core/services/bao-cao';
import { DanhBaApi } from '../../core/services/danh-ba';
import { ReportsComponent } from './reports';

describe('ReportsComponent', () => {
  let fixture: ComponentFixture<ReportsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ReportsComponent],
      providers: [
        provideRouter([]),
        { provide: DanhBaApi, useValue: { LayDanhSach: () => of({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 100 }) } },
        { provide: BaoCaoApi, useValue: { Lay: () => of({
          tieuDe: 'Báo cáo nhập kho', ky: null, thoiDiem: '2026-11-25T09:00:00+07:00', boLoc: [],
          trang: 1, kichThuoc: 20, thongKe: [], bang: [{ ten: 'ChungTu', tieuDe: 'Chứng từ', cot: [], duLieu: [], tongKetQua: 0 }]
        }) } }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(ReportsComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('khởi tạo trang Báo cáo & Thống kê', () => expect(fixture.componentInstance).toBeTruthy());
  it('hiển thị tiêu đề Báo cáo & Thống kê', () => {
    expect(fixture.nativeElement.querySelector('h4')?.textContent).toContain('Báo cáo & Thống kê');
  });
  it('hiển thị thông báo khi API trả báo cáo rỗng', () => {
    expect(fixture.nativeElement.textContent).toContain('Không có dữ liệu phù hợp bộ lọc.');
  });
  it('hiển thị loại báo cáo, bộ lọc khoảng tùy chọn và nút lọc', () => {
    fixture.componentInstance.loc.ky = 'tuy-chon';
    fixture.detectChanges();
    const trang = fixture.nativeElement as HTMLElement;
    expect(trang.querySelector('nav')?.getAttribute('aria-label')).toBe('Loại báo cáo');
    expect(trang.textContent).toContain('Từ ngày');
    expect(trang.textContent).toContain('Đến ngày');
    expect(trang.querySelector('button.btn-primary')?.textContent).toContain('Lọc dữ liệu');
  });
});
