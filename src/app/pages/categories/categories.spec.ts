import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CategoriesComponent } from './categories';
import { FormsModule } from '@angular/forms'; // Bắt buộc để không lỗi ngModel
import { describe, it, expect, beforeEach } from 'vitest';

describe('CategoriesComponent', () => {
  let component: CategoriesComponent;
  let fixture: ComponentFixture<CategoriesComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CategoriesComponent, FormsModule]
    }).compileComponents();

    fixture = TestBed.createComponent(CategoriesComponent);
    component = fixture.componentInstance;
    
    // Gán giá trị mặc định để render lần đầu không bị lỗi
    component.isLoading = false;
    component.categories = [];
    component.isModalOpen = false;
    component.newCategoryName = '';
    
    fixture.detectChanges(); // Render lần đầu
  });

  it('1. Nên khởi tạo trang Quản lý danh mục thành công', () => {
    expect(component).toBeTruthy();
  });

  it('2. Nên hiển thị đúng tiêu đề "Quản lý danh mục"', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h3')?.textContent).toContain('Quản lý danh mục');
  });

  it('3. Nên hiển thị trạng thái Đang tải khi isLoading = true', async () => {
    component.isLoading = true;
    fixture.detectChanges(); // Cập nhật giao diện ngay lập tức
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Đang tải danh mục...');
    // Kiểm tra nút Thêm danh mục bị disabled khi đang loading
    const addButton = compiled.querySelector('button.btn-primary') as HTMLButtonElement;
    expect(addButton.disabled).toBeTruthy();
  });

  it('4. Nên hiển thị thông báo rỗng khi không có danh mục nào', async () => {
    component.isLoading = false;
    component.categories = [];
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Chưa có dữ liệu danh mục chờ từ Database.');
  });

  it('5. Nên hiển thị Modal Overlay khi isModalOpen = true', async () => {
    component.isModalOpen = true;
    fixture.detectChanges();
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    // Kiểm tra xem class modal-overlay có xuất hiện không
    const overlay = compiled.querySelector('.modal-overlay');
    expect(overlay).toBeTruthy();
    // Kiểm tra validation báo lỗi có hiển thị trong modal không
    expect(compiled.textContent).toContain('Tên danh mục không được để trống');
  });
});