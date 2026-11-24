import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Auth } from './auth';

export const vaiTroTaiKhoan = [
  { id: 0, ma: 'NhanVienKho', ten: 'Nhân viên kho' },
  { id: 1, ma: 'ThuKho', ten: 'Thủ kho' },
  { id: 2, ma: 'Admin', ten: 'Quản trị viên' },
] as const;

export interface HoSoTaiKhoan {
  hoTen: string;
  email: string;
  soDienThoai: string;
}

export interface TaiKhoan extends HoSoTaiKhoan {
  id: number;
  tenDangNhap: string;
  vaiTro: typeof vaiTroTaiKhoan[number]['ma'];
  trangThai: boolean;
  batBuocDoiMatKhau: boolean;
  ngayTao: string;
  ngayCapNhat: string | null;
}

export interface DanhSachTaiKhoan {
  taiKhoan: TaiKhoan[];
  tongKetQua: number;
  trang: number;
  kichThuoc: number;
  tongTaiKhoan: number;
  dangHoatDong: number;
  biKhoa: number;
}

export interface BoLocTaiKhoan {
  timKiem: string;
  vaiTro: string;
  trangThai: string;
  trang: number;
  kichThuoc: number;
}

export const matKhauHopLe = (matKhau: string): boolean =>
  matKhau.length >= 8 && matKhau.length <= 128 && /\p{Lu}/u.test(matKhau)
  && /\p{Ll}/u.test(matKhau) && /\p{Nd}/u.test(matKhau);

export function ThongBaoLoiTaiKhoan(loi: unknown): string {
  if (loi instanceof HttpErrorResponse) {
    if (loi.status === 0) return 'Không kết nối được với máy chủ.';
    if (typeof loi.error?.message === 'string') return loi.error.message;
    if (loi.status === 403) return 'Bạn không có quyền thực hiện thao tác này.';
    if (loi.status === 401) return 'Phiên đăng nhập đã hết hiệu lực.';
  }
  return 'Thao tác thất bại. Vui lòng thử lại.';
}

@Injectable({ providedIn: 'root' })
export class TaiKhoanService {
  private readonly _http = inject(HttpClient);
  private readonly _auth = inject(Auth);
  private readonly _api = `${environment.apiUrl}/taikhoan`;
  private readonly _hoSoApi = `${environment.apiUrl}/auth/me`;

  LayDanhSach(boLoc: BoLocTaiKhoan) {
    let params = new HttpParams().set('trang', boLoc.trang).set('kichThuoc', boLoc.kichThuoc);
    for (const khoa of ['timKiem', 'vaiTro', 'trangThai'] as const) {
      if (boLoc[khoa] !== '') params = params.set(khoa, boLoc[khoa]);
    }
    return this._http.get<DanhSachTaiKhoan>(this._api, { params });
  }

  LayTheoId(id: number) {
    return this._http.get<TaiKhoan>(`${this._api}/${id}`);
  }

  Tao(yeuCau: HoSoTaiKhoan & { tenDangNhap: string; vaiTro: number; matKhau: string }) {
    return this._http.post<TaiKhoan>(this._api, yeuCau);
  }

  CapNhat(id: number, yeuCau: HoSoTaiKhoan & { vaiTro: number }) {
    return this._http.put<TaiKhoan>(`${this._api}/${id}`, yeuCau);
  }

  DoiTrangThai(id: number, dangHoatDong: boolean) {
    return this._http.patch<TaiKhoan>(`${this._api}/${id}/${dangHoatDong ? 'unlock' : 'lock'}`, null);
  }

  DatLaiMatKhau(id: number, matKhau: string) {
    return this._http.post<TaiKhoan>(`${this._api}/${id}/reset-password`, { matKhau });
  }

  LayHoSo() {
    return this._http.get<TaiKhoan>(this._hoSoApi);
  }

  CapNhatHoSo(hoSo: HoSoTaiKhoan) {
    return this._http.put<TaiKhoan>(this._hoSoApi, hoSo).pipe(
      tap(taiKhoan => this._auth.CapNhatHoSo(taiKhoan)),
    );
  }
}
