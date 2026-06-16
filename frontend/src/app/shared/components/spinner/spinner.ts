import { Component, input } from '@angular/core';

/** Indicador de carga accesible. */
@Component({
  selector: 'app-spinner',
  template: `
    <div class="spinner-wrap" role="status" aria-live="polite">
      <span class="spinner" aria-hidden="true"></span>
      <span class="spinner-label">{{ label() }}</span>
    </div>
  `,
  styleUrl: './spinner.scss'
})
export class Spinner {
  readonly label = input('Cargando…');
}
