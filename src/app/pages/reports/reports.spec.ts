import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ReportsComponent } from './reports'; // Nhớ đổi tên component cho khớp với file .ts của mày
import { FormsModule } from '@angular/forms';
import { describe, it, expect, beforeEach } from 'vitest';

describe('ReportsComponent', () => {
  let component: ReportsComponent;
  let fixture: ComponentFixture<ReportsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ReportsComponent, FormsModule]
    }).compileComponents();

    fixture = TestBed.createComponent(ReportsComponent);
    component = fixture.componentInstance;
    
    // Khởi tạo data mặc định để tránh lỗi undefined khi render
    component.isLoading = false;
    component.reportData = [];
    
    fixture.detectChanges(); // Render giao diện lần đầu
  });

  it('1. Nên khởi tạo trang Báo cáo & Thống kê thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Báo cáo & Thống kê"', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h4')?.textContent).toContain('Báo cáo & Thống kê');
  });

  it('3. Nên hiển thị thông báo rỗng khi chưa có dữ liệu báo cáo', async () => {
    // 1. Gán state trống
    component.isLoading = false;
    component.reportData = [];
    
    // 2. Cập nhật DOM
    fixture.detectChanges();
    await fixture.whenStable();

    // 3. Kiểm tra hiển thị
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Vui lòng chọn bộ lọc và bấm "Lọc dữ liệu" để xem kết quả.');
  });

  it('4. Nên hiển thị đủ các trường bộ lọc và nút Lọc dữ liệu', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    
    // Kiểm tra các label bộ lọc có tồn tại
    expect(compiled.textContent).toContain('Loại báo cáo');
    expect(compiled.textContent).toContain('Từ ngày');
    expect(compiled.textContent).toContain('Đến ngày');
    
    // Kiểm tra nút button
    const filterBtn = compiled.querySelector('button.btn-primary');
    expect(filterBtn?.textContent).toContain('Lọc dữ liệu');
  });
});