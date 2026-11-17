import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ProductsComponent } from './products';

describe('ProductsComponent', () => {
  let component: ProductsComponent;
  let fixture: ComponentFixture<ProductsComponent>;

  // Khởi tạo môi trường test trước mỗi case
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductsComponent] // Component dạng standalone
    })
    .compileComponents();
    
    fixture = TestBed.createComponent(ProductsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges(); // Kích hoạt render HTML
  });

  it('nên khởi tạo component thành công', () => {
    expect(component).toBeTruthy();
  });

  it('nên hiển thị đúng tiêu đề trang', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    // Tìm thẻ chứa chữ "Quản lý sản phẩm"
    expect(compiled.textContent).toContain('Quản lý sản phẩm');
  });

  it('nên có nút Thêm sản phẩm', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    const addButton = compiled.querySelector('.btn-primary'); // Giả sử class nút là btn-primary
    expect(addButton?.textContent).toContain('+ Thêm sản phẩm');
  });

  it('nên hiển thị cảnh báo tồn kho thấp', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Tồn kho thấp: Vui lòng kiểm tra các mặt hàng sắp hết.');
  });

  it('nên hiển thị trạng thái loading khi chưa có dữ liệu', () => {
    // Ép biến isLoading thành true (như lúc đang chờ gọi API)
    component.isLoading = true; 
    fixture.detectChanges(); // Cập nhật lại giao diện
    
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Đang kết nối cơ sở dữ liệu...');
  });
});
