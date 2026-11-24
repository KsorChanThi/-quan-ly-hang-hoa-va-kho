import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { LoginComponent } from './login';

describe('LoginComponent', () => {
  let component: LoginComponent;
  let fixture: ComponentFixture<LoginComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [provideHttpClient(), provideRouter([])],
    })
    .compileComponents();
    
    fixture = TestBed.createComponent(LoginComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('nên khởi tạo trang Đăng nhập thành công', () => {
    expect(component).toBeTruthy();
  });

  it('nên hiển thị đủ 2 ô nhập liệu (Tài khoản và Mật khẩu)', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    // Tìm tất cả các thẻ <input> trên giao diện
    const inputs = compiled.querySelectorAll('input');
    
    // Một form đăng nhập chuẩn bét nhất phải có 2 ô input
    expect(inputs.length).toBeGreaterThanOrEqual(2); 
    
    // Nếu muốn check kỹ hơn xem có đúng ô type="password" không:
    const passwordInput = compiled.querySelector('input[type="password"]');
    expect(passwordInput).toBeTruthy();
  });

  it('nên có nút Đăng nhập trên giao diện', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    // Tìm thẻ button (nếu mày dùng thẻ a hay div thì đổi lại)
    const button = compiled.querySelector('button'); 
    
    // Ép về chữ thường hết để đỡ bị bắt bẻ viết hoa viết thường
    expect(button?.textContent?.toLowerCase()).toContain('đăng nhập');
  });

  it('nên hiển thị thông báo lỗi khi nhập sai thông tin', () => {
    // Ép trạng thái component sang có lỗi (giống lúc user bấm nút mà sai pass)
    component.errorMessage = 'Tài khoản hoặc mật khẩu không đúng!'; 
    fixture.changeDetectorRef.markForCheck();
    fixture.detectChanges();
    
    const compiled = fixture.nativeElement as HTMLElement;
    // Căn đúng cái dòng chữ mày in ra trên HTML để test
    expect(compiled.textContent).toContain('Tài khoản hoặc mật khẩu không đúng!');
  });
});
