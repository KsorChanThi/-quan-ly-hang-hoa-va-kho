import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { environment } from '../../../environments/environment';
import { BienDongKho, ThongKeTonKho, TonKho, TrangKho } from './ton-kho';

export interface LocKyBaoCao {
  ky?: string;
  tuNgay?: string;
  denNgay?: string;
}

export interface KyBaoCao {
  tuNgay: string;
  denNgay: string;
  batDauUtc: string;
  ketThucUtc: string;
}

export interface TongQuanDashboard {
  tonKho: ThongKeTonKho;
  nhapChoDuyet: number;
  xuatChoDuyet: number;
  canhBao: TonKho[];
}

export interface HoatDongDashboard {
  ky: KyBaoCao;
  theoThang: boolean;
  soPhieuNhap: number;
  soPhieuXuat: number;
  giaTriNhap: number;
  giaTriNhapNcc: number;
  giaTriNhapDauKy: number;
  bieuDo: { ngay: string; soPhieuNhap: number; soPhieuXuat: number }[];
}

export function ThamSoBaoCao(loc: Record<string, string | number | null | undefined>): HttpParams {
  let params = new HttpParams();
  for (const [khoa, giaTri] of Object.entries(loc))
    if (giaTri !== null && giaTri !== undefined && giaTri !== '') params = params.set(khoa, giaTri);
  return params;
}

@Injectable({ providedIn: 'root' })
export class DashboardApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = environment.apiUrl + '/dashboard';

  LayTongQuan() { return this._http.get<TongQuanDashboard>(this._url + '/summary'); }
  LayHoatDong(loc: LocKyBaoCao) {
    return this._http.get<HoatDongDashboard>(this._url + '/activity', { params: ThamSoBaoCao({ ...loc }) });
  }
  LayGanDay() { return this._http.get<TrangKho<BienDongKho>>(this._url + '/recent-activities'); }
}
