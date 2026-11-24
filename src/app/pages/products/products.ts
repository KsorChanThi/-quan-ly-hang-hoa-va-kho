import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, OnInit, computed, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Observable, Subject, catchError, expand, finalize, forkJoin, of, reduce, switchMap } from 'rxjs';
import { Auth } from '../../core/services/auth';
import { DanhBaApi, LoaiDanhBa, LuaChonDanhBa, MucDanhBa, ThongBaoLoiDanhBa } from '../../core/services/danh-ba';
import { BoLocSanPham, SanPham, SanPhamApi, ThongTinSanPham, TrangSanPham, TrangThaiSanPham } from '../../core/services/san-pham';

type ThaoTac = 'them' | 'sua' | 'xem' | 'trangThai' | 'anh';
type LoaiLuaChon = Extract<LoaiDanhBa, 'categories' | 'units'>;
type TruongSanPham = 'ma' | 'ten' | 'idDanhMuc' | 'idDonViTinh' | 'giaNhap' | 'giaBan' | 'tonKhoToiThieu' | 'moTa';

interface TrangThaiLuaChon {
  danhSach: LuaChonDanhBa[];
  dangTai: boolean;
  loi: string;
}

const cacTruong: TruongSanPham[] = ['ma', 'ten', 'idDanhMuc', 'idDonViTinh', 'giaNhap', 'giaBan', 'tonKhoToiThieu', 'moTa'];

function TrangThaiBanDau(): TrangThaiLuaChon {
  return { danhSach: [], dangTai: false, loi: '' };
}

const nhanTrangThai: Record<TrangThaiSanPham, string> = {
  [TrangThaiSanPham.BanNhap]: 'Bản nháp',
  [TrangThaiSanPham.DangKinhDoanh]: 'Đang kinh doanh',
  [TrangThaiSanPham.TamNgung]: 'Tạm ngưng',
  [TrangThaiSanPham.DaNgungKinhDoanh]: 'Đã ngừng kinh doanh',
};

@Component({
  selector: 'app-products',
  imports: [FormsModule, DecimalPipe, DatePipe],
  templateUrl: './products.html',
})
export class ProductsComponent implements OnInit {
  private readonly _sanPham = inject(SanPhamApi);
  private readonly _danhBa = inject(DanhBaApi);
  private readonly _auth = inject(Auth);
  private readonly _destroy = inject(DestroyRef);
  private readonly _tai = new Subject<BoLocSanPham>();
  private readonly _hopThoai = viewChild.required<ElementRef<HTMLDialogElement>>('hopThoai');

  readonly nhanTrangThai = nhanTrangThai;
  readonly cacTrangThai = [
    TrangThaiSanPham.BanNhap, TrangThaiSanPham.DangKinhDoanh,
    TrangThaiSanPham.TamNgung, TrangThaiSanPham.DaNgungKinhDoanh,
  ];
  readonly coQuyenGhi = computed(() => {
    const vaiTro = this._auth.phien()?.vaiTro;
    return vaiTro === 'Admin' || vaiTro === 'ThuKho';
  });

  readonly ketQua = signal<TrangSanPham | null>(null);
  readonly danhMuc = signal<MucDanhBa[]>([]);
  readonly donVi = signal<MucDanhBa[]>([]);
  readonly dangTai = signal(true);
  readonly dangGui = signal(false);
  readonly loi = signal('');
  readonly loiLuaChon = signal('');
  readonly loiHopThoai = signal('');
  readonly luaChonForm = signal<Record<LoaiLuaChon, TrangThaiLuaChon>>({
    categories: TrangThaiBanDau(), units: TrangThaiBanDau(),
  });
  readonly dangTaoNhanh = signal(false);
  readonly loiTaoNhanh = signal('');
  readonly loiTaoNhanhTheoTruong = signal<Partial<Record<'ma' | 'ten', string>>>({});
  readonly mucTaoNhanh = signal<LoaiLuaChon | null>(null);
  readonly nhanMuc = { categories: 'danh mục', units: 'đơn vị tính' };
  taoNhanh = { ma: '', ten: '' };
  private readonly _daCham = signal<Partial<Record<TruongSanPham, boolean>>>({});
  private readonly _daGuiForm = signal(false);
  private readonly _loiTuApi = signal<Partial<Record<TruongSanPham, string>>>({});
  private readonly _phienBanLuaChon: Record<LoaiLuaChon, number> = { categories: 0, units: 0 };
  readonly thongBao = signal('');
  readonly anhXem = signal<string | null>(null);
  readonly tepAnh = signal<File | null>(null);

