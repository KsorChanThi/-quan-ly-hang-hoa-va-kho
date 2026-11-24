import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

export enum LoaiPhieuNhap { NhapNcc = 0, NhapDauKy = 1 }
export enum TrangThaiPhieuNhap { ChoDuyet = 0, DaDuyet = 1, TuChoi = 2, DaHuy = 3 }
export interface DinhDanhNhap { id: number; ten: string; }
export interface DongNhap {
  sanPhamId: number | null;
  soLuong: number | null;
  donGia: number | null;
  ghiChu: string | null;
}
export interface NoiDungNhap { nhaCungCapId: number | null; ghiChu: string | null; chiTiet: DongNhap[]; }
export interface PhieuNhap {
  id: number;
  maPhieuNhap: string;
  loaiPhieuNhap: LoaiPhieuNhap;
  trangThai: TrangThaiPhieuNhap;
  nhaCungCap: DinhDanhNhap | null;
  nguoiLap: DinhDanhNhap;
  ngayLap: string;
  ngayCapNhat: string | null;
  tongTien: number;
}
export interface ChiTietNhap {
  phieu: PhieuNhap;
  nguoiXuLy: DinhDanhNhap | null;
  nguoiHuy: DinhDanhNhap | null;
  ngayXuLy: string | null;
  ngayHuy: string | null;
  ghiChu: string | null;
  lyDoTuChoi: string | null;
  lyDoHuy: string | null;
  phienBan: string;
  chiTiet: (DongNhap & { ma: string; ten: string; donViTinh: string; thanhTien: number })[];
}
export interface TrangNhap {
  duLieu: PhieuNhap[];
  tongKetQua: number;
  trang: number;
  kichThuoc: number;
  thongKe: { trangThai: TrangThaiPhieuNhap; soLuong: number }[];
  tongDaNhap: number;
}
export interface BoLocNhap {
  timKiem: string;
  loaiPhieuNhap: LoaiPhieuNhap | null;
  trangThai: TrangThaiPhieuNhap | null;
  nhaCungCapId: number | null;
  tuNgay: string;
  denNgay: string;
  trang: number;
  kichThuoc: number;
}

@Injectable({ providedIn: 'root' })
export class PhieuNhapApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${environment.apiUrl}/imports`;

  LayDanhSach(loc: BoLocNhap) {
    let params = new HttpParams().set('trang', loc.trang).set('kichThuoc', loc.kichThuoc);
    if (loc.timKiem.trim()) params = params.set('timKiem', loc.timKiem.trim());
    for (const khoa of ['loaiPhieuNhap', 'trangThai', 'nhaCungCapId', 'tuNgay', 'denNgay'] as const) {
      const giaTri = loc[khoa];
      if (giaTri !== null && giaTri !== '') params = params.set(khoa, giaTri);
    }
    return this._http.get<TrangNhap>(this._url, { params });
  }

  LayTheoId(id: number) {
    return this._http.get<ChiTietNhap>(`${this._url}/${id}`);
  }

  Tao(loaiPhieuNhap: LoaiPhieuNhap, duLieu: NoiDungNhap) {
    return this._http.post<ChiTietNhap>(this._url, { ...duLieu, loaiPhieuNhap });
  }

  CapNhat(id: number, phienBan: string, duLieu: NoiDungNhap) {
    return this._http.put<ChiTietNhap>(`${this._url}/${id}`, { ...duLieu, phienBan });
  }

  XuLy(id: number, thaoTac: 'approve' | 'reject' | 'cancel', lyDo: string) {
    return this._http.post<ChiTietNhap>(`${this._url}/${id}/${thaoTac}`, thaoTac === 'approve' ? null : { lyDo });
  }
}
