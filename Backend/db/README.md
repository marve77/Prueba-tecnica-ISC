# SQL Server local

Docker Desktop debe estar iniciado con contenedores Linux. Compose usa SQL Server 2022 y mantiene los datos en un volumen. Desde la raíz del repositorio, copie `.env.example` a `.env` solo si no existe, configure la contraseña y levante el servicio:

```powershell
Copy-Item Backend/db/.env.example Backend/db/.env
docker compose -f Backend/db/compose.yaml up -d
docker compose -f Backend/db/compose.yaml logs --tail 30 sqlserver
```

No se publica la contraseña. El puerto se limita al equipo local (`127.0.0.1`), por defecto 1433. El usuario local es sa. Cambiar `.env` después de inicializar el volumen no cambia la contraseña de SQL Server; use la que tenga el servidor. `docker compose down` conserva el volumen; no use `down -v` para reiniciar el trabajo.

## Instalacion nueva desde la raiz del repositorio

**Estos pasos crean una base nueva y cargan tablas/datos. Si ya tiene Proformas y las 27 tablas, no los repita: vaya al inicio del backend.** Los comandos son documentación para la instalación; no se ejecutaron contra la BD del usuario durante el cierre.

### 1. Verificar disponibilidad y material original

```powershell
@'
SELECT 1;
GO
'@ | docker compose -f Backend/db/compose.yaml exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d master'
```

Si el contenedor aún inicia, espere a que su log indique que acepta conexiones y repita. Los comandos utilizan el cliente sqlcmd incluido en esa imagen; si una variante de imagen no incluye esa ruta, use un cliente sqlcmd instalado en el equipo y el mismo servidor/BD. No modifique los DDL para cambiar de cliente.

Ubique las tablas proporcionadas por el evaluador (puede cambiar esta ruta):

```powershell
$carpetaTablas = (Resolve-Path -LiteralPath '..\ENTREGA_DEV_Prueba_Proformas\02_bd\tablas').Path
$archivosTablas = @(Get-ChildItem -LiteralPath $carpetaTablas -File -Filter '*.sql' | Sort-Object Name)
if ($archivosTablas.Count -ne 27) { throw 'Se esperaban los 27 archivos originales de tablas.' }
```

Los scripts tienen separadores GO y deben pasar por sqlcmd, no por Dapper. La carga se hace en orden alfabético determinista; no se encontraron FOREIGN KEY/REFERENCES/USE en el material entregado. Un error obliga a revisar la carga parcial; no continuar como si estuviera completa.

### 2. Crear Proformas solo si no existe

Consulte primero las bases existentes, sin modificarlas:

```powershell
@'
SELECT name FROM sys.databases;
GO
'@ | docker compose -f Backend/db/compose.yaml exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d master'
```

Si no existe Proformas, ejecute lo siguiente. La entrada SQL se envía por stdin para evitar concatenar nombres o contraseñas en el SQL:

```powershell
@'
CREATE DATABASE [Proformas];
GO
'@ | docker compose -f Backend/db/compose.yaml exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d master'
if ($LASTEXITCODE -ne 0) { throw 'No se creó la base; revise el error antes de continuar.' }
```

No se asume que una BD existente esté vacía. Verifique la intercalación frente al entorno de referencia si necesita demostrar paridad de mayúsculas/minúsculas.

### 3. Ejecutar los DDL originales en la base nueva

```powershell
foreach ($tabla in $archivosTablas) {
    docker compose -f Backend/db/compose.yaml cp $tabla.FullName sqlserver:/tmp/esquema_proformas.sql
    if ($LASTEXITCODE -ne 0) { throw "No se copió $($tabla.Name)." }
    docker compose -f Backend/db/compose.yaml exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d Proformas -i /tmp/esquema_proformas.sql'
    if ($LASTEXITCODE -ne 0) { throw "Carga parcial: falló $($tabla.Name)." }
    Write-Host "Cargado: $($tabla.Name)"
}
```

No borre el volumen ni repita CREATE TABLE sobre una carga parcial. Conserve el error y revise el estado antes de decidir qué hacer. Los originales no son idempotentes.

Compruebe tablas y columnas con una consulta de lectura:

```powershell
@'
SELECT COUNT(*) AS Tablas FROM sys.tables;
SELECT name FROM sys.tables ORDER BY name;
GO
'@ | docker compose -f Backend/db/compose.yaml exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d Proformas'
```

Se esperan 27 tablas originales; revisar también cualquier error de claves/defaults del DDL. Obtener27 nombres no demuestra por sí solo paridad de todas sus definiciones.

### 4. Cargar los datos ficticios versionados

```powershell
docker compose -f Backend/db/compose.yaml cp Backend/db/datos_prueba.sql sqlserver:/tmp/datos_prueba.sql
if ($LASTEXITCODE -ne 0) { throw 'No se copió el script de datos.' }
docker compose -f Backend/db/compose.yaml exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d Proformas -i /tmp/datos_prueba.sql'
if ($LASTEXITCODE -ne 0) { throw 'Falló la carga de datos; revise el error.' }
```

El script inserta EMP-PRUEBA/12-2026, empresa/IVA/cambio, COT/correlativo, BOD01, clientes CLIE-IMP1/CLIE-CRED/CLIE-CF, vendedores 1/2 y productos PROD01–PROD10 con UND/CAJA. Está transaccionado y conserva claves existentes; no corrige datos anteriores. No contiene rangos de DESCUENTOS del nivel 4 ni líneas manuales: agregue líneas mediante la aplicación para disponer de todos sus campos de captura.

### 5. Iniciar aplicación

Vuelva al [README principal](../../README.md#3-iniciar-backend). `Backend/iniciar-local.ps1` utiliza Proformas y la contraseña/puerto de `.env`, sin guardar secretos en appsettings. Si el nombre de BD es otro, ajuste explícitamente el script y los comandos anteriores; el proyecto no lo deduce del contenedor.
