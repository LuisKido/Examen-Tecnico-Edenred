import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { CurrentUserService } from '../services/current-user.service';

/** Agrega el header X-User a cada request (trazabilidad / stub de auth). */
export const xUserInterceptor: HttpInterceptorFn = (req, next) => {
  const currentUser = inject(CurrentUserService);
  const cloned = req.clone({ setHeaders: { 'X-User': currentUser.userId() } });
  return next(cloned);
};
