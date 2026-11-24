import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Injectable, inject, PLATFORM_ID, signal } from '@angular/core';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface YeuCauDangNhap {
  tenDangNhap: string;
  matKhau: string;
}

export interface YeuCauDoiMatKhau {
  matKhauHienTai: string;
  matKhauMoi: string;
}

export interface PhanHoiDangNhap {
  id: number;
  tenDangNhap: string;
  hoTen: string;
  email: string;
  vaiTro: string;
  token: string;
  batBuocDoiMatKhau: boolean;
}

const khoaPhien = 'warehouse_session';

@Injectable({ providedIn: 'root' })
export class Auth {
  private readonly _http = inject(HttpClient);
  private readonly _trenTrinhDuyet = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly _phien = signal(this.DocPhien());
  readonly phien = this._phien.asReadonly();

  DangNhap(yeuCau: YeuCauDangNhap) {
    return this._http.post<PhanHoiDangNhap>(`${environment.apiUrl}/auth/login`, yeuCau).pipe(
      tap(phien => this.LuuPhien(phien)),
    );
  }

  DoiMatKhau(yeuCau: YeuCauDoiMatKhau) {
    return this._http.post<PhanHoiDangNhap>(`${environment.apiUrl}/auth/change-password`, yeuCau).pipe(
      tap(phien => this.LuuPhien(phien)),
    );
  }

  LayPhien(): PhanHoiDangNhap | null {
    const phien = this._phien();
    if (phien && !this.TokenConHan(phien.token)) {
      this.DangXuat();
      return null;
    }
    return phien;
  }

  CapNhatHoSo(hoSo: { id: number; hoTen: string; email: string }): void {
    const phien = this.LayPhien();
    if (phien?.id === hoSo.id) {
      this.LuuPhien({ ...phien, hoTen: hoSo.hoTen, email: hoSo.email });
    }
  }

  DanhDauDoiMatKhau(): void {
    const phien = this.LayPhien();
    if (phien && !phien.batBuocDoiMatKhau) {
      this.LuuPhien({ ...phien, batBuocDoiMatKhau: true });
    }
  }

  DangXuat(): void {
    this._phien.set(null);
    if (this._trenTrinhDuyet) {
      localStorage.removeItem(khoaPhien);
      localStorage.removeItem('jwt_token');
    }
  }

  private LuuPhien(phien: PhanHoiDangNhap): void {
    if (!this.TokenConHan(phien.token)) {
      throw new Error('Máy chủ không trả về phiên hợp lệ.');
    }

    if (this._trenTrinhDuyet) {
      localStorage.setItem(khoaPhien, JSON.stringify(phien));
      localStorage.removeItem('jwt_token');
    }
    this._phien.set(phien);
  }

  private DocPhien(): PhanHoiDangNhap | null {
    if (!this._trenTrinhDuyet) {
      return null;
    }

    try {
      const phien: PhanHoiDangNhap | null = JSON.parse(localStorage.getItem(khoaPhien) ?? 'null');
      return phien && typeof phien.batBuocDoiMatKhau === 'boolean' && this.TokenConHan(phien.token)
        ? phien
        : null;
    } catch {
      return null;
    }
  }

  // Trình duyệt chỉ dùng thời hạn để điều hướng. Backend xác thực chữ ký và quyền.
  private TokenConHan(token: string): boolean {
    try {
      const noiDung = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
      const { exp } = JSON.parse(atob(noiDung)) as { exp?: number };
      return typeof exp === 'number' && exp * 1000 > Date.now();
    } catch {
      return false;
    }
  }
}
