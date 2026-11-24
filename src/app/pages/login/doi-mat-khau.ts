import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Auth } from '../../core/services/auth';

@Component({
  selector: 'app-doi-mat-khau',
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <div class="d-flex justify-content-center align-items-center vh-100 bg-secondary bg-opacity-10">
      <section class="card shadow border-0 p-4" style="width: 400px; border-radius: 12px;">
        <h3 class="text-center fw-bold mb-3">Đổi mật khẩu</h3>
        @if (!tuNguyen) { <p class="text-secondary">Bạn cần đổi mật khẩu tạm thời để vào hệ thống.</p> }
        <form [formGroup]="form" (ngSubmit)="Gui()">
          <div class="mb-3">
            <label class="form-label fw-semibold" for="mat-khau-hien-tai">Mật khẩu hiện tại</label>
            <input id="mat-khau-hien-tai" type="password" autocomplete="current-password"
              class="form-control" formControlName="matKhauHienTai">
          </div>
          <div class="mb-3">
            <label class="form-label fw-semibold" for="mat-khau-moi">Mật khẩu mới</label>
            <input id="mat-khau-moi" type="password" autocomplete="new-password"
              class="form-control" formControlName="matKhauMoi" aria-describedby="quy-tac-mat-khau">
            <small id="quy-tac-mat-khau" class="text-secondary">
              Từ 8 đến 128 ký tự, có chữ hoa, chữ thường và chữ số.
            </small>
          </div>
          <div class="mb-3">
            <label class="form-label fw-semibold" for="xac-nhan-mat-khau">Nhập lại mật khẩu mới</label>
            <input id="xac-nhan-mat-khau" type="password" autocomplete="new-password"
              class="form-control" formControlName="xacNhanMatKhau">
          </div>
          @if (thongBaoLoi()) {
            <p class="alert alert-danger" role="alert">{{ thongBaoLoi() }}</p>
          }
          <button type="submit" class="btn btn-primary fw-bold w-100" [disabled]="form.invalid || dangGui()">
            {{ dangGui() ? 'Đang lưu…' : 'Đổi mật khẩu' }}
          </button>
          @if (tuNguyen) {
            <a class="btn btn-link w-100 mt-2" routerLink="/admin/ho-so">Quay lại hồ sơ</a>
          } @else {
            <button type="button" class="btn btn-link w-100 mt-2" (click)="DangXuat()">Đăng xuất</button>
          }
        </form>
      </section>
    </div>
  `,
})
export class DoiMatKhauComponent {
  private readonly _auth = inject(Auth);
  private readonly _router = inject(Router);
  readonly tuNguyen = inject(ActivatedRoute).snapshot.data['tuNguyen'] === true;
  readonly dangGui = signal(false);
  readonly thongBaoLoi = signal('');
  readonly form = inject(FormBuilder).nonNullable.group({
    matKhauHienTai: ['', [Validators.required, Validators.maxLength(128)]],
    matKhauMoi: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
    xacNhanMatKhau: ['', Validators.required],
  });

  Gui(): void {
    if (this.form.invalid || this.dangGui()) {
      return;
    }

    const { matKhauHienTai, matKhauMoi, xacNhanMatKhau } = this.form.getRawValue();
    if (matKhauMoi !== xacNhanMatKhau) {
      this.thongBaoLoi.set('Mật khẩu xác nhận chưa khớp.');
      return;
    }

    this.thongBaoLoi.set('');
    this.dangGui.set(true);
    this._auth.DoiMatKhau({ matKhauHienTai, matKhauMoi })
      .pipe(finalize(() => this.dangGui.set(false)))
      .subscribe({
        next: () => void this._router.navigate([this.tuNguyen ? '/admin/ho-so' : '/admin/dashboard']),
        error: (loi: unknown) => {
          if (loi instanceof HttpErrorResponse && loi.status === 400 && typeof loi.error?.message === 'string') {
            this.thongBaoLoi.set(loi.error.message);
          } else {
            this.thongBaoLoi.set(loi instanceof HttpErrorResponse && loi.status === 0
              ? 'Không kết nối được với máy chủ.'
              : 'Không thể đổi mật khẩu. Vui lòng thử lại.');
          }
        },
      });
  }

  DangXuat(): void {
    this._auth.DangXuat();
    void this._router.navigate(['/login']);
  }
}
