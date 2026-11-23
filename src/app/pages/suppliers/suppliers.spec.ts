import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SuppliersComponent } from './suppliers'; // Nhớ đổi tên component cho đúng với file .ts của mày
import { FormsModule } from '@angular/forms';
import { describe, it, expect, beforeEach } from 'vitest';

describe('SuppliersComponent', () => {
  let component: SuppliersComponent;
  let fixture: ComponentFixture<SuppliersComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SuppliersComponent, FormsModule] // Bắt buộc có FormsModule vì xài ngModel
    }).compileComponents();

    fixture = TestBed.createComponent(SuppliersComponent);
    component = fixture.componentInstance;
    
    // Khởi tạo data mặc định để không bị lỗi undefined
    component.isLoading = false;
    component.suppliers = [];
    component.newSupplier = {
      code: '',
      name: '',
      phone: '',
      email: '',
      status: 'Đang hợp tác'
    };
    
    fixture.detectChanges(); // Render lần đầu
  });

  it('1. Nên khởi tạo trang Nhà cung cấp thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Nhà cung cấp"', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h4')?.textContent).toContain('Nhà cung cấp');
  });

  it('3. Nên hiển thị trạng thái Đang tải khi isLoading = true', async () => {
    // 1. Đổi state
    component.isLoading = true;
    
    // 2. Ép Angular cập nhật DOM
    fixture.detectChanges(); 
    await fixture.whenStable();

    // 3. Kiểm tra
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Đang tải danh sách...');
  });

  it('4. Nên hiển thị thông báo rỗng khi chưa có nhà cung cấp nào', async () => {
    // 1. Đổi state
    component.isLoading = false;
    component.suppliers = [];
    
    // 2. Cập nhật DOM
    fixture.detectChanges();
    await fixture.whenStable();

    // 3. Kiểm tra
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Chưa có nhà cung cấp nào. Vui lòng thêm mới.');
  });

  it('5. Nên hiển thị đủ các trường nhập liệu trong Modal Thêm nhà cung cấp', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    
    // Kiểm tra xem các label trong modal có được render đúng không
    expect(compiled.textContent).toContain('Mã NCC');
    expect(compiled.textContent).toContain('Tên nhà cung cấp');
    expect(compiled.textContent).toContain('Số điện thoại');
    expect(compiled.textContent).toContain('Email');
    expect(compiled.textContent).toContain('Trạng thái');
  });
});