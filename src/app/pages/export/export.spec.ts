import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ExportComponent } from './export';
import { FormsModule } from '@angular/forms';
import { describe, it, expect, beforeEach, vi } from 'vitest';

describe('ExportComponent', () => {
  let component: ExportComponent;
  let fixture: ComponentFixture<ExportComponent>;

  beforeEach(async () => {
    // Cấu hình module test cho Standalone Component
    await TestBed.configureTestingModule({
      imports: [ExportComponent, FormsModule] // Bắt buộc import FormsModule để không lỗi ngModel
    }).compileComponents();

    fixture = TestBed.createComponent(ExportComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('1. Nên khởi tạo component thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên có state mặc định: không loading và danh sách rỗng', () => {
    expect(component.isLoading).toBe(false);
    expect(component.exportList.length).toBe(0);
    expect(component.newExport.status).toBe('Hoàn thành');
  });

  it('3. Nên binding dữ liệu form chính xác vào biến newExport', async () => {
    // Giả lập nhập liệu vào input thông qua component instance
    component.newExport.code = 'PX-TEST-01';
    component.newExport.totalQuantity = 100;
    fixture.detectChanges();

    expect(component.newExport.code).toBe('PX-TEST-01');
    expect(component.newExport.totalQuantity).toBe(100);
  });

  it('4. Nên gọi console.log và alert khi chạy hàm saveExport()', () => {
    // Bắt (spy) các hàm mặc định của trình duyệt để xem nó có được gọi không
    const consoleSpy = vi.spyOn(console, 'log');
    const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});

    // Giả lập data
    component.newExport.reason = 'Xuất test hệ thống';
    
    // Gọi hàm
    component.saveExport();

    // Kiểm tra kết quả
    expect(consoleSpy).toHaveBeenCalledWith('Phiếu xuất kho:', component.newExport);
    expect(alertSpy).toHaveBeenCalledWith('Tạo phiếu xuất thành công!');
    
    // Dọn dẹp mock
    vi.restoreAllMocks();
  });
});