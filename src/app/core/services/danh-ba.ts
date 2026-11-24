import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

export type LoaiDanhBa = 'categories' | 'units' | 'suppliers';

export interface LuaChonDanhBa {
  id: number;
  ma: string;
  ten: string;
}

export interface ThongTinDanhBa {
  ten: string;
  moTa?: string | null;
  maSoThue?: string | null;
  soDienThoai?: string | null;
  email?: string | null;
  diaChi?: string | null;
  nguoiLienHe?: string | null;
}

export interface MucDanhBa extends LuaChonDanhBa, ThongTinDanhBa {
  trangThai: boolean;
  ngayTao: string;
  ngayCapNhat: string | null;
}

export interface TrangDanhBa {
  duLieu: MucDanhBa[];
  tongKetQua: number;
  trang: number;
  kichThuoc: number;
}

export interface BoLocDanhBa {
  timKiem: string;
  trangThai: string;
  trang: number;
  kichThuoc: number;
}

export function ThongBaoLoiDanhBa(loi: unknown): string {
  if (loi instanceof HttpErrorResponse) {
    if (loi.status === 0) return 'Không kết nối được với máy chủ.';
    if (typeof loi.error?.message === 'string') return loi.error.message;
    if (loi.status === 403) return 'Bạn không có quyền thực hiện thao tác.';
    if (loi.status === 401) return 'Phiên đăng nhập đã hết hiệu lực.';
  }
  return 'Thao tác thất bại. Vui lòng thử lại.';
}

@Injectable({ providedIn: 'root' })
export class DanhBaApi {
  private readonly _http = inject(HttpClient);

  LayDanhSach(loai: LoaiDanhBa, boLoc: BoLocDanhBa) {
    let params = new HttpParams().set('trang', boLoc.trang).set('kichThuoc', boLoc.kichThuoc);
    const timKiem = boLoc.timKiem.trim();
    if (timKiem) params = params.set('timKiem', timKiem);
    if (boLoc.trangThai !== '') params = params.set('trangThai', boLoc.trangThai);
    return this._http.get<TrangDanhBa>(`${environment.apiUrl}/${loai}`, { params });
  }

  LayTheoId(loai: LoaiDanhBa, id: number) {
    return this._http.get<MucDanhBa>(`${environment.apiUrl}/${loai}/${id}`);
  }

  LayDangHoatDong(loai: LoaiDanhBa) {
    return this._http.get<LuaChonDanhBa[]>(`${environment.apiUrl}/${loai}/active`);
  }

  Tao(loai: LoaiDanhBa, yeuCau: ThongTinDanhBa & { ma: string }) {
    return this._http.post<MucDanhBa>(`${environment.apiUrl}/${loai}`, yeuCau);
  }

  CapNhat(loai: LoaiDanhBa, id: number, yeuCau: ThongTinDanhBa) {
    return this._http.put<MucDanhBa>(`${environment.apiUrl}/${loai}/${id}`, yeuCau);
  }

  ThayDoiTrangThai(loai: LoaiDanhBa, id: number, trangThai: boolean) {
    return this._http.patch<MucDanhBa>(`${environment.apiUrl}/${loai}/${id}/status`, { trangThai });
  }
}
