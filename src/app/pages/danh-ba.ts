import { DatePipe } from '@angular/common';
import { Component, DestroyRef, ElementRef, OnInit, computed, inject, input, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Observable, Subject, catchError, finalize, of, switchMap } from 'rxjs';
import { Auth } from '../core/services/auth';
import {
  BoLocDanhBa, DanhBaApi, LoaiDanhBa, MucDanhBa, ThongBaoLoiDanhBa, ThongTinDanhBa, TrangDanhBa,
} from '../core/services/danh-ba';

type ThaoTac = 'them' | 'xem' | 'sua' | 'trangThai';
type TruongThem = { khoa: 'moTa' | 'maSoThue' | 'soDienThoai' | 'email' | 'diaChi' | 'nguoiLienHe';
  nhan: string; dai: number; kieu?: 'email' | 'tel' };

const THONG_TIN = {
  categories: { tieuDe: 'Quản lý danh mục', ten: 'danh mục', ma: 100, daiTen: 200 },
  units: { tieuDe: 'Quản lý đơn vị tính', ten: 'đơn vị tính', ma: 100, daiTen: 200 },
  suppliers: { tieuDe: 'Quản lý nhà cung cấp', ten: 'nhà cung cấp', ma: 50, daiTen: 150 },
};

const TRUONG_THEM: Record<LoaiDanhBa, TruongThem[]> = {
  categories: [{ khoa: 'moTa', nhan: 'Mô tả', dai: 1000 }],
  units: [],
  suppliers: [
    { khoa: 'maSoThue', nhan: 'Mã số thuế', dai: 20 },
    { khoa: 'nguoiLienHe', nhan: 'Người liên hệ', dai: 100 },
    { khoa: 'soDienThoai', nhan: 'Số điện thoại', dai: 20, kieu: 'tel' },
    { khoa: 'email', nhan: 'Email', dai: 100, kieu: 'email' },
    { khoa: 'diaChi', nhan: 'Địa chỉ', dai: 250 },
  ],
};

@Component({
  selector: 'app-danh-ba',
  imports: [FormsModule, DatePipe],
  templateUrl: './danh-ba.html',
})
export class DanhBaComponent implements OnInit {
  private readonly _api = inject(DanhBaApi);
  private readonly _auth = inject(Auth);
  private readonly _destroy = inject(DestroyRef);
  private readonly _yeuCauTai = new Subject<BoLocDanhBa>();
  private readonly _hopThoai = viewChild.required<ElementRef<HTMLDialogElement>>('hopThoai');

  readonly loai = input.required<LoaiDanhBa>();
  readonly hienThi = computed(() => THONG_TIN[this.loai()]);
  readonly truongThem = computed(() => TRUONG_THEM[this.loai()]);
  readonly coQuyenGhi = computed(() => {
    const vaiTro = this._auth.phien()?.vaiTro;
    return vaiTro === 'Admin' || vaiTro === 'ThuKho';
  });
  readonly ketQua = signal<TrangDanhBa | null>(null);
  readonly dangTai = signal(true);
  readonly dangXuLy = signal(false);
  readonly loiTai = signal('');
  readonly loiHopThoai = signal('');
  readonly thongBao = signal('');
  boLoc: BoLocDanhBa = { timKiem: '', trangThai: '', trang: 1, kichThuoc: 10 };
  thaoTac: ThaoTac = 'them';
  dangChon: MucDanhBa | null = null;
  form = this.FormTu();

  ngOnInit(): void {
    // Bộ lọc mới hủy yêu cầu cũ để trang đang hiển thị luôn khớp kết quả.
    this._yeuCauTai.pipe(
      switchMap(boLoc => this._api.LayDanhSach(this.loai(), boLoc).pipe(
        catchError((loi: unknown) => { this.loiTai.set(ThongBaoLoiDanhBa(loi)); return of(null); }),
      )),
      takeUntilDestroyed(this._destroy),
    ).subscribe(duLieu => {
      this.ketQua.set(duLieu);
      this.dangTai.set(false);
    });
    this.Tai();
  }

