# Parámetros de validación

En instalaciones existentes, ejecuta [CrearParametros.sql](CrearParametros.sql) en ChallengeInventario antes de iniciar la API actualizada. La instalación desde cero ya crea la tabla. El script de actualización conserva los valores que ya estén configurados.

```sql
SELECT * FROM dbo.Parametros;

UPDATE dbo.Parametros
SET PasswordMin = 14, StockMax = 10000
WHERE Id = 1;
```

La API lee esta fila al validar cada petición de creación o modificación y al validar el login. El mínimo de contraseña se aplica al registro y a la creación por consola. Los cambios se aplican a nuevas peticiones y no alteran registros existentes. Los límites que protege SQL Server en las columnas y restricciones siguen vigentes.
