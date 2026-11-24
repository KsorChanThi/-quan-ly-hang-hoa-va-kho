import { afterNextRender, Component, DestroyRef, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { forkJoin, Subject, switchMap, catchError, map, of } from 'rxjs';
import { DashboardApi, HoatDongDashboard, LocKyBaoCao, TongQuanDashboard } from '../../core/services/dashboard';
import { BienDongKho } from '../../core/services/ton-kho';
import { ThongBaoLoiDanhBa } from '../../core/services/danh-ba';

@Component({
  selector: 'app-dashboard',
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css'
})
export class DashboardComponent {
  private readonly _api = inject(DashboardApi);
  private readonly _destroy = inject(DestroyRef);
  private readonly _ky = new Subject<LocKyBaoCao>();
  readonly tongQuan = signal<TongQuanDashboard | null>(null);
  readonly ganDay = signal<BienDongKho[]>([]);
  readonly hoatDong = signal<HoatDongDashboard | null>(null);
  readonly dangTai = signal(true);
  readonly dangTaiKy = signal(true);
  readonly loi = signal('');
  readonly loiKy = signal('');
  loc: Required<LocKyBaoCao> = { ky: 'thang-nay', tuNgay: '', denNgay: '' };

  constructor() {
    // Yêu cầu kỳ mới hủy yêu cầu trước; bảng xem nhanh chỉ tải khi mở Dashboard.
    this._ky.pipe(switchMap(loc => this._api.LayHoatDong(loc).pipe(
      map(data => ({ data, loi: '' })), catchError((loi: unknown) => of({ data: null, loi: ThongBaoLoiDanhBa(loi) })))),
      takeUntilDestroyed(this._destroy)).subscribe(kq => {
      this.hoatDong.set(kq.data);
      this.loiKy.set(kq.loi);
      this.dangTaiKy.set(false);
    });
    afterNextRender(() => {
      forkJoin({ tongQuan: this._api.LayTongQuan(), ganDay: this._api.LayGanDay() })
        .pipe(takeUntilDestroyed(this._destroy)).subscribe({
        next: kq => { this.tongQuan.set(kq.tongQuan); this.ganDay.set(kq.ganDay.duLieu); this.dangTai.set(false); },
        error: (loi: unknown) => { this.loi.set(ThongBaoLoiDanhBa(loi)); this.dangTai.set(false); }
      });
      this.LocKy();
    });
  }

  DoiKy(ky: string): void {
    this.loc.ky = ky;
    if (ky !== 'tuy-chon') this.LocKy();
  }

  LocKy(): void {
    this.dangTaiKy.set(true);
    this.loiKy.set('');
    this.hoatDong.set(null);
    this._ky.next(this.loc.ky === 'tuy-chon' ? { ...this.loc } : { ky: this.loc.ky });
  }

  MocLonNhat(hoatDong: HoatDongDashboard): number {
    return Math.max(1, ...hoatDong.bieuDo.flatMap(moc => [moc.soPhieuNhap, moc.soPhieuXuat]));
  }

  TenBienDong(dong: BienDongKho): string {
    if (dong.loaiBienDong === 1) return 'Xuất kho';
    if (dong.loaiBienDong === 2) return 'Điều chỉnh';
    return dong.chungTu?.loaiPhieuNhap === 1 ? 'Nhập đầu kỳ' : 'Nhập kho';
  }

  ThoiGianUtc(thoiGian: string): string { return /(?:Z|[+-]\d\d:\d\d)$/.test(thoiGian) ? thoiGian : thoiGian + 'Z'; }
}
