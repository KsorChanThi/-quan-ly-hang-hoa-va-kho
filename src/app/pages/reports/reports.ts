import { DOCUMENT, CommonModule, isPlatformBrowser } from '@angular/common';
import { afterNextRender, Component, DestroyRef, inject, PLATFORM_ID, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, expand, from, map, reduce, Subject, switchMap } from 'rxjs';
import { BaoCaoApi, BoLocBaoCao, DocLoiBaoCao, LoaiBaoCao, PhanHoiBaoCao } from '../../core/services/bao-cao';
import { DanhBaApi, LoaiDanhBa, LuaChonDanhBa } from '../../core/services/danh-ba';

@Component({
  selector: 'app-reports',
  imports: [CommonModule, FormsModule, RouterLink, RouterLinkActive],
  templateUrl: './reports.html'
})
export class ReportsComponent {
  private readonly _api = inject(BaoCaoApi);
  private readonly _danhBa = inject(DanhBaApi);
  private readonly _destroy = inject(DestroyRef);
  private readonly _document = inject(DOCUMENT);
  private readonly _trinhDuyet = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly _yeuCau = new Subject<BoLocBaoCao>();
  readonly loai: LoaiBaoCao = inject(ActivatedRoute).snapshot.data['loai'] ?? 'imports';
  readonly cacBaoCao = [
    { loai: 'imports', ten: 'Nhập kho' }, { loai: 'exports', ten: 'Xuất kho' },
    { loai: 'inventory', ten: 'Tồn kho hiện tại' }, { loai: 'stock-movements', ten: 'Nhập – xuất – tồn' }
  ];
  readonly cacBang = this.loai === 'imports'
    ? [{ ten: 'ChungTu', nhan: 'Chứng từ' }, { ten: 'SanPham', nhan: 'Theo sản phẩm' }, { ten: 'NhaCungCap', nhan: 'Theo nhà cung cấp' }]
    : this.loai === 'exports'
      ? [{ ten: 'ChungTu', nhan: 'Chứng từ' }, { ten: 'SanPham', nhan: 'Theo sản phẩm' }, { ten: 'LyDoXuat', nhan: 'Theo lý do xuất' }]
      : [];
  readonly data = signal<PhanHoiBaoCao | null>(null);
  readonly danhMuc = signal<LuaChonDanhBa[]>([]);
  readonly nhaCungCap = signal<LuaChonDanhBa[]>([]);
  readonly dangTai = signal(false);
  readonly dangXuat = signal(false);
  readonly loi = signal('');
  readonly loiDanhBa = signal('');
  readonly loiXuat = signal('');
  readonly thongBaoXuat = signal('');
  loc: BoLocBaoCao = { ky: 'thang-nay', cheDo: this.cacBang[0]?.ten, tuNgay: '', denNgay: '' };
  private _locDaApDung: BoLocBaoCao | null = null;

  constructor() {
    this._yeuCau.pipe(
      switchMap(loc => this._api.Lay(this.loai, loc).pipe(
        map(data => ({ data, loi: '' })),
        catchError((loi: unknown) => from(DocLoiBaoCao(loi)).pipe(map(message => ({ data: null, loi: message })))))),
      takeUntilDestroyed(this._destroy)
    ).subscribe(kq => {
      this.data.set(kq.data);
      this.loi.set(kq.loi);
      this.dangTai.set(false);
    });
    afterNextRender(() => {
      this.LayDanhBa('categories', this.danhMuc.set);
      if (this.loai === 'imports') this.LayDanhBa('suppliers', this.nhaCungCap.set);
      this.Loc();
    });
  }

  private LayDanhBa(loai: LoaiDanhBa, luu: (ds: LuaChonDanhBa[]) => void): void {
    const lay = (trang: number) => this._danhBa.LayDanhSach(loai, { timKiem: '', trangThai: '', trang, kichThuoc: 100 });
    lay(1).pipe(
      expand(kq => kq.trang * kq.kichThuoc < kq.tongKetQua ? lay(kq.trang + 1) : EMPTY),
      reduce((ds, kq) => ds.concat(kq.duLieu), [] as LuaChonDanhBa[]),
      takeUntilDestroyed(this._destroy)
    ).subscribe({ next: luu, error: () => this.loiDanhBa.set('Không tải được một số lựa chọn bộ lọc.') });
  }

  Loc(cheDo = this.loc.cheDo): void {
    this.loc.cheDo = cheDo;
    const { ky, tuNgay, denNgay, ...loc } = this.loc;
    this.Tai({ ...loc, ...(this.loai === 'inventory' ? {} : ky === 'tuy-chon' ? { ky, tuNgay, denNgay } : { ky }), trang: 1, kichThuoc: 20 });
  }

  ChuyenTrang(trang: number): void {
    if (this._locDaApDung) this.Tai({ ...this._locDaApDung, trang });
  }

  private Tai(loc: BoLocBaoCao): void {
    this._locDaApDung = loc;
    this.dangTai.set(true);
    this.data.set(null);
    this.loi.set('');
    this.loiXuat.set('');
    this.thongBaoXuat.set('');
    this._yeuCau.next(loc);
  }

  XuatExcel(): void {
    if (!this._trinhDuyet || this.dangXuat() || !this._locDaApDung || !this.data()) return;
    this.dangXuat.set(true);
    this.loiXuat.set('');
    this.thongBaoXuat.set('');
    this._api.Xuat(this.loai, this._locDaApDung).pipe(takeUntilDestroyed(this._destroy)).subscribe({
      next: kq => {
        this.dangXuat.set(false);
        const cuaSo = this._document.defaultView;
        if (!kq.body?.size || !cuaSo) { this.loiXuat.set('Máy chủ chưa trả về tệp Excel.'); return; }
        const ten = /(?:^|;)\s*filename="?([a-zA-Z0-9_]+\.xlsx)"?/i.exec(kq.headers.get('Content-Disposition') ?? '')?.[1];
        const url = URL.createObjectURL(kq.body);
        const link = this._document.createElement('a');
        link.href = url;
        link.download = ten ?? 'BaoCao.xlsx';
        this._document.body.append(link);
        try {
          link.click();
          this.thongBaoXuat.set('Đã gửi tệp Excel đến trình duyệt.');
        } finally {
          link.remove();
          cuaSo.setTimeout(() => URL.revokeObjectURL(url), 1000);
        }
      },
      error: (loi: unknown) => {
        void DocLoiBaoCao(loi).then(message => {
          this.loiXuat.set(message);
          this.dangXuat.set(false);
        });
      }
    });
  }
}
