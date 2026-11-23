import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ImportComponent } from './import'; // Đổi lại tên component cho khớp với file của mày
import { FormsModule } from '@angular/forms';
import { describe, it, expect, beforeEach } from 'vitest';

describe('ImportComponent', () => {
  let component: ImportComponent;
  let fixture: ComponentFixture<ImportComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ImportComponent, FormsModule]
    }).compileComponents();

    fixture = TestBed.createComponent(ImportComponent);
    component = fixture.componentInstance;
    
    // Gán giá trị mặc định để tránh lỗi undefined khi render lần đầu
    component.isLoading = false;
    component.importList = [];
    component.newImport = {
      code: '',
      date: '',
      status: 'Chờ duyệt',
      supplierId: '',
      total: 0
    };
    
    fixture.detectChanges(); 
  });

  it('1. Nên khởi tạo trang Nhập kho thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Lịch sử nhập kho"', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h4')?.textContent).toContain('Lịch sử nhập kho');
  });

  it('3. Nên hiển thị trạng thái Đang tải khi isLoading = true', async () => {
    component.isLoading = true;
    
    fixture.detectChanges(); // Ép Angular cập nhật DOM
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Đang tải lịch sử nhập kho...');
  });

  it('4. Nên hiển thị thông báo rỗng khi importList trống', async () => {
    component.isLoading = false;
    component.importList = [];
    
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Chưa có phiếu nhập kho nào.');
  });

  it('5. Nên hiển thị đủ các trường nhập liệu trong Modal', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    
    expect(compiled.textContent).toContain('Mã phiếu');
    expect(compiled.textContent).toContain('Ngày nhập');
    expect(compiled.textContent).toContain('Trạng thái');
    expect(compiled.textContent).toContain('Nhà cung cấp');
    expect(compiled.textContent).toContain('Tổng tiền (VNĐ)');
  });
});