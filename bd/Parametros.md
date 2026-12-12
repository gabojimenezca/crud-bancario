# Parámetros de validación

En instalaciones existentes, ejecuta [CrearParametros.sql](CrearParametros.sql) en ChallengeInventario antes de iniciar la API actualizada. La instalación desde cero ya crea la tabla. El script de actualización conserva los valores que ya estén configurados.

```sql
SELECT * FROM dbo.Parametros;

UPDATE dbo.Parametros
SET LongitudPassword = 120, Stock = 10000
WHERE Id = 1;
```

La API lee esta fila al validar cada petición de creación o modificación y al validar el login. Cada columna guarda un solo valor de referencia. Los campos obligatorios se validan por separado. Los cambios se aplican a nuevas peticiones y no alteran registros existentes. Los límites que protege SQL Server en las columnas y restricciones siguen vigentes.
