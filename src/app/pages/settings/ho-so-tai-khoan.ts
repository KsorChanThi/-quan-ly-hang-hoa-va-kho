import { Component, DestroyRef, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { HoSoTaiKhoan, TaiKhoan, TaiKhoanService, ThongBaoLoiTaiKhoan, vaiTroTaiKhoan } from '../../core/services/tai-khoan';

@Component({
  selector: 'app-ho-so-tai-khoan',
  imports: [FormsModule, RouterLink],
  template: `
    <h4 class="fw-bold mb-3">Hồ sơ cá nhân</h4>
    @if (loi()) { <p class="alert alert-danger" role="alert">{{ loi() }}</p> }
    @if (thongBao()) { <p class="alert alert-success" role="status">{{ thongBao() }}</p> }
    @if (dangTai()) {
      <p role="status">Đang tải hồ sơ…</p>
    } @else if (taiKhoan(); as tk) {
      <section class="card card-body" style="max-width: 42rem">
        <p><strong>{{ tk.tenDangNhap }}</strong> · {{ TenVaiTro(tk.vaiTro) }}</p>
        <form ngNativeValidate (ngSubmit)="Luu()">
          <label class="form-label d-block">Họ tên
            <input class="form-control" name="hoTen" [(ngModel)]="form.hoTen" required maxlength="200">
          </label>
          <label class="form-label d-block">Email
            <input class="form-control" name="email" type="email" [(ngModel)]="form.email" required maxlength="256">
          </label>
          <label class="form-label d-block">Số điện thoại
            <input class="form-control" name="soDienThoai" type="tel" [(ngModel)]="form.soDienThoai" required maxlength="20">
          </label>
          <div class="d-flex flex-wrap gap-2 mt-3">
            <button class="btn btn-primary" type="submit" [disabled]="dangGui()">
              {{ dangGui() ? 'Đang lưu…' : 'Lưu thông tin' }}
            </button>
            <a class="btn btn-outline-secondary" routerLink="/admin/ho-so/doi-mat-khau">Đổi mật khẩu</a>
          </div>
        </form>
      </section>
    } @else {
      <button class="btn btn-outline-primary" (click)="Tai()">Thử lại</button>
    }
  `,
})
export class HoSoTaiKhoanComponent {
  private readonly _service = inject(TaiKhoanService);
  private readonly _destroy = inject(DestroyRef);
  readonly taiKhoan = signal<TaiKhoan | null>(null);
  readonly dangTai = signal(true);
  readonly dangGui = signal(false);
  readonly loi = signal('');
  readonly thongBao = signal('');
  form: HoSoTaiKhoan = { hoTen: '', email: '', soDienThoai: '' };

  constructor() {
    this.Tai();
  }

  Tai(): void {
    this.loi.set('');
    this.dangTai.set(true);
    this._service.LayHoSo().pipe(
      takeUntilDestroyed(this._destroy),
      finalize(() => this.dangTai.set(false)),
    ).subscribe({
      next: tk => this.HienThi(tk),
      error: loi => this.loi.set(ThongBaoLoiTaiKhoan(loi)),
    });
  }

  Luu(): void {
    if (this.dangGui()) return;
    const hoSo = {
      hoTen: this.form.hoTen.trim(), email: this.form.email.trim(), soDienThoai: this.form.soDienThoai.trim(),
    };
    this.loi.set('');
    this.thongBao.set('');
    if (!hoSo.hoTen || !hoSo.email || !hoSo.soDienThoai) {
      this.loi.set('Vui lòng nhập đủ thông tin hồ sơ.');
      return;
    }
    this.dangGui.set(true);
    this._service.CapNhatHoSo(hoSo).pipe(
      takeUntilDestroyed(this._destroy),
      finalize(() => this.dangGui.set(false)),
    ).subscribe({
      next: tk => { this.HienThi(tk); this.thongBao.set('Đã lưu thông tin cá nhân.'); },
      error: loi => this.loi.set(ThongBaoLoiTaiKhoan(loi)),
    });
  }

  TenVaiTro(ma: string): string {
    return vaiTroTaiKhoan.find(vaiTro => vaiTro.ma === ma)?.ten ?? ma;
  }

  private HienThi(tk: TaiKhoan): void {
    this.taiKhoan.set(tk);
    this.form = { hoTen: tk.hoTen, email: tk.email, soDienThoai: tk.soDienThoai };
  }
}
