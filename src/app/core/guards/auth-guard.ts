import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Auth } from '../services/auth';

export const authGuard: CanActivateFn = route => {
  const phien = inject(Auth).LayPhien();
  const router = inject(Router);

  if (!phien) {
    return router.createUrlTree(['/login']);
  }

  const trangDoiMatKhau = route.data['doiMatKhau'] === true;
  if (phien.batBuocDoiMatKhau && !trangDoiMatKhau) {
    return router.createUrlTree(['/doi-mat-khau']);
  }
  if (!phien.batBuocDoiMatKhau && trangDoiMatKhau) {
    return router.createUrlTree(['/admin/dashboard']);
  }
  if (route.data['chiAdmin'] === true && phien.vaiTro !== 'Admin') {
    return router.createUrlTree(['/admin/dashboard']);
  }
  if (route.data['quanLyBaoCao'] === true && phien.vaiTro !== 'Admin' && phien.vaiTro !== 'ThuKho') {
    return router.createUrlTree(['/admin/dashboard']);
  }
  return true;
};
