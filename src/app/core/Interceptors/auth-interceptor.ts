import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Auth } from '../services/auth';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const apiUrl = environment.apiUrl.replace(/\/$/, '');
  if (!req.url.startsWith(`${apiUrl}/`) || req.url === `${apiUrl}/auth/login`) {
    return next(req);
  }

  const auth = inject(Auth);
  const router = inject(Router);
  const token = auth.LayPhien()?.token;
  if (!token) {
    return next(req);
  }

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    catchError((loi: unknown) => {
      // Yêu cầu của phiên cũ không được xóa phiên mới sau khi đổi mật khẩu.
      if (loi instanceof HttpErrorResponse && auth.phien()?.token === token) {
        if (loi.status === 401) {
          auth.DangXuat();
          void router.navigate(['/login']);
        } else if (loi.status === 403 && loi.error?.code === 'PASSWORD_CHANGE_REQUIRED') {
          auth.DanhDauDoiMatKhau();
          void router.navigate(['/doi-mat-khau']);
        }
      }
      return throwError(() => loi);
    }),
  );
};