  boLoc: BoLocSanPham = { timKiem: '', idDanhMuc: null, idDonViTinh: null, trangThai: null, trang: 1, kichThuoc: 10 };
  thaoTac: ThaoTac = 'them';
  dangChon: SanPham | null = null;
  trangThaiMoi: TrangThaiSanPham | null = null;
  form = this.FormTu();

  ngOnInit(): void {
    this._destroy.onDestroy(() => this.DonAnhXem());
    this._tai.pipe(
      switchMap(loc => this._sanPham.LayDanhSach(loc).pipe(
        catchError((loi: unknown) => { this.loi.set(ThongBaoLoiDanhBa(loi)); return of(null); }),
      )),
      takeUntilDestroyed(this._destroy),
    ).subscribe(ds => { this.ketQua.set(ds); this.dangTai.set(false); });

    this.TaiDanhSach();
    this.TaiLuaChon();
  }

  TaiDanhSach(trang = this.boLoc.trang): void {
    this.boLoc.trang = trang;
    this.loi.set('');
    this.dangTai.set(true);
    this._tai.next({ ...this.boLoc });
  }

  TaiLuaChon(): void {
    this.loiLuaChon.set('');
    forkJoin({
      danhMuc: this.TatCaLuaChon('categories'),
      donVi: this.TatCaLuaChon('units'),
    }).pipe(takeUntilDestroyed(this._destroy)).subscribe({
      next: ({ danhMuc, donVi }) => { this.danhMuc.set(danhMuc); this.donVi.set(donVi); },
      error: loi => this.loiLuaChon.set(ThongBaoLoiDanhBa(loi)),
    });
  }

  TaiMucForm(loai: LoaiLuaChon): void {
    const phienBan = ++this._phienBanLuaChon[loai];
    this.GanTrangThaiLuaChon(loai, { ...this.luaChonForm()[loai], dangTai: true, loi: '' });
    this._danhBa.LayDangHoatDong(loai).pipe(takeUntilDestroyed(this._destroy)).subscribe({
      next: danhSach => {
        if (phienBan === this._phienBanLuaChon[loai])
          this.GanTrangThaiLuaChon(loai, { danhSach, dangTai: false, loi: '' });
      },
      error: (loi: unknown) => {
        if (phienBan === this._phienBanLuaChon[loai])
          this.GanTrangThaiLuaChon(loai, { danhSach: [], dangTai: false, loi: ThongBaoLoiDanhBa(loi) });
      },
    });
  }

  private GanTrangThaiLuaChon(loai: LoaiLuaChon, trangThai: TrangThaiLuaChon): void {
    this.luaChonForm.update(hienTai => ({ ...hienTai, [loai]: trangThai }));
  }

  CoLuaChon(loai: LoaiLuaChon, id: number): boolean {
    return this.luaChonForm()[loai].danhSach.some(muc => muc.id === id);
  }

  MoTaoNhanh(loai: LoaiLuaChon): void {
    if (!this.coQuyenGhi() || this.dangGui() || this.dangTaoNhanh()) return;
    this.taoNhanh = { ma: '', ten: '' };
    this.loiTaoNhanhTheoTruong.set({});
    this.loiTaoNhanh.set('');
    this.mucTaoNhanh.set(loai);
  }

