import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, it, expect, beforeEach } from 'vitest';
import { of, Subject } from 'rxjs';
import { DashboardApi, TongQuanDashboard } from '../../core/services/dashboard';
import { DashboardComponent } from './dashboard';

describe('DashboardComponent', () => {
  let fixture: ComponentFixture<DashboardComponent>;
  let tongQuan: Subject<TongQuanDashboard>;

  beforeEach(async () => {
    tongQuan = new Subject<TongQuanDashboard>();
    await TestBed.configureTestingModule({
      imports: [DashboardComponent],
      providers: [provideRouter([]), { provide: DashboardApi, useValue: {
        LayTongQuan: () => tongQuan,
        LayGanDay: () => of({ duLieu: [], tongKetQua: 0, trang: 1, kichThuoc: 10 }),
        LayHoatDong: () => of({
          ky: { tuNgay: '2026-11-01', denNgay: '2026-11-30' }, theoThang: false,
          soPhieuNhap: 0, soPhieuXuat: 0, giaTriNhap: 0, giaTriNhapNcc: 0, giaTriNhapDauKy: 0, bieuDo: []
        })
      }}]
    }).compileComponents();
    fixture = TestBed.createComponent(DashboardComponent);
    fixture.detectChanges();
  });

  function TraThongKe(): void {
    tongQuan.next({
      tonKho: { tongSanPham: 150, dangKinhDoanh: 150, tonThap: 12, hetHang: 2, duHang: 136,
        tongCanhBao: 14, tongBatThuong: 0, batThuongDangKinhDoanh: 0 },
      nhapChoDuyet: 4, xuatChoDuyet: 5, canhBao: []
    });
    tongQuan.complete();
    fixture.detectChanges();
  }

  it('khởi tạo trang Tổng quan', () => expect(fixture.componentInstance).toBeTruthy());
  it('hiển thị tiêu đề Tổng quan hệ thống', () => {
    expect(fixture.nativeElement.querySelector('h4')?.textContent).toContain('Tổng quan hệ thống');
  });
  it('hiển thị trạng thái chờ khi yêu cầu tổng quan chưa trả về', () => {
    expect(fixture.nativeElement.querySelector('section [role="status"]')?.textContent).toContain('Đang tải dữ liệu...');
    expect(fixture.nativeElement.querySelector('.bg-primary h3')).toBeNull();
  });
  it('hiển thị đúng tổng sản phẩm và số sản phẩm tồn thấp từ API', () => {
    TraThongKe();
    expect(fixture.nativeElement.querySelector('.bg-primary h3')?.textContent).toContain('150');
    expect(fixture.nativeElement.querySelector('.bg-warning h3')?.textContent).toContain('12');
  });
  it('hiển thị thông báo rỗng sau khi API trả danh sách hoạt động rỗng', () => {
    TraThongKe();
    expect(fixture.nativeElement.textContent).toContain('Chưa có hoạt động nào.');
  });
});
