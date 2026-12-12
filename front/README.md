# Cliente Angular de inventario

Requiere Angular 21 y Node.js 22.12+ de la rama 22, o Node.js 24. Abre esta carpeta en VS Code.

1. Levanta la API en http://localhost:5080 siguiendo el [README de Inventario.Api](../back/README.md). Crea un usuario en la base antes de iniciar sesión.
2. Ejecuta `npm.cmd ci` y `npm.cmd start` desde esta carpeta.
3. Abre [Inventario](http://localhost:4200) e inicia sesión con tu usuario.

El cliente lee la URL de la API desde `public/config.json`. Para producción, ajusta la URL del archivo publicado y configura el origen HTTPS correspondiente en CORS del servidor. El JWT se guarda en la sesión de la pestaña y se envía solo a la API configurada. Si vence o la API devuelve 401, se cierra la sesión.

`npm.cmd run build` compila el cliente en `dist/inventario-cliente/browser`.

npm.cmd start guarda la salida del servidor Angular en ../../logs/front/angular.log y sus errores en angular-error.log. Los mensajes de la aplicación se consultan en la consola del navegador.
