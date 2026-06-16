import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { NotificationService } from '../services/notification.service';

/**
 * Manejo centralizado de errores HTTP. Traduce los códigos de la API a
 * mensajes amigables y los muestra como notificación, luego re-lanza el error
 * para que el componente pueda reaccionar (ej. estado de error en la vista).
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notifications = inject(NotificationService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      notifications.error(toFriendlyMessage(error));
      return throwError(() => error);
    })
  );
};

function toFriendlyMessage(error: HttpErrorResponse): string {
  // Errores de validación del backend: { errors: { campo: [mensajes] } }
  const apiErrors = error.error?.errors as Record<string, string[]> | undefined;
  if (error.status === 400 && apiErrors) {
    const first = Object.values(apiErrors)[0]?.[0];
    return first ?? 'Datos inválidos. Revisa el formulario.';
  }

  switch (error.status) {
    case 0:   return 'No se pudo conectar con el servidor. ¿Está corriendo la API?';
    case 400: return error.error?.detail ?? 'Solicitud inválida.';
    case 404: return error.error?.detail ?? 'El recurso solicitado no existe.';
    case 409: return error.error?.detail ?? 'La operación entra en conflicto con el estado actual.';
    case 500: return 'Ocurrió un error inesperado en el servidor.';
    default:  return `Error inesperado (HTTP ${error.status}).`;
  }
}
