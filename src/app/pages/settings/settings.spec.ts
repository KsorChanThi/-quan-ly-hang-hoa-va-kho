import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SettingsComponent } from './settings'; // Đổi lại tên cho khớp file .ts của mày
import { describe, it, expect, beforeEach } from 'vitest';

describe('SettingsComponent', () => {
  let component: SettingsComponent;
  let fixture: ComponentFixture<SettingsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SettingsComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(SettingsComponent);
    component = fixture.componentInstance;
    
    // KHÔNG gọi fixture.detectChanges() ở đây nữa để tránh xung đột vòng đời Angular
  });

  it('1. Nên khởi tạo trang Cài đặt hệ thống thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Cài đặt hệ thống"', () => {
    fixture.detectChanges(); // Render lần đầu cho test này
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h4')?.textContent).toContain('Cài đặt hệ thống');
  });

  it('3. Nên hiển thị trạng thái Đang tải khi isLoading = true', async () => {
    // 1. Gán giá trị TRƯỚC KHI render
    component.isLoading = true;
    
    // 2. Mới bắt đầu ép Angular render
    fixture.detectChanges(); 
    await fixture.whenStable();

    // 3. Kiểm tra
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Đang tải cấu hình...');
  });

  it('4. Nên hiển thị form và gán đúng dữ liệu storeInfo vào các ô input', async () => {
    // 1. Gán giá trị TRƯỚC KHI render
    component.isLoading = false;
    component.storeInfo = {
      name: 'Siêu thị Mini',
      address: '123 Đường ABC',
      phone: '0987654321'
    };
    
    // 2. Mới bắt đầu ép Angular render
    fixture.detectChanges();
    await fixture.whenStable();

    // 3. Kiểm tra
    const compiled = fixture.nativeElement as HTMLElement;
    const inputs = compiled.querySelectorAll('input');
    
    expect(compiled.textContent).toContain('Thông tin cửa hàng');
    expect(inputs[0].value).toBe('Siêu thị Mini'); // Input Tên
    expect(inputs[1].value).toBe('123 Đường ABC'); // Input Địa chỉ
    expect(inputs[2].value).toBe('0987654321');    // Input SĐT
    expect(compiled.querySelector('button.btn-primary')?.textContent).toContain('Lưu thay đổi');
  });
});