  TaoMucNhanh(): void {
    const loai = this.mucTaoNhanh();
    if (!loai || !this.coQuyenGhi() || this.dangTaoNhanh() || this.dangGui()) return;
    const ma = this.taoNhanh.ma.trim(), ten = this.taoNhanh.ten.trim();
    const loi = {
      ma: ma.length > 100 || !ma ? 'Nhập mã từ 1 đến 100 ký tự.' : '',
      ten: ten.length > 200 || !ten ? 'Nhập tên từ 1 đến 200 ký tự.' : '',
    };
    this.loiTaoNhanhTheoTruong.set(loi);
    this.loiTaoNhanh.set('');
    if (loi.ma || loi.ten) return;

    this.dangTaoNhanh.set(true);
    this._danhBa.Tao(loai, { ma, ten }).pipe(
      takeUntilDestroyed(this._destroy), finalize(() => this.dangTaoNhanh.set(false)),
    ).subscribe({
      next: muc => {
        // Chỉ thay liên kết vừa tạo; giữ nguyên các trường còn lại của sản phẩm.
        const truong = loai === 'categories' ? 'idDanhMuc' : 'idDonViTinh';
        this.form[truong] = muc.id;
        this.SuaTruong(truong);
        this.mucTaoNhanh.set(null);
        this.TaiMucForm(loai);
        this.TaiLuaChon();
      },
      error: (loi: unknown) => {
        const maLoi = loi instanceof HttpErrorResponse ? loi.error?.code : null;
        const noiDung = ThongBaoLoiDanhBa(loi);
        if (maLoi === 'DUPLICATE_CODE') this.loiTaoNhanhTheoTruong.set({ ma: noiDung });
        else if (maLoi === 'DUPLICATE_NAME') this.loiTaoNhanhTheoTruong.set({ ten: noiDung });
        else this.loiTaoNhanh.set(noiDung);
      },
    });
  }

  ChamTruong(truong: TruongSanPham): void {
    this._daCham.update(ds => ({ ...ds, [truong]: true }));
  }

  SuaTruong(truong: TruongSanPham): void {
    if (this._loiTuApi()[truong]) this._loiTuApi.update(ds => ({ ...ds, [truong]: undefined }));
  }

  LoiTruong(truong: TruongSanPham): string {
    return this._loiTuApi()[truong]
      || (this._daGuiForm() || this._daCham()[truong] ? this.KiemTraTruong(truong) : '');
  }

  private KiemTraTruong(truong: TruongSanPham): string {
    const { ma, ten, giaNhap, giaBan, tonKhoToiThieu, moTa } = this.form;
    switch (truong) {
      case 'ma': return this.thaoTac === 'them' && (!ma.trim() || ma.trim().length > 50)
        ? 'Nhập mã sản phẩm từ 1 đến 50 ký tự.' : '';
      case 'ten': return !ten.trim() || ten.trim().length > 150 ? 'Nhập tên sản phẩm từ 1 đến 150 ký tự.' : '';
      case 'idDanhMuc': return this.KiemTraLienKet('categories', this.form.idDanhMuc, this.dangChon?.idDanhMuc);
      case 'idDonViTinh': return this.KiemTraLienKet('units', this.form.idDonViTinh, this.dangChon?.idDonViTinh);
      case 'giaNhap': return this.KiemTraGia(giaNhap, 'giá nhập');
      case 'giaBan': return this.KiemTraGia(giaBan, 'giá bán');
      case 'tonKhoToiThieu': return tonKhoToiThieu === null ? 'Nhập tồn tối thiểu.'
        : !Number.isInteger(tonKhoToiThieu) || tonKhoToiThieu < 0 || tonKhoToiThieu > 10000
          ? 'Tồn tối thiểu phải là số nguyên từ 0 đến 10.000.' : '';
      case 'moTa': return moTa.trim().length > 1000 ? 'Mô tả tối đa 1.000 ký tự.' : '';
    }
  }

  private KiemTraGia(gia: number | null, ten: string): string {
    if (gia === null) return 'Nhập ' + ten + '.';
    return !Number.isFinite(gia) || gia < 0 || gia >= 1e16 || Number(gia.toFixed(2)) !== gia
      ? 'Giá phải từ 0 đến 9.999.999.999.999.999,99 và có tối đa 2 chữ số thập phân.' : '';
  }

