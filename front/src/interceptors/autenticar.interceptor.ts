import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { API_URL } from '../services/inventario-api.service';
import { Sesion } from '../services/sesion.service';

export const autenticar: HttpInterceptorFn = (request, next) => {
  const url = inject(API_URL);
  const sesion = inject(Sesion);
  const token = sesion.actual()?.token;
  if (!token || !request.url.startsWith(url + '/') || request.url === url + '/auth/login') {
    return next(request);
  }
  return next(request.clone({ setHeaders: { Authorization: 'Bearer ' + token } })).pipe(
    catchError(error => {
      if (error instanceof HttpErrorResponse && error.status === 401 && sesion.actual()?.token === token) {
        sesion.cerrar();
      }
      return throwError(() => error);
    }),
  );
};
