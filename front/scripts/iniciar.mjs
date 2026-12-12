import { spawn } from 'node:child_process';
import { createWriteStream, mkdirSync } from 'node:fs';
import { pipeline } from 'node:stream/promises';
import { fileURLToPath } from 'node:url';

const proyecto = fileURLToPath(new URL('../', import.meta.url));
const carpetaLogs = new URL('../../../logs/front/', import.meta.url);
mkdirSync(carpetaLogs, { recursive: true });

const angular = spawn(process.execPath, [
  fileURLToPath(new URL('../node_modules/@angular/cli/bin/ng.js', import.meta.url)),
  'serve', '--host', 'localhost', '--port', '4200', ...process.argv.slice(2),
], { cwd: proyecto, stdio: ['inherit', 'pipe', 'pipe'] });

const salida = createWriteStream(new URL('angular.log', carpetaLogs), { flags: 'a' });
const errores = createWriteStream(new URL('angular-error.log', carpetaLogs), { flags: 'a' });
angular.stdout.pipe(process.stdout, { end: false });
angular.stderr.pipe(process.stderr, { end: false });

const salidaGuardada = pipeline(angular.stdout, salida);
const erroresGuardados = pipeline(angular.stderr, errores);
const cierre = new Promise((resolve, reject) => {
  angular.once('close', (code, signal) => resolve(code ?? (signal === 'SIGINT' ? 130 : 1)));
  angular.once('error', reject);
});

const detener = () => {
  if (angular.exitCode === null && angular.signalCode === null) angular.kill();
};
process.once('SIGINT', detener);
process.once('SIGTERM', detener);

try {
  const [codigo] = await Promise.all([cierre, salidaGuardada, erroresGuardados]);
  process.exitCode = codigo;
} catch (error) {
  detener();
  console.error(error.message);
  process.exitCode = 1;
} finally {
  process.removeListener('SIGINT', detener);
  process.removeListener('SIGTERM', detener);
}