  private KiemTraLienKet(loai: LoaiLuaChon, id: number | null, idCu?: number): string {
    if (id !== null && id === idCu && this.thaoTac === 'sua') return '';
    const trangThai = this.luaChonForm()[loai];
    if (trangThai.dangTai || trangThai.loi) return ''; // Trạng thái tải có thông báo riêng ngay dưới dropdown.
    const ten = this.nhanMuc[loai];
    if (!id) return 'Chọn ' + ten + '.';
    return trangThai.danhSach.some(muc => muc.id === id) ? '' : 'Mục đã chọn không còn hoạt động. Hãy chọn ' + ten + ' khác.';
  }

  TrangThaiTiepTheo(sp: SanPham): TrangThaiSanPham[] {
    switch (sp.trangThai) {
      case TrangThaiSanPham.BanNhap:
      case TrangThaiSanPham.TamNgung:
        return [TrangThaiSanPham.DangKinhDoanh, TrangThaiSanPham.DaNgungKinhDoanh];
      case TrangThaiSanPham.DangKinhDoanh:
        return [TrangThaiSanPham.TamNgung, TrangThaiSanPham.DaNgungKinhDoanh];
      default: return [];
    }
  }

  Mo(thaoTac: ThaoTac, sp?: SanPham): void {
    if (thaoTac !== 'xem' && !this.coQuyenGhi()) return;
    this.thaoTac = thaoTac;
    this.dangChon = sp ?? null;
    this.form = this.FormTu(sp);
    this.trangThaiMoi = null;
    this.tepAnh.set(null);
    this.loiHopThoai.set('');
    this._daCham.set({});
    this._daGuiForm.set(false);
    this._loiTuApi.set({});
    this.mucTaoNhanh.set(null);
    if (thaoTac === 'them' || thaoTac === 'sua') {
      this.TaiMucForm('categories');
      this.TaiMucForm('units');
    }
    this.DonAnhXem();
    this._hopThoai().nativeElement.showModal();
    if (!sp) return;

    this.dangGui.set(true);
    this._sanPham.LayTheoId(sp.id).pipe(
      switchMap(hienTai => {
        this.dangChon = hienTai;
        this.form = this.FormTu(hienTai);
        if (!hienTai.hinhAnh || (thaoTac !== 'xem' && thaoTac !== 'anh')) return EMPTY;
        return this._sanPham.LayAnh(hienTai.id);
      }),
      takeUntilDestroyed(this._destroy),
      finalize(() => this.dangGui.set(false)),
    ).subscribe({
      next: anh => this.anhXem.set(URL.createObjectURL(anh)),
      error: loi => {
        this.loiHopThoai.set(ThongBaoLoiDanhBa(loi));
        if (thaoTac === 'sua' || thaoTac === 'trangThai') this.thaoTac = 'xem';
      },
    });
  }

  Dong(): void {
    this.DonAnhXem();
    this._hopThoai().nativeElement.close();
  }

  Luu(): void {
    if (!this.coQuyenGhi() || this.dangGui() || this.dangTaoNhanh() || this.mucTaoNhanh()) return;
    if (this.thaoTac === 'trangThai' && this.dangChon && this.trangThaiMoi !== null) {
      this.Ghi(this._sanPham.DoiTrangThai(this.dangChon.id, this.trangThaiMoi));
      return;
    }
    if (this.thaoTac === 'anh' && this.dangChon) {
      const tep = this.tepAnh();
      if (tep) this.Ghi(this._sanPham.TaiAnh(this.dangChon.id, tep));
      return;
    }
    if (this.thaoTac !== 'them' && this.thaoTac !== 'sua') return;

    const { ma, ten, idDanhMuc, idDonViTinh, giaNhap, giaBan, tonKhoToiThieu, moTa } = this.form;
    this._daGuiForm.set(true);
    this.loiHopThoai.set('');
    const luaChon = this.luaChonForm();
    if (luaChon.categories.dangTai || luaChon.units.dangTai
        || (luaChon.categories.loi && idDanhMuc !== this.dangChon?.idDanhMuc)
        || (luaChon.units.loi && idDonViTinh !== this.dangChon?.idDonViTinh)
        || cacTruong.some(truong => this.KiemTraTruong(truong))
        || idDanhMuc === null || idDonViTinh === null
        || giaNhap === null || giaBan === null || tonKhoToiThieu === null) return;
    const thongTin: ThongTinSanPham = {
      ten: ten.trim(), idDanhMuc, idDonViTinh, giaNhap, giaBan, tonKhoToiThieu, moTa: moTa.trim() || null,
    };
    if (this.thaoTac === 'them') this.Ghi(this._sanPham.Tao({ ...thongTin, ma: ma.trim() }));
    else if (this.dangChon) this.Ghi(this._sanPham.CapNhat(this.dangChon.id, thongTin));
  }

