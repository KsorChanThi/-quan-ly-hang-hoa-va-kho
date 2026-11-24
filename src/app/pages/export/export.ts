import { ActivatedRoute } from '@angular/router';
import { DatePipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, OnInit, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable, Subject, catchError, finalize, forkJoin, of, switchMap } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { Auth } from '../../core/services/auth';
import { ThongBaoLoiDanhBa } from '../../core/services/danh-ba';
import {
  BoLocXuat, ChiTietXuat, DongXuat, LoaiLyDoXuat, NoiDungXuat, PhieuXuat, PhieuXuatApi,
  TrangXuat, TrangThaiPhieuXuat, LuaChonSanPhamXuat, ThieuTonXuat,
} from '../../core/services/phieu-xuat';

type ThaoTac = 'them' | 'xem' | 'sua' | 'approve' | 'reject' | 'cancel';

@Component({
  selector: 'app-export',
  imports: [DatePipe, FormsModule],
  templateUrl: './export.html',
})
export class ExportComponent implements OnInit {
  private readonly _api = inject(PhieuXuatApi);
  private readonly _auth = inject(Auth);
  private readonly _destroy = inject(DestroyRef);
  private readonly _yeuCauTai = new Subject<BoLocXuat>();
  private readonly _hopThoai = viewChild.required<ElementRef<HTMLDialogElement>>('hopThoai');

  readonly lyDoXuat = LoaiLyDoXuat;
  readonly nhanLoai = { 0: 'Bổ sung quầy', 1: 'Hàng hỏng', 2: 'Sử dụng nội bộ', 3: 'Khác' };
  readonly lyDoLoc = [0, 1, 2, 3] as const;
  readonly thieuTon = signal<ThieuTonXuat[]>([]);
  readonly dangTaiLuaChon = signal(false);
  private readonly _lyDo = new Subject<LoaiLyDoXuat>();
  private readonly _tenSanPhamDaTai = new Map<number, string>();
  readonly nhanTrangThai = { 0: 'Chờ duyệt', 1: 'Đã duyệt', 2: 'Từ chối', 3: 'Đã hủy' };
  readonly trangThaiLoc = [0, 1, 2, 3] as const;
  readonly coQuyenXuLy = computed(() => {
    const vaiTro = this._auth.phien()?.vaiTro;
    return vaiTro === 'Admin' || vaiTro === 'ThuKho';
  });
  readonly ds = signal<TrangXuat | null>(null);
  readonly sanPham = signal<LuaChonSanPhamXuat[]>([]);
  readonly dangTai = signal(true);
  readonly dangGui = signal(false);
  readonly loi = signal('');
  readonly loiHopThoai = signal('');
  readonly thongBao = signal('');

  boLoc: BoLocXuat = {
    timKiem: '', loaiLyDoXuat: null, trangThai: null,
    tuNgay: '', denNgay: '', trang: 1, kichThuoc: 10,
  };
  thaoTac: ThaoTac = 'them';
  loai = LoaiLyDoXuat.BoSungQuay;
  dangChon: PhieuXuat | null = null;
  chiTiet: ChiTietXuat | null = null;
  form: NoiDungXuat = { loaiLyDoXuat: LoaiLyDoXuat.BoSungQuay, lyDoChiTiet: '', ghiChu: '', chiTiet: [] };
  lyDo = '';

  constructor() {
    const route = inject(ActivatedRoute, { optional: true });
    // Liên kết từ lịch sử mở lại hộp thoại chi tiết hiện có sau khi giao diện đã render.
    afterNextRender(() => {
      const id = Number(route?.snapshot.queryParamMap.get('phieuId'));
      if (Number.isSafeInteger(id) && id > 0 && id <= 2147483647) this.Mo('xem', undefined, id);
    });
  }

  ngOnInit(): void {
    // Hủy yêu cầu trang cũ khi bộ lọc thay đổi.
    this._yeuCauTai.pipe(
      switchMap(loc => this._api.LayDanhSach(loc).pipe(
        catchError((loi: unknown) => { this.loi.set(ThongBaoLoiDanhBa(loi)); return of(null); }),
      )),
      takeUntilDestroyed(this._destroy),
    ).subscribe(ds => { this.ds.set(ds); this.dangTai.set(false); });
    this.Tai();
    this._lyDo.pipe(
      switchMap(lyDo => this._api.LaySanPhamPhuHop(lyDo).pipe(
        catchError((loi: unknown) => { this.loiHopThoai.set(ThongBaoLoiDanhBa(loi)); return of(null); }),
      )),
      takeUntilDestroyed(this._destroy),
    ).subscribe(ds => {
      for (const sp of ds ?? []) this._tenSanPhamDaTai.set(sp.id, sp.ma + ' · ' + sp.ten);
      this.sanPham.set(ds ?? []);
      this.dangTaiLuaChon.set(false);
    });
  }

