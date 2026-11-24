import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subject, catchError, finalize, of, switchMap } from 'rxjs';
import { Auth } from '../../core/services/auth';
import {
  BoLocTaiKhoan, DanhSachTaiKhoan, TaiKhoan, TaiKhoanService,
  ThongBaoLoiTaiKhoan, matKhauHopLe, vaiTroTaiKhoan,
} from '../../core/services/tai-khoan';

type ThaoTac = 'them' | 'xem' | 'sua' | 'khoa' | 'mo' | 'matKhau';

@Component({
  selector: 'app-quan-ly-tai-khoan',
  imports: [FormsModule],
  templateUrl: './quan-ly-tai-khoan.html',
})
export class QuanLyTaiKhoanComponent {
  private readonly _service = inject(TaiKhoanService);
  private readonly _auth = inject(Auth);
  private readonly _router = inject(Router);
  private readonly _destroy = inject(DestroyRef);
  private readonly _taiDanhSach = new Subject<BoLocTaiKhoan>();
  private readonly _hopThoai = viewChild.required<ElementRef<HTMLDialogElement>>('hopThoai');

  readonly vaiTro = vaiTroTaiKhoan;
  readonly danhSach = signal<DanhSachTaiKhoan | null>(null);
  readonly dangTai = signal(true);
  readonly dangGui = signal(false);
  readonly dangTaiChiTiet = signal(false);
  readonly loi = signal('');
  readonly loiHopThoai = signal('');
  readonly thongBao = signal('');
  thaoTac: ThaoTac = 'them';
  dangChon: TaiKhoan | null = null;
  boLoc: BoLocTaiKhoan = { timKiem: '', vaiTro: '', trangThai: '', trang: 1, kichThuoc: 10 };
  form = { tenDangNhap: '', hoTen: '', email: '', soDienThoai: '', vaiTro: 0, matKhau: '', xacNhan: '' };

  constructor() {
    // Hủy yêu cầu danh sách cũ nếu đổi bộ lọc hoặc trang trước khi phản hồi về.
    this._taiDanhSach.pipe(
      switchMap(boLoc => this._service.LayDanhSach(boLoc).pipe(
        catchError((loi: unknown) => { this.loi.set(ThongBaoLoiTaiKhoan(loi)); return of(null); }),
      )),
      takeUntilDestroyed(this._destroy),
    ).subscribe(ds => {
      this.danhSach.set(ds);
      this.dangTai.set(false);
    });
    this.TaiDanhSach();
  }

  TaiDanhSach(trang = this.boLoc.trang): void {
    this.boLoc.trang = trang;
    this.loi.set('');
    this.dangTai.set(true);
    this._taiDanhSach.next({ ...this.boLoc, timKiem: this.boLoc.timKiem.trim() });
  }

  TenVaiTro(ma: string): string {
    return this.vaiTro.find(vaiTro => vaiTro.ma === ma)?.ten ?? ma;
  }

  MoHopThoai(thaoTac: ThaoTac, tk: TaiKhoan | null = null): void {
    this.thaoTac = thaoTac;
    this.dangChon = tk;
    this.loiHopThoai.set('');
    this.DienForm(tk);
    this._hopThoai().nativeElement.showModal();

    if (tk && (thaoTac === 'xem' || thaoTac === 'sua')) {
      this.dangTaiChiTiet.set(true);
      this._service.LayTheoId(tk.id).pipe(
        takeUntilDestroyed(this._destroy),
        finalize(() => this.dangTaiChiTiet.set(false)),
      ).subscribe({
        next: duLieu => { this.dangChon = duLieu; this.DienForm(duLieu); },
        error: loi => this.loiHopThoai.set(ThongBaoLoiTaiKhoan(loi)),
      });
    }
  }

  DongHopThoai(): void {
    this.form.matKhau = '';
    this.form.xacNhan = '';
    this._hopThoai().nativeElement.close();
  }

  Gui(): void {
    if (this.dangGui() || this.dangTaiChiTiet() || this.thaoTac === 'xem') return;

    const { tenDangNhap, hoTen, email, soDienThoai, vaiTro, matKhau, xacNhan } = this.form;
    if ((this.thaoTac === 'them' || this.thaoTac === 'matKhau')
        && (!matKhauHopLe(matKhau) || matKhau !== xacNhan)) {
      this.loiHopThoai.set('Mật khẩu phải đúng quy tắc và khớp với xác nhận.');
      return;
    }

    const hoSo = { hoTen: hoTen.trim(), email: email.trim(), soDienThoai: soDienThoai.trim(), vaiTro };
    if ((this.thaoTac === 'them' || this.thaoTac === 'sua')
        && (!hoSo.hoTen || !hoSo.email || !hoSo.soDienThoai || (this.thaoTac === 'them' && !tenDangNhap.trim()))) {
      this.loiHopThoai.set('Vui lòng nhập đủ thông tin tài khoản.');
      return;
    }

    let yeuCau: Observable<TaiKhoan>;
    const id = this.dangChon?.id;
    switch (this.thaoTac) {
      case 'them': yeuCau = this._service.Tao({ ...hoSo, tenDangNhap: tenDangNhap.trim(), matKhau }); break;
      case 'sua': yeuCau = this._service.CapNhat(id!, hoSo); break;
      case 'khoa': yeuCau = this._service.DoiTrangThai(id!, false); break;
      case 'mo': yeuCau = this._service.DoiTrangThai(id!, true); break;
      case 'matKhau': yeuCau = this._service.DatLaiMatKhau(id!, matKhau); break;
    }

    this.dangGui.set(true);
    this.loiHopThoai.set('');
    this.thongBao.set('');
    yeuCau.pipe(takeUntilDestroyed(this._destroy), finalize(() => this.dangGui.set(false))).subscribe({
      next: tk => {
        this.DongHopThoai();
        const phien = this._auth.phien();
        if (tk.id === phien?.id && tk.vaiTro !== phien.vaiTro) {
          this._auth.DangXuat();
          void this._router.navigate(['/login']);
          return;
        }
        if (tk.id === phien?.id) this._auth.CapNhatHoSo(tk);
        this.thongBao.set('Đã lưu thay đổi tài khoản.');
        this.TaiDanhSach(1);
      },
      error: loi => this.loiHopThoai.set(ThongBaoLoiTaiKhoan(loi)),
    });
  }

  private DienForm(tk: TaiKhoan | null): void {
    this.form = {
      tenDangNhap: tk?.tenDangNhap ?? '', hoTen: tk?.hoTen ?? '', email: tk?.email ?? '',
      soDienThoai: tk?.soDienThoai ?? '', vaiTro: this.vaiTro.find(vaiTro => vaiTro.ma === tk?.vaiTro)?.id ?? 0,
      matKhau: '', xacNhan: '',
    };
  }
}
