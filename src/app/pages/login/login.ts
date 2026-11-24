import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { Auth } from '../../core/services/auth';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, CommonModule],
  templateUrl: './login.html',
})
export class LoginComponent {
  private readonly _auth = inject(Auth);
  private readonly _router = inject(Router);
  private readonly _changeDetector = inject(ChangeDetectorRef);

  readonly loginForm = inject(FormBuilder).nonNullable.group({
    username: ['', Validators.required],
    password: ['', Validators.required],
  });
  errorMessage?: string;
  isLoading = false;

  onSubmit(): void {
    if (this.loginForm.invalid || this.isLoading) {
      return;
    }

    const { username, password } = this.loginForm.getRawValue();
    this.isLoading = true;
    this.errorMessage = undefined;
    this._auth.DangNhap({ tenDangNhap: username, matKhau: password }).pipe(
      finalize(() => {
        this.isLoading = false;
        this._changeDetector.markForCheck();
      }),
    ).subscribe({
      next: phien => void this._router.navigate([phien.batBuocDoiMatKhau ? '/doi-mat-khau' : '/admin/dashboard']),
      error: (loi: unknown) => {
        if (!(loi instanceof HttpErrorResponse)) {
          this.errorMessage = 'Không thể lưu phiên đăng nhập.';
          return;
        }

        switch (loi.status) {
          case 400:
            this.errorMessage = 'Dữ liệu đăng nhập không hợp lệ.';
            break;
          case 401:
            this.errorMessage = 'Sai tên đăng nhập hoặc mật khẩu.';
            break;
          case 403:
            this.errorMessage = loi.error?.code === 'ACCOUNT_LOCKED' ? 'Tài khoản đã bị khóa.' : 'Bạn không có quyền đăng nhập.';
            break;
          case 0:
            this.errorMessage = 'Không kết nối được với máy chủ.';
            break;
          default:
            this.errorMessage = 'Đăng nhập thất bại. Vui lòng thử lại.';
        }
      },
    });
  }
}
