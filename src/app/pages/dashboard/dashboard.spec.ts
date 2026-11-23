import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DashboardComponent } from './dashboard';
import { describe, it, expect, beforeEach } from 'vitest';

describe('DashboardComponent', () => {
  let component: DashboardComponent;
  let fixture: ComponentFixture<DashboardComponent>;

  beforeEach(async () => {
    // Khai báo module test cho Dashboard
    await TestBed.configureTestingModule({
      imports: [DashboardComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(DashboardComponent);
    component = fixture.componentInstance;
    
    // Khởi tạo giá trị mặc định tránh lỗi undefined lúc test
    component.isLoading = false;
    component.stats = { totalProducts: 0, lowStock: 0 };
    component.recentActivities = [];
    
    fixture.detectChanges(); // Render lần đầu
  });

  it('1. Nên khởi tạo trang Tổng quan thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Tổng quan hệ thống"', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h4')?.textContent).toContain('Tổng quan hệ thống');
  });

  it('3. Nên hiển thị trạng thái Đang tải khi isLoading = true', async () => {
    // 1. Đổi giá trị biến
    component.isLoading = true;
    
    // 2. ÉP ANGULAR CẬP NHẬT LẠI GIAO DIỆN (Nếu thiếu dòng này sẽ dính lỗi NG0100)
    fixture.detectChanges(); 

    // 3. Mới bắt đầu kiểm tra
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.bg-primary h3')?.textContent).toContain('...');
    expect(compiled.textContent).toContain('Đang tải dữ liệu...');
  });

  it('4. Nên render đúng các con số thống kê (Tổng sản phẩm, Sắp hết hàng)', async () => {
    // 1. Đổi giá trị biến
    component.isLoading = false;
    component.stats = { totalProducts: 150, lowStock: 12 };
    
    // 2. ÉP ANGULAR CẬP NHẬT LẠI GIAO DIỆN
    fixture.detectChanges(); 

    // 3. Mới bắt đầu kiểm tra
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.bg-primary h3')?.textContent).toContain('150');
    expect(compiled.querySelector('.bg-warning h3')?.textContent).toContain('12');
  });

  it('5. Nên hiển thị thông báo rỗng khi không có hoạt động gần đây', async () => {
    component.isLoading = false;
    component.recentActivities = [];
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Chưa có hoạt động nào.');
  });
});