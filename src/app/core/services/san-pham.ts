import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

export enum TrangThaiSanPham {
  BanNhap = 0,
  DangKinhDoanh = 1,
  TamNgung = 2,
  DaNgungKinhDoanh = 3,
}

export interface ThongTinSanPham {
  ten: string;
  idDanhMuc: number;
  idDonViTinh: number;
  giaNhap: number;
  giaBan: number;
  tonKhoToiThieu: number;
  moTa: string | null;
}

export interface SanPham extends ThongTinSanPham {
  id: number;
  ma: string;
  tenDanhMuc: string;
  tenDonViTinh: string;
  soLuongTonKho: number;
  hinhAnh: string | null;
  trangThai: TrangThaiSanPham;
  ngayTao: string;
  ngayCapNhat: string | null;
}

export interface TrangSanPham {
  duLieu: SanPham[];
  tongKetQua: number;
  trang: number;
  kichThuoc: number;
  thongKe: { trangThai: TrangThaiSanPham; soLuong: number }[];
}

export interface BoLocSanPham {
  timKiem: string;
  idDanhMuc: number | null;
  idDonViTinh: number | null;
  trangThai: TrangThaiSanPham | null;
  trang: number;
  kichThuoc: number;
}

export interface LuaChonSanPham {
  id: number;
  ma: string;
  ten: string;
  idDonViTinh: number;
  tenDonViTinh: string;
  soLuongTonKho: number;
}

@Injectable({ providedIn: 'root' })
export class SanPhamApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${environment.apiUrl}/products`;

  LayDanhSach(loc: BoLocSanPham) {
    let params = new HttpParams().set('trang', loc.trang).set('kichThuoc', loc.kichThuoc);
    if (loc.timKiem.trim()) params = params.set('timKiem', loc.timKiem.trim());
    for (const khoa of ['idDanhMuc', 'idDonViTinh', 'trangThai'] as const) {
      const giaTri = loc[khoa];
      if (giaTri !== null) params = params.set(khoa, giaTri);
    }
    return this._http.get<TrangSanPham>(this._url, { params });
  }

  LayDangKinhDoanh() {
    return this._http.get<LuaChonSanPham[]>(this._url + '/active');
  }

  LayTheoId(id: number) {
    return this._http.get<SanPham>(`${this._url}/${id}`);
  }

  Tao(yeuCau: ThongTinSanPham & { ma: string }) {
    return this._http.post<SanPham>(this._url, yeuCau);
  }

  CapNhat(id: number, yeuCau: ThongTinSanPham) {
    return this._http.put<SanPham>(`${this._url}/${id}`, yeuCau);
  }

  DoiTrangThai(id: number, trangThai: TrangThaiSanPham) {
    return this._http.patch<SanPham>(`${this._url}/${id}/status`, { trangThai });
  }

  LayAnh(id: number) {
    return this._http.get(`${this._url}/${id}/image`, { responseType: 'blob' });
  }

  TaiAnh(id: number, anh: File) {
    const duLieu = new FormData();
    duLieu.append('hinhAnh', anh);
    return this._http.put<SanPham>(`${this._url}/${id}/image`, duLieu);
  }

  XoaAnh(id: number) {
    return this._http.delete<SanPham>(`${this._url}/${id}/image`);
  }
}
