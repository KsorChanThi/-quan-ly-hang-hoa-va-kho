import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface TonKho {
  id: number;
  ma: string;
  ten: string;
  idDanhMuc: number;
  tenDanhMuc: string;
  donViTinh: string;
  soLuongTonKho: number | null;
  tonKhoToiThieu: number;
  ngayCapNhat: string | null;
  trangThai: 0 | 1 | 2 | 3;
  tinhTrang: 0 | 1 | 2 | 3;
  loiDuLieu: 0 | 1 | 2 | null;
  thuocPhamViCanhBao: boolean;
}

export interface ThongKeTonKho {
  tongSanPham: number;
  dangKinhDoanh: number;
  duHang: number;
  tonThap: number;
  hetHang: number;
  tongCanhBao: number;
  batThuongDangKinhDoanh: number;
  tongBatThuong: number;
}

export interface BienDongKho {
  id: string;
  sanPhamId: number;
  maSanPham: string;
  tenSanPham: string;
  donViTinh: string;
  loaiBienDong: 0 | 1 | 2;
  soLuongThayDoi: number;
  tonTruoc: number;
  tonSau: number;
  thoiGian: string;
  nguoiThucHienId: number;
  nguoiThucHien: string;
  chungTu: { id: number; ma: string; loai: 0 | 1; loaiPhieuNhap: 0 | 1 | null } | null;
  ghiChu: string | null;
}

export interface TrangKho<T> { duLieu: T[]; tongKetQua: number; trang: number; kichThuoc: number; }
export interface LocTonKho {
  timKiem: string;
  idDanhMuc: number | null;
  trangThai: number | null;
  tinhTrang: number | null;
  trang: number;
  kichThuoc: number;
}
export interface LocBienDong {
  timKiem: string;
  sanPhamId: number | null;
  maChungTu: string;
  loaiBienDong: number | null;
  nguoiThucHienId: number | null;
  tuNgay: string;
  denNgay: string;
  trang: number;
  kichThuoc: number;
}

@Injectable({ providedIn: 'root' })
export class TonKhoApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = environment.apiUrl + '/inventory';

  LayTonKho(loc: LocTonKho) {
    return this._http.get<TrangKho<TonKho>>(this._url, { params: this.ThamSo({ ...loc }) });
  }

  LayChiTiet(id: number) {
    return this._http.get<TonKho>(`${this._url}/${id}`);
  }

  LayThongKe() {
    return this._http.get<ThongKeTonKho>(this._url + '/summary');
  }

  LayCanhBao({ trangThai: _, ...loc }: LocTonKho) {
    return this._http.get<TrangKho<TonKho>>(this._url + '/alerts', { params: this.ThamSo(loc) });
  }

  LayLichSu(loc: LocBienDong, id?: number) {
    const url = id === undefined ? this._url : `${this._url}/${id}`;
    return this._http.get<TrangKho<BienDongKho>>(url + '/history', { params: this.ThamSo({ ...loc }) });
  }

  private ThamSo(loc: Record<string, string | number | null>): HttpParams {
    let params = new HttpParams();
    for (const [khoa, giaTri] of Object.entries(loc)) {
      if (giaTri !== null && giaTri !== '') params = params.set(khoa, giaTri);
    }
    return params;
  }
}
