import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { KyBaoCao, LocKyBaoCao, ThamSoBaoCao } from './dashboard';
import { ThongBaoLoiDanhBa } from './danh-ba';

export type LoaiBaoCao = 'imports' | 'exports' | 'inventory' | 'stock-movements';
export type KieuCot = 'text' | 'number' | 'date' | 'money' | 'status';
export type OReport = string | number | null;
export interface BoLocBaoCao extends LocKyBaoCao {
  timKiem?: string;
  maPhieu?: string;
  idDanhMuc?: number | null;
  nhaCungCapId?: number | null;
  loaiNhap?: number | null;
  lyDoXuat?: number | null;
  trangThai?: number | null;
  tinhTrang?: number | null;
  cheDo?: string;
  trang?: number;
  kichThuoc?: number;
}
export interface BangBaoCao {
  ten: string;
  tieuDe: string;
  cot: { tieuDe: string; kieu: KieuCot }[];
  duLieu: { giaTri: OReport[]; phieuId: number | null }[];
  tongKetQua: number;
}
export interface PhanHoiBaoCao {
  tieuDe: string;
  ky: KyBaoCao | null;
  thoiDiem: string;
  trang: number;
  kichThuoc: number;
  boLoc: string[];
  thongKe: { ten: string; giaTri: number; kieu: KieuCot }[];
  bang: BangBaoCao[];
}

export async function DocLoiBaoCao(loi: unknown): Promise<string> {
  if (loi instanceof HttpErrorResponse && typeof Blob !== 'undefined' && loi.error instanceof Blob) {
    try {
      const data: { message?: unknown; title?: unknown } = JSON.parse(await loi.error.text());
      if (typeof data.message === 'string') return data.message;
      if (typeof data.title === 'string') return data.title;
    } catch { /* Máy chủ có thể trả lỗi không phải JSON. */ }
  }
  if (loi instanceof HttpErrorResponse && loi.status === 400)
    return loi.error?.message ?? 'Bộ lọc hoặc kỳ báo cáo không hợp lệ.';
  return ThongBaoLoiDanhBa(loi);
}

@Injectable({ providedIn: 'root' })
export class BaoCaoApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = environment.apiUrl + '/reports';

  Lay(loai: LoaiBaoCao, loc: BoLocBaoCao) {
    return this._http.get<PhanHoiBaoCao>(`${this._url}/${loai}`, { params: ThamSoBaoCao({ ...loc }) });
  }

  Xuat(loai: LoaiBaoCao, { trang: _, kichThuoc: __, cheDo: ___, ...loc }: BoLocBaoCao) {
    return this._http.get(`${this._url}/${loai}/excel`,
      { params: ThamSoBaoCao(loc), responseType: 'blob', observe: 'response' });
  }
}