  Tai(trang = this.boLoc.trang): void {
    this.boLoc.trang = trang;
    this.loiTai.set('');
    this.dangTai.set(true);
    this._yeuCauTai.next({ ...this.boLoc });
  }

  NhanTrangThai(trangThai: boolean): string {
    return this.loai() === 'suppliers'
      ? (trangThai ? 'Đang hợp tác' : 'Ngừng hợp tác')
      : (trangThai ? 'Đang hoạt động' : 'Ngừng hoạt động');
  }

  NhanDoiTrangThai(muc: MucDanhBa): string {
    if (this.loai() === 'suppliers') return muc.trangThai ? 'Ngừng hợp tác' : 'Khôi phục hợp tác';
    return muc.trangThai ? 'Ngừng hoạt động' : 'Khôi phục hoạt động';
  }

  Mo(thaoTac: ThaoTac, muc?: MucDanhBa): void {
    if (thaoTac !== 'xem' && !this.coQuyenGhi()) return;
    this.thaoTac = thaoTac;
    this.dangChon = muc ?? null;
    this.form = this.FormTu(muc);
    this.loiHopThoai.set('');
    this._hopThoai().nativeElement.showModal();
    if (!muc || (thaoTac !== 'xem' && thaoTac !== 'sua')) return;

    this.dangXuLy.set(true);
    this._api.LayTheoId(this.loai(), muc.id).pipe(
      takeUntilDestroyed(this._destroy),
      finalize(() => this.dangXuLy.set(false)),
    ).subscribe({
      next: duLieu => { this.dangChon = duLieu; this.form = this.FormTu(duLieu); },
      error: loi => { this.thaoTac = 'xem'; this.dangChon = null; this.loiHopThoai.set(ThongBaoLoiDanhBa(loi)); },
    });
  }

  Dong(): void {
    this._hopThoai().nativeElement.close();
  }

  Luu(): void {
    if (this.dangXuLy() || !this.coQuyenGhi() || this.thaoTac === 'xem') return;
    const { ma, ten } = this.form;
    const yeuCau: ThongTinDanhBa = { ten: ten.trim() };
    if (this.thaoTac !== 'trangThai' && (!yeuCau.ten || (this.thaoTac === 'them' && !ma.trim()))) {
      this.loiHopThoai.set('Vui lòng nhập mã và tên.');
      return;
    }

    for (const truong of this.truongThem()) {
      yeuCau[truong.khoa] = this.form[truong.khoa].trim() || null;
    }

    let thayDoi: Observable<MucDanhBa>;
    if (this.thaoTac === 'them') {
      thayDoi = this._api.Tao(this.loai(), { ...yeuCau, ma: ma.trim() });
    } else {
      const muc = this.dangChon;
      if (!muc) return;
      thayDoi = this.thaoTac === 'sua'
        ? this._api.CapNhat(this.loai(), muc.id, yeuCau)
        : this._api.ThayDoiTrangThai(this.loai(), muc.id, !muc.trangThai);
    }

    this.loiHopThoai.set('');
    this.thongBao.set('');
    this.dangXuLy.set(true);
    thayDoi.pipe(takeUntilDestroyed(this._destroy), finalize(() => this.dangXuLy.set(false))).subscribe({
      next: () => {
        this.Dong();
        this.thongBao.set('Đã lưu thay đổi.');
        this.Tai(1);
      },
      error: loi => this.loiHopThoai.set(ThongBaoLoiDanhBa(loi)),
    });
  }

  private FormTu(muc?: MucDanhBa) {
    return {
      ma: muc?.ma ?? '', ten: muc?.ten ?? '', moTa: muc?.moTa ?? '', maSoThue: muc?.maSoThue ?? '',
      soDienThoai: muc?.soDienThoai ?? '', email: muc?.email ?? '', diaChi: muc?.diaChi ?? '',
      nguoiLienHe: muc?.nguoiLienHe ?? '',
    };
  }
}
