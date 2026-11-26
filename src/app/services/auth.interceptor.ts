import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthService).token();
  const customerRoute = /^\/api\/(cart|payments|orders|b2b|accounting)(\/|\?|$)/.test(request.url);
  return next(token && customerRoute
    ? request.clone({ setHeaders: { Authorization: 'Bearer ' + token } })
    : request);
};