  Tai(trang = this.boLoc.trang): void {
    this.loi.set('');
    this.dangTai.set(true);
    this.boLoc.trang = trang;
    this._yeuCauTai.next({ ...this.boLoc });
  }

  DoiLyDo(lyDo: LoaiLyDoXuat): void {
    this.loai = lyDo;
    this.loiHopThoai.set('');
    this.thieuTon.set([]);
    this.TaiLuaChon();
  }

  private TaiLuaChon(): void {
    this.dangTaiLuaChon.set(true);
    this._lyDo.next(this.loai);
  }

  SuaDuoc(pn: PhieuXuat): boolean {
    return pn.trangThai === TrangThaiPhieuXuat.ChoDuyet && pn.nguoiLap.id === this._auth.phien()?.id;
  }

  XuLyDuoc(pn: PhieuXuat): boolean {
    return pn.trangThai === TrangThaiPhieuXuat.ChoDuyet && this.coQuyenXuLy();
  }

  HuyDuoc(pn: PhieuXuat): boolean {
    return pn.trangThai === TrangThaiPhieuXuat.ChoDuyet
      && (this.coQuyenXuLy() || pn.nguoiLap.id === this._auth.phien()?.id);
  }

  Mo(thaoTac: ThaoTac, pn?: PhieuXuat, id = pn?.id): void {
    this._tenSanPhamDaTai.clear();
    this.thaoTac = thaoTac;
    this.dangChon = pn ?? null;
    this.chiTiet = null;
    this.loiHopThoai.set('');
    this.lyDo = '';
    this.loai = LoaiLyDoXuat.BoSungQuay;
    this.form = { loaiLyDoXuat: LoaiLyDoXuat.BoSungQuay, lyDoChiTiet: '', ghiChu: '', chiTiet: [this.DongTrong()] };
    this._hopThoai().nativeElement.showModal();

    this.thieuTon.set([]);
    if (thaoTac === 'them') {
      this.DoiLyDo(this.loai);
      return;
    }

    if (!id) return;
    this.dangGui.set(true);
    this._api.LayTheoId(id).pipe(
      takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false)),
    ).subscribe({
      next: ct => {
        this.DienChiTiet(ct);
        if (thaoTac === 'sua' && this.SuaDuoc(ct.phieu)) this.DoiLyDo(this.loai);
        if ((thaoTac === 'sua' && !this.SuaDuoc(ct.phieu)) || (thaoTac === 'cancel' && !this.HuyDuoc(ct.phieu))
          || ((thaoTac === 'approve' || thaoTac === 'reject') && !this.XuLyDuoc(ct.phieu))) {
          this.thaoTac = 'xem';
          this.loiHopThoai.set('Phiếu không còn cho phép thao tác này.');
          this.Tai();
        }
      },
      error: loi => { this.thaoTac = 'xem'; this.loiHopThoai.set(ThongBaoLoiDanhBa(loi)); },
    });
  }

  Dong(): void { this._hopThoai().nativeElement.close(); }

  ThemDong(): void { this.form.chiTiet.push(this.DongTrong()); }

  XoaDong(viTri: number): void { this.form.chiTiet.splice(viTri, 1); }

  LuaChonDong(dong: DongXuat): LuaChonSanPhamXuat[] {
    return this.sanPham().filter(sp => sp.id === dong.sanPhamId
      || !this.form.chiTiet.some(ct => ct !== dong && ct.sanPhamId === sp.id));
  }

  TenDongCu(dong: DongXuat): string {
    const ct = this.chiTiet?.chiTiet.find(muc => muc.sanPhamId === dong.sanPhamId);
    return ct ? ct.ma + ' · ' + ct.ten : (this._tenSanPhamDaTai.get(dong.sanPhamId ?? 0) ?? 'Sản phẩm #' + dong.sanPhamId);
  }

  ThongTinDong(dong: DongXuat): LuaChonSanPhamXuat | undefined {
    return this.sanPham().find(sp => sp.id === dong.sanPhamId);
  }

  GioUtc(ngay: string | null): string | null {
    // SQL datetime2 lưu giờ UTC nhưng không lưu múi giờ trong JSON đọc từ EF.
    return ngay && !/(Z|[+-]\d{2}:\d{2})$/i.test(ngay) ? ngay + 'Z' : ngay;
  }

  Luu(): void {
    if (this.dangGui()) return;
    if (this.thaoTac === 'them' || this.thaoTac === 'sua') {
      if (this.dangTaiLuaChon()) return;
      const ids = new Set(this.form.chiTiet.map(dong => dong.sanPhamId));
      if ((this.loai === LoaiLyDoXuat.Khac && !this.form.lyDoChiTiet?.trim())
        || !this.form.chiTiet.length || ids.size !== this.form.chiTiet.length
        || this.form.chiTiet.some(dong => {
          const sp = this.ThongTinDong(dong);
          return !sp || !Number.isInteger(dong.soLuong) || (dong.soLuong ?? 0) < 1
            || (dong.soLuong ?? 0) > sp.soLuongTonKho;
        })) {
        this.loiHopThoai.set('Kiểm tra lý do, sản phẩm và số lượng xuất trước khi lưu.');
        return;
      }
      const duLieu: NoiDungXuat = { ...this.form, loaiLyDoXuat: this.loai };
      if (this.thaoTac === 'them') this.Gui(this._api.Tao(duLieu));
      else if (this.chiTiet) this.Gui(this._api.CapNhat(this.chiTiet.phieu.id, this.chiTiet.phienBan, duLieu));
      return;
    }
    if (!this.chiTiet || this.thaoTac === 'xem') return;
    if (this.thaoTac !== 'approve' && !this.lyDo.trim()) {
      this.loiHopThoai.set('Vui lòng nhập lý do.');
      return;
    }
    this.Gui(this._api.XuLy(this.chiTiet.phieu.id, this.thaoTac, this.lyDo.trim()));
  }

  private Gui(yeuCau: Observable<ChiTietXuat>): void {
    this.loiHopThoai.set('');
    this.thieuTon.set([]);
    this.thongBao.set('');
    this.dangGui.set(true);
    yeuCau.pipe(takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false))).subscribe({
      next: () => { this.Dong(); this.thongBao.set('Đã lưu thay đổi phiếu xuất.'); this.Tai(1); },
      error: (loi: unknown) => {
        this.loiHopThoai.set(ThongBaoLoiDanhBa(loi));
        if (loi instanceof HttpErrorResponse && loi.status === 409) {
          if (loi.error?.code === 'INSUFFICIENT_STOCK' && Array.isArray(loi.error.thieuTon))
            this.thieuTon.set(loi.error.thieuTon);
          this.Tai();
          if (this.thaoTac === 'them' || this.thaoTac === 'sua') this.TaiLuaChon();
          if (this.dangChon) this.TaiLaiChiTiet();
        }
      },
    });
  }

  private TaiLaiChiTiet(): void {
    const id = this.dangChon?.id;
    if (!id) return;
    this._api.LayTheoId(id).pipe(takeUntilDestroyed(this._destroy)).subscribe({
      next: ct => {
        if (this.dangChon?.id !== id || !this._hopThoai().nativeElement.open) return;
        // Giữ dữ liệu chưa lưu cho lỗi nghiệp vụ. Thay form nếu đã xung đột phiên bản hoặc kết thúc.
        const phienBanCu = this.chiTiet?.phienBan;
        this.chiTiet = ct;
        this.dangChon = ct.phieu;
        if (ct.phieu.trangThai !== TrangThaiPhieuXuat.ChoDuyet) this.thaoTac = 'xem';
        else if (this.thaoTac === 'sua' && phienBanCu !== ct.phienBan) {
          this.DienChiTiet(ct);
          this.TaiLuaChon();
        }
      },
      error: () => {},
    });
  }

  private DienChiTiet(ct: ChiTietXuat): void {
    this.chiTiet = ct;
    this.dangChon = ct.phieu;
    this.loai = ct.phieu.loaiLyDoXuat;
    this.form = {
      loaiLyDoXuat: this.loai, lyDoChiTiet: ct.lyDoChiTiet ?? '', ghiChu: ct.ghiChu ?? '',
      chiTiet: ct.chiTiet.map(({ sanPhamId, soLuong, ghiChu }) => ({ sanPhamId, soLuong, ghiChu })),
    };
  }

  private DongTrong(): DongXuat { return { sanPhamId: null, soLuong: 1, ghiChu: '' }; }
}
