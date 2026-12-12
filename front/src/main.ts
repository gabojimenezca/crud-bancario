import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './components/app.component';
import { API_URL } from './services/inventario-api.service';
import { autenticar } from './interceptors/autenticar.interceptor';

async function iniciar() {
  const respuesta = await fetch(new URL('config.json', document.baseURI));
  if (!respuesta.ok) throw new Error('No se encontró config.json.');
  const { apiUrl } = await respuesta.json();
  if (typeof apiUrl !== 'string' || !apiUrl) throw new Error('Configura apiUrl en config.json.');
  await bootstrapApplication(App, {
    providers: [
      { provide: API_URL, useValue: new URL(apiUrl, document.baseURI).href.replace(/\/$/, '') },
      provideHttpClient(withInterceptors([autenticar])),
    ],
  });
}

iniciar().catch(error => {
  console.error('Error al iniciar el cliente', error);
  const root = document.querySelector('app-root');
  if (root) root.textContent = 'No se pudo iniciar Inventario. Revisa la configuración del cliente.';
});
