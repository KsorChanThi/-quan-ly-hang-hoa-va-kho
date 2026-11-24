import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { EMPTY, Observable, Subject, catchError, expand, finalize, of, reduce, switchMap, tap } from 'rxjs';
import { DanhBaApi, LuaChonDanhBa, ThongBaoLoiDanhBa } from '../../core/services/danh-ba';
import { BienDongKho, LocBienDong, LocTonKho, ThongKeTonKho, TonKho, TonKhoApi, TrangKho } from '../../core/services/ton-kho';

type ManHinh = 'ton' | 'canhBao' | 'lichSu' | 'chiTiet';

const nhanTon = ['Hết hàng', 'Tồn thấp', 'Đủ hàng', 'Dữ liệu bất thường'] as const;
const nhanSanPham = ['Bản nháp', 'Đang kinh doanh', 'Tạm ngưng', 'Đã ngừng kinh doanh'] as const;
const nhanLoi = ['Thiếu bản ghi tồn kho', 'Số lượng tồn âm', 'Ngưỡng tồn không hợp lệ'] as const;
const mau = ['text-bg-danger', 'text-bg-warning', 'text-bg-success', 'text-bg-secondary'] as const;

@Component({
  selector: 'app-inventory',
  imports: [FormsModule, RouterLink, DatePipe, NgTemplateOutlet],
  templateUrl: './inventory.html',
})
export class InventoryComponent implements OnInit {
  private readonly _api = inject(TonKhoApi);
  private readonly _danhBa = inject(DanhBaApi);
  private readonly _route = inject(ActivatedRoute);
  private readonly _destroy = inject(DestroyRef);
  private readonly _tai = new Subject<void>();
  private readonly _taiThongKe = new Subject<void>();
  private readonly _taiChiTiet = new Subject<number>();

  readonly nhanTon = nhanTon;
  readonly nhanSanPham = nhanSanPham;
  readonly nhanLoi = nhanLoi;
  readonly mau = mau;
  readonly loaiTon = [0, 1, 2, 3] as const;
  readonly loaiCanhBao = [0, 1] as const;
  readonly loaiKinhDoanh = [0, 1, 2, 3] as const;
  readonly manHinh = (this._route.snapshot.data['manHinh'] ?? 'ton') as ManHinh;
  readonly laLichSu = this.manHinh === 'lichSu' || this.manHinh === 'chiTiet';
  readonly dsTon = signal<TrangKho<TonKho> | null>(null);
  readonly dsLichSu = signal<TrangKho<BienDongKho> | null>(null);
  readonly chiTiet = signal<TonKho | null>(null);
  readonly thongKe = signal<ThongKeTonKho | null>(null);
  readonly danhMuc = signal<LuaChonDanhBa[]>([]);
  readonly dangTai = signal(true);
  readonly dangTaiThongKe = signal(false);
  readonly dangTaiChiTiet = signal(false);
  readonly loi = signal('');
  readonly loiThongKe = signal('');
  readonly loiChiTiet = signal('');
  readonly loiDanhMuc = signal('');
  idSanPham: number | undefined;
  locTon: LocTonKho = { timKiem: '', idDanhMuc: null, trangThai: null, tinhTrang: null, trang: 1, kichThuoc: 10 };
  locLichSu: LocBienDong = {
    timKiem: '', sanPhamId: null, maChungTu: '', loaiBienDong: null, nguoiThucHienId: null,
    tuNgay: '', denNgay: '', trang: 1, kichThuoc: 10,
  };

  ngOnInit(): void {
    // Hủy truy vấn cũ khi đổi bộ lọc, trang hoặc sản phẩm để dữ liệu cũ không ghi đè kết quả mới.
    this._tai.pipe(switchMap(() => this.LayTrang()), takeUntilDestroyed(this._destroy)).subscribe();
    this.ThietLapThongTinBoSung();

    if (this.manHinh === 'chiTiet') {
      this._route.paramMap.pipe(takeUntilDestroyed(this._destroy)).subscribe(params => {
        this.idSanPham = Number(params.get('productId'));
        this.LamMoi(1);
      });
    } else {
      if (!this.laLichSu) this.TaiDanhMuc();
      this.LamMoi(1);
    }
  }

