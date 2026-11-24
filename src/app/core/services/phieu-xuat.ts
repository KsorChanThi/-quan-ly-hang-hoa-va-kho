import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

export enum LoaiLyDoXuat { BoSungQuay = 0, HangHong = 1, SuDungNoiBo = 2, Khac = 3 }
export enum TrangThaiPhieuXuat { ChoDuyet = 0, DaDuyet = 1, TuChoi = 2, DaHuy = 3 }
export interface DinhDanhXuat { id: number; ten: string; }
export interface DongXuat {
  sanPhamId: number | null;
  soLuong: number | null;
  ghiChu: string | null;
}
export interface NoiDungXuat { loaiLyDoXuat: LoaiLyDoXuat; lyDoChiTiet: string | null; ghiChu: string | null; chiTiet: DongXuat[]; }
export interface PhieuXuat {
  id: number;
  maPhieuXuat: string;
  loaiLyDoXuat: LoaiLyDoXuat;
  trangThai: TrangThaiPhieuXuat;
  nguoiLap: DinhDanhXuat;
  ngayLap: string;
  ngayCapNhat: string | null;
  soDong: number;
}
export interface ChiTietXuat {
  phieu: PhieuXuat;
  nguoiXuLy: DinhDanhXuat | null;
  nguoiHuy: DinhDanhXuat | null;
  ngayXuLy: string | null;
  ngayHuy: string | null;
  ghiChu: string | null;
  lyDoChiTiet: string | null;
  lyDoTuChoi: string | null;
  lyDoHuy: string | null;
  phienBan: string;
  chiTiet: (DongXuat & { ma: string; ten: string; donViTinh: string })[];
}
export interface TrangXuat {
  duLieu: PhieuXuat[];
  tongKetQua: number;
  trang: number;
  kichThuoc: number;
  thongKe: { trangThai: TrangThaiPhieuXuat; soLuong: number }[];
}
export interface BoLocXuat {
  timKiem: string;
  loaiLyDoXuat: LoaiLyDoXuat | null;
  trangThai: TrangThaiPhieuXuat | null;
  tuNgay: string;
  denNgay: string;
  trang: number;
  kichThuoc: number;
}

@Injectable({ providedIn: 'root' })
export class PhieuXuatApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${environment.apiUrl}/exports`;

  LayDanhSach(loc: BoLocXuat) {
    let params = new HttpParams().set('trang', loc.trang).set('kichThuoc', loc.kichThuoc);
    if (loc.timKiem.trim()) params = params.set('timKiem', loc.timKiem.trim());
    for (const khoa of ['loaiLyDoXuat', 'trangThai', 'tuNgay', 'denNgay'] as const) {
      const giaTri = loc[khoa];
      if (giaTri !== null && giaTri !== '') params = params.set(khoa, giaTri);
    }
    return this._http.get<TrangXuat>(this._url, { params });
  }

  LayTheoId(id: number) {
    return this._http.get<ChiTietXuat>(`${this._url}/${id}`);
  }

  LaySanPhamPhuHop(loaiLyDoXuat: LoaiLyDoXuat) {
    return this._http.get<LuaChonSanPhamXuat[]>(this._url + '/eligible-products', { params: { loaiLyDoXuat } });
  }

  Tao(duLieu: NoiDungXuat) {
    return this._http.post<ChiTietXuat>(this._url, duLieu);
  }

  CapNhat(id: number, phienBan: string, duLieu: NoiDungXuat) {
    return this._http.put<ChiTietXuat>(`${this._url}/${id}`, { ...duLieu, phienBan });
  }

  XuLy(id: number, thaoTac: 'approve' | 'reject' | 'cancel', lyDo: string) {
    return this._http.post<ChiTietXuat>(`${this._url}/${id}/${thaoTac}`, thaoTac === 'approve' ? null : { lyDo });
  }
}

export interface LuaChonSanPhamXuat { id: number; ma: string; ten: string; donViTinh: string; trangThai: number; soLuongTonKho: number; }
export interface ThieuTonXuat { sanPhamId: number; ma: string; ten: string; yeuCau: number; hienCo: number; }