  ChonAnh(event: Event): void {
    const input = event.target as HTMLInputElement;
    const tep = input.files?.item(0) ?? null;
    this.tepAnh.set(null);
    this.loiHopThoai.set('');
    if (tep && (tep.size === 0 || tep.size > 5 * 1024 * 1024)) {
      this.loiHopThoai.set('Chọn ảnh tối đa 5 MB.');
      input.value = '';
      return;
    }
    this.tepAnh.set(tep);
  }

  XoaAnh(): void {
    if (this.coQuyenGhi() && this.dangChon?.hinhAnh && !this.dangGui()) {
      this.Ghi(this._sanPham.XoaAnh(this.dangChon.id));
    }
  }

  private TatCaLuaChon(loai: Extract<LoaiDanhBa, 'categories' | 'units'>) {
    const layTrang = (trang: number) => this._danhBa.LayDanhSach(loai, { timKiem: '', trangThai: '', trang, kichThuoc: 100 });
    return layTrang(1).pipe(
      expand(trang => trang.trang * trang.kichThuoc < trang.tongKetQua ? layTrang(trang.trang + 1) : EMPTY),
      reduce((ds, trang) => ds.concat(trang.duLieu), [] as MucDanhBa[]),
    );
  }

  private Ghi(yeuCau: Observable<SanPham>): void {
    this.loiHopThoai.set('');
    this.thongBao.set('');
    this.dangGui.set(true);
    yeuCau.pipe(takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false))).subscribe({
      next: () => { this.Dong(); this.thongBao.set('Đã lưu thay đổi sản phẩm.'); this.TaiDanhSach(1); },
      error: (loi: unknown) => this.XuLyLoiGhi(loi),
    });
  }

  private XuLyLoiGhi(loi: unknown): void {
    const maLoi = loi instanceof HttpErrorResponse ? loi.error?.code : null;
    const thongBao = ThongBaoLoiDanhBa(loi);
    if (this.thaoTac === 'them' || this.thaoTac === 'sua') {
      if (maLoi === 'DUPLICATE_CODE') {
        this._loiTuApi.set({ ma: thongBao });
        return;
      }
      if (maLoi === 'UNIT_IN_USE') {
        this._loiTuApi.set({ idDonViTinh: thongBao });
        return;
      }
      if (maLoi === 'INACTIVE_REFERENCE') {
        // Danh mục có thể đã đổi trạng thái ở phiên khác trong khi người dùng mở form.
        this.TaiMucForm('categories');
        this.TaiMucForm('units');
      }
    }
    this.loiHopThoai.set(thongBao);
  }

  private DonAnhXem(): void {
    const url = this.anhXem();
    if (url) URL.revokeObjectURL(url);
    this.anhXem.set(null);
  }

  private FormTu(sp?: SanPham) {
    return {
      ma: sp?.ma ?? '', ten: sp?.ten ?? '', idDanhMuc: sp?.idDanhMuc ?? null, idDonViTinh: sp?.idDonViTinh ?? null,
      giaNhap: sp?.giaNhap ?? 0 as number | null, giaBan: sp?.giaBan ?? 0 as number | null,
      tonKhoToiThieu: sp?.tonKhoToiThieu ?? 0 as number | null, moTa: sp?.moTa ?? '',
    };
  }
}