  LamMoi(trang = this.laLichSu ? this.locLichSu.trang : this.locTon.trang): void {
    this.TaiTrang(trang);
    if (this.manHinh === 'chiTiet' && this.idSanPham !== undefined) this._taiChiTiet.next(this.idSanPham);
    if (!this.laLichSu) this._taiThongKe.next();
  }

  TaiTrang(trang = 1): void {
    if (this.laLichSu) this.locLichSu.trang = trang;
    else this.locTon.trang = trang;
    this._tai.next();
  }

  TaiDanhMuc(): void {
    const lay = (trang: number) =>
      this._danhBa.LayDanhSach('categories', { timKiem: '', trangThai: '', trang, kichThuoc: 100 });
    this.loiDanhMuc.set('');
    lay(1).pipe(
      expand(ds => ds.trang * ds.kichThuoc < ds.tongKetQua ? lay(ds.trang + 1) : EMPTY),
      reduce((ds, trang) => ds.concat(trang.duLieu), [] as LuaChonDanhBa[]),
      takeUntilDestroyed(this._destroy),
    ).subscribe({ next: ds => this.danhMuc.set(ds), error: loi => this.loiDanhMuc.set(ThongBaoLoiDanhBa(loi)) });
  }

  NhanBienDong(dong: BienDongKho): string {
    if (dong.loaiBienDong === 2) return 'Điều chỉnh';
    if (dong.loaiBienDong === 1) return 'Xuất kho';
    if (dong.chungTu?.loaiPhieuNhap === 1) return 'Nhập đầu kỳ';
    return dong.chungTu?.loaiPhieuNhap === 0 ? 'Nhập nhà cung cấp' : 'Nhập kho';
  }

  GioUtc(ngay: string | null): string | null {
    return ngay && !/(Z|[+-]\d{2}:\d{2})$/i.test(ngay) ? ngay + 'Z' : ngay;
  }

  private ThietLapThongTinBoSung(): void {
    this._taiThongKe.pipe(switchMap(() => {
      this.dangTaiThongKe.set(true);
      this.loiThongKe.set('');
      return this._api.LayThongKe().pipe(
        catchError(loi => { this.loiThongKe.set(ThongBaoLoiDanhBa(loi)); return of(null); }),
        finalize(() => this.dangTaiThongKe.set(false)),
      );
    }), takeUntilDestroyed(this._destroy)).subscribe(ds => this.thongKe.set(ds));

    this._taiChiTiet.pipe(switchMap(id => {
      this.dangTaiChiTiet.set(true);
      this.loiChiTiet.set('');
      this.chiTiet.set(null);
      return this._api.LayChiTiet(id).pipe(
        catchError(loi => { this.loiChiTiet.set(ThongBaoLoiDanhBa(loi)); return of(null); }),
        finalize(() => this.dangTaiChiTiet.set(false)),
      );
    }), takeUntilDestroyed(this._destroy)).subscribe(ds => this.chiTiet.set(ds));
  }

  private LayTrang() {
    this.dangTai.set(true);
    this.loi.set('');
    this.dsTon.set(null);
    this.dsLichSu.set(null);
    const truyVan: Observable<TrangKho<BienDongKho> | TrangKho<TonKho>> = this.laLichSu
      ? this._api.LayLichSu(this.locLichSu, this.idSanPham).pipe(tap(ds => this.dsLichSu.set(ds)))
      : (this.manHinh === 'canhBao' ? this._api.LayCanhBao(this.locTon) : this._api.LayTonKho(this.locTon))
          .pipe(tap(ds => this.dsTon.set(ds)));
    return truyVan.pipe(
      catchError(loi => { this.loi.set(ThongBaoLoiDanhBa(loi)); return EMPTY; }),
      finalize(() => this.dangTai.set(false)),
    );
  }
}
