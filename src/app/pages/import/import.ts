import { ActivatedRoute } from '@angular/router';
import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, OnInit, afterNextRender, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { EMPTY, Observable, Subject, catchError, expand, finalize, forkJoin, of, reduce, switchMap } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { Auth } from '../../core/services/auth';
import { DanhBaApi, LuaChonDanhBa, ThongBaoLoiDanhBa } from '../../core/services/danh-ba';
import {
  BoLocNhap, ChiTietNhap, DongNhap, LoaiPhieuNhap, NoiDungNhap, PhieuNhap, PhieuNhapApi,
  TrangNhap, TrangThaiPhieuNhap,
} from '../../core/services/phieu-nhap';
import { LuaChonSanPham, SanPhamApi } from '../../core/services/san-pham';

type ThaoTac = 'them' | 'xem' | 'sua' | 'approve' | 'reject' | 'cancel';

@Component({
  selector: 'app-import',
  imports: [DatePipe, DecimalPipe, FormsModule],
  templateUrl: './import.html',
})
export class ImportComponent implements OnInit {
  private readonly _api = inject(PhieuNhapApi);
  private readonly _danhBa = inject(DanhBaApi);
  private readonly _sanPham = inject(SanPhamApi);
  private readonly _auth = inject(Auth);
  private readonly _destroy = inject(DestroyRef);
  private readonly _yeuCauTai = new Subject<BoLocNhap>();
  private readonly _hopThoai = viewChild.required<ElementRef<HTMLDialogElement>>('hopThoai');

  readonly loaiPhieu = LoaiPhieuNhap;
  readonly nhanLoai = { 0: 'Nhập nhà cung cấp', 1: 'Nhập đầu kỳ' };
  readonly nhanTrangThai = { 0: 'Chờ duyệt', 1: 'Đã duyệt', 2: 'Từ chối', 3: 'Đã hủy' };
  readonly trangThaiLoc = [0, 1, 2, 3] as const;
  readonly coQuyenXuLy = computed(() => {
    const vaiTro = this._auth.phien()?.vaiTro;
    return vaiTro === 'Admin' || vaiTro === 'ThuKho';
  });
  readonly ds = signal<TrangNhap | null>(null);
  readonly ncc = signal<LuaChonDanhBa[]>([]);
  readonly nccLoc = signal<LuaChonDanhBa[]>([]);
  readonly sanPham = signal<LuaChonSanPham[]>([]);
  readonly dangTai = signal(true);
  readonly dangGui = signal(false);
  readonly loi = signal('');
  readonly loiLoc = signal('');
  readonly loiHopThoai = signal('');
  readonly thongBao = signal('');

