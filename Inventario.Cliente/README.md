# Cliente Angular de inventario

Requiere Angular 21 y Node.js 22.12+ de la rama 22, o Node.js 24. Abre esta carpeta en VS Code.

1. Levanta la API en http://localhost:5080 siguiendo el [README de Inventario.Api](../Inventario.Api/README.md). Crea un usuario en la base antes de iniciar sesión.
2. Ejecuta `npm.cmd ci` y `npm.cmd start` desde esta carpeta.
3. Abre [Inventario](http://localhost:4200) e inicia sesión con tu usuario.

El cliente lee la URL de la API desde `public/config.json`. Para producción, ajusta la URL del archivo publicado y configura el origen HTTPS correspondiente en CORS del servidor. El JWT se guarda en la sesión de la pestaña y se envía solo a la API configurada. Si vence o la API devuelve 401, se cierra la sesión.

`npm.cmd run build` compila el cliente en `dist/inventario-cliente/browser`.

## Node.js portátil en este equipo

Si `node --version` no se reconoce, desde la terminal PowerShell de VS Code con esta carpeta abierta, activa el runtime que se descargó para la prueba local:

```powershell
$nodeLocal = Get-ChildItem ..\..\work -Directory -Filter 'node-v22*-win-x64' | Select-Object -First 1
if ($nodeLocal) { $env:Path = "$($nodeLocal.FullName);$env:Path" }
node --version
```
