# SQL Server local

Requisitos: Docker Desktop iniciado con contenedores Linux. Desde esta carpeta:

```powershell
Copy-Item .env.example .env
```

Edite `.env` y cambie la contraseña antes de iniciar:

```powershell
docker compose up -d
docker compose logs -f sqlserver
```

Espere el mensaje de que SQL Server está listo para conexiones. El servidor queda accesible solo desde el equipo local por `localhost,1433` (o el puerto configurado), usuario `sa`. Compose mantiene los datos en un volumen; `docker compose down` detiene y elimina el contenedor sin eliminar ese volumen. Cambiar la contraseña en `.env` después de la inicialización no cambia automáticamente la contraseña almacenada en SQL Server.

## Estrategia para cargar las tablas

Los 27 scripts originales están en `ENTREGA_DEV_Prueba_Proformas/02_bd/tablas`, fuera de este repositorio. Contienen separadores `GO`, así que deben ejecutarse con un cliente compatible como `sqlcmd`, no como una sola consulta mediante Dapper. En los archivos entregados no se encontraron declaraciones `FOREIGN KEY`, `REFERENCES` ni `USE`; aun así, debe comprobarse la ejecución real y cualquier dependencia que aparezca antes de fijar un orden definitivo.

1. Crear una base de datos de desarrollo vacía, por ejemplo `Proformas`, mediante un cliente SQL conectado al contenedor. Verificar su intercalación con el entorno de referencia antes de asumir que la predeterminada ofrece paridad.
2. Ejecutar cada archivo original, sin modificarlo, contra esa base con `sqlcmd` y la opción `-b` para detenerse ante errores. Registrar el nombre y el resultado de cada archivo. Ejecutarlos en orden determinista; el orden alfabético es un punto de partida para el DDL entregado, sujeto a la verificación de dependencias.
3. Comprobar en `sys.tables` que existen las 27 tablas esperadas y revisar claves, índices, valores predeterminados y errores. Una carga parcial no debe considerarse correcta: conservar el detalle del error y corregirlo antes de continuar.
4. Crear por separado un script versionado de datos de prueba, usando `03_escenario/escenario.json` y el esquema real. El SPEC pide empresa, tipo COT, bodega, clientes, vendedores, productos, medidas y precios; los rangos de descuento corresponden al nivel 4.
5. La carga inicial es solo para una base vacía: estos scripts contienen `CREATE TABLE` y no son idempotentes. No repetirlos sobre una base con datos ni borrar el volumen automáticamente. Para reintentar tras una carga parcial, revisar el estado y usar una nueva base de desarrollo vacía; conservar la anterior hasta decidir explícitamente su eliminación.

La automatización de la carga de tablas queda pendiente. Los archivos confidenciales de la prueba no se copian automáticamente al repositorio.

## Datos de prueba

Una vez creadas las tablas en la base `Proformas`, ejecute desde esta carpeta:

```powershell
docker compose cp datos_prueba.sql sqlserver:/tmp/datos_prueba.sql
docker compose exec -T sqlserver bash -c 'SQLCMDPASSWORD=$MSSQL_SA_PASSWORD /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d Proformas -i /tmp/datos_prueba.sql'
```

Cambie `Proformas` si su base tiene otro nombre. El script inserta datos ficticios para `EMP-PRUEBA` dentro de una transacción y conserva filas que ya tengan las mismas claves. La tasa de cambio, los precios y los demás valores de negocio son ejemplos para pruebas, no datos reales. Los rangos de descuentos del nivel 4 siguen pendientes.