  boLoc: BoLocNhap = {
    timKiem: '', loaiPhieuNhap: null, trangThai: null, nhaCungCapId: null,
    tuNgay: '', denNgay: '', trang: 1, kichThuoc: 10,
  };
  thaoTac: ThaoTac = 'them';
  loai = LoaiPhieuNhap.NhapNcc;
  dangChon: PhieuNhap | null = null;
  chiTiet: ChiTietNhap | null = null;
  form: NoiDungNhap = { nhaCungCapId: null, ghiChu: '', chiTiet: [] };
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
    this.TaiDanhSachNhaCungCap();
  }

  Tai(trang = this.boLoc.trang): void {
    this.loi.set('');
    this.dangTai.set(true);
    this.boLoc.trang = trang;
    this._yeuCauTai.next({ ...this.boLoc });
  }

  TaiDanhSachNhaCungCap(): void {
    this.loiLoc.set('');
    const layTrang = (trang: number) =>
      this._danhBa.LayDanhSach('suppliers', { timKiem: '', trangThai: '', trang, kichThuoc: 100 });
    layTrang(1).pipe(
      expand(ds => ds.trang * ds.kichThuoc < ds.tongKetQua ? layTrang(ds.trang + 1) : EMPTY),
      reduce((muc, ds) => muc.concat(ds.duLieu), [] as LuaChonDanhBa[]),
      takeUntilDestroyed(this._destroy),
    ).subscribe({ next: ds => this.nccLoc.set(ds), error: loi => this.loiLoc.set(ThongBaoLoiDanhBa(loi)) });
  }

  SuaDuoc(pn: PhieuNhap): boolean {
    return pn.trangThai === TrangThaiPhieuNhap.ChoDuyet && pn.nguoiLap.id === this._auth.phien()?.id;
  }

  XuLyDuoc(pn: PhieuNhap): boolean {
    return pn.trangThai === TrangThaiPhieuNhap.ChoDuyet && this.coQuyenXuLy();
  }

  HuyDuoc(pn: PhieuNhap): boolean {
    return pn.trangThai === TrangThaiPhieuNhap.ChoDuyet
      && (this.coQuyenXuLy() || pn.nguoiLap.id === this._auth.phien()?.id);
  }

  Mo(thaoTac: ThaoTac, pn?: PhieuNhap, id = pn?.id): void {
    this.thaoTac = thaoTac;
    this.dangChon = pn ?? null;
    this.chiTiet = null;
    this.loiHopThoai.set('');
    this.lyDo = '';
    this.loai = LoaiPhieuNhap.NhapNcc;
    this.form = { nhaCungCapId: null, ghiChu: '', chiTiet: [this.DongTrong()] };
    this._hopThoai().nativeElement.showModal();

    if (thaoTac === 'them' || thaoTac === 'sua') {
      this.dangGui.set(true);
      forkJoin({
        ncc: this._danhBa.LayDangHoatDong('suppliers'),
        sanPham: this._sanPham.LayDangKinhDoanh(),
        chiTiet: pn ? this._api.LayTheoId(pn.id) : of(null),
      }).pipe(takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false))).subscribe({
        next: ({ ncc, sanPham, chiTiet }) => {
          this.ncc.set(ncc);
          this.sanPham.set(sanPham);
          if (!chiTiet) return;
          this.DienChiTiet(chiTiet);
          if (!this.SuaDuoc(chiTiet.phieu)) {
            this.thaoTac = 'xem';
            this.loiHopThoai.set('Phiếu không còn cho phép sửa.');
            this.Tai();
          }
        },
        error: loi => { this.thaoTac = 'xem'; this.loiHopThoai.set(ThongBaoLoiDanhBa(loi)); },
      });
      return;
    }

    if (!id) return;
    this.dangGui.set(true);
    this._api.LayTheoId(id).pipe(
      takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false)),
    ).subscribe({
      next: ct => {
        this.DienChiTiet(ct);
        if ((thaoTac === 'cancel' && !this.HuyDuoc(ct.phieu))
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

  LuaChonDong(dong: DongNhap): LuaChonSanPham[] {
    return this.sanPham().filter(sp => sp.id === dong.sanPhamId
      || !this.form.chiTiet.some(ct => ct !== dong && ct.sanPhamId === sp.id));
  }

  ThongTinDong(dong: DongNhap): LuaChonSanPham | undefined {
    return this.sanPham().find(sp => sp.id === dong.sanPhamId);
  }

  GioUtc(ngay: string | null): string | null {
    // SQL datetime2 lưu giờ UTC nhưng không lưu múi giờ trong JSON đọc từ EF.
    return ngay && !/(Z|[+-]\d{2}:\d{2})$/i.test(ngay) ? ngay + 'Z' : ngay;
  }

  ThanhTien(dong: DongNhap): number { return (dong.soLuong ?? 0) * (dong.donGia ?? 0); }

  TongDuKien(): number {
    return this.form.chiTiet.reduce((tong, dong) => tong + this.ThanhTien(dong), 0);
  }

  Luu(): void {
    if (this.dangGui()) return;
    if (this.thaoTac === 'them' || this.thaoTac === 'sua') {
      const nccId = this.loai === LoaiPhieuNhap.NhapNcc ? this.form.nhaCungCapId : null;
      const ids = new Set(this.form.chiTiet.map(dong => dong.sanPhamId));
      if ((this.loai === LoaiPhieuNhap.NhapNcc && !nccId) || !this.form.chiTiet.length
        || ids.size !== this.form.chiTiet.length || this.form.chiTiet.some(dong => !dong.sanPhamId
          || !Number.isInteger(dong.soLuong) || (dong.soLuong ?? 0) < 1 || (dong.soLuong ?? 0) > 2147483647
          || dong.donGia === null || !Number.isFinite(dong.donGia) || dong.donGia < 0)) {
        this.loiHopThoai.set('Chọn nhà cung cấp và các sản phẩm hợp lệ, mỗi sản phẩm một dòng.');
        return;
      }
      const duLieu: NoiDungNhap = { ...this.form, nhaCungCapId: nccId };
      if (this.thaoTac === 'them') this.Gui(this._api.Tao(this.loai, duLieu));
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

  private Gui(yeuCau: Observable<ChiTietNhap>): void {
    this.loiHopThoai.set('');
    this.thongBao.set('');
    this.dangGui.set(true);
    yeuCau.pipe(takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false))).subscribe({
      next: () => { this.Dong(); this.thongBao.set('Đã lưu thay đổi phiếu nhập.'); this.Tai(1); },
      error: (loi: unknown) => {
        this.loiHopThoai.set(ThongBaoLoiDanhBa(loi));
        if (loi instanceof HttpErrorResponse && loi.status === 409) {
          this.Tai();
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
        if (ct.phieu.trangThai !== TrangThaiPhieuNhap.ChoDuyet) this.thaoTac = 'xem';
        else if (this.thaoTac === 'sua' && phienBanCu !== ct.phienBan) this.DienChiTiet(ct);
      },
      error: () => {},
    });
  }

  private DienChiTiet(ct: ChiTietNhap): void {
    this.chiTiet = ct;
    this.dangChon = ct.phieu;
    this.loai = ct.phieu.loaiPhieuNhap;
    this.form = {
      nhaCungCapId: ct.phieu.nhaCungCap?.id ?? null, ghiChu: ct.ghiChu ?? '',
      chiTiet: ct.chiTiet.map(({ sanPhamId, soLuong, donGia, ghiChu }) => ({ sanPhamId, soLuong, donGia, ghiChu })),
    };
  }

  private DongTrong(): DongNhap { return { sanPhamId: null, soLuong: 1, donGia: 0, ghiChu: '' }; }
}
