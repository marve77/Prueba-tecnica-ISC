# Proformas

Migración de proformas VB6 a .NET y Flutter. Documento/cabecera, alta y modificación de líneas conectados; eliminación de líneas pendiente. La modificación se verificó por compilación y análisis estático, sin ejecutar operaciones en SQL Server. El estado de paridad y las limitaciones se detallan en ANALISIS.md.

Requisitos: .NET SDK 8 o superior, Flutter 3.x con Dart 3.5 o superior y SQL Server para el acceso a datos.

## Base de datos

La configuración de SQL Server para desarrollo y la estrategia para cargar las tablas están en [Backend/db](Backend/db/README.md).

## Backend

En PowerShell, con el contenedor de SQL Server iniciado y `Backend/db/.env` configurado, ejecute:

```powershell
cd Backend
.\iniciar-local.ps1
```

El script lee la contraseña y el puerto de `db/.env` y configura la conexión solo para el proceso de la API. La base utilizada se llama `Proformas`. Si cambió la contraseña en `.env` después de crear el volumen de SQL Server, debe usar la contraseña vigente en el servidor. Swagger está en `http://localhost:5000/swagger` y `GET /health/database` comprueba la conexión. Los ejemplos están en `Backend/Proformas.http`. No suba el archivo `.env` al repositorio.

La configuración de permisos y parámetros de la prueba vive en `Backend/src/Proformas.Api/appsettings.json`. Los endpoints de `/api/proformas` requieren los encabezados `X-Empresa`, `X-Usuario`, `X-Anio` y `X-Mes`. Estos datos son contexto de prueba y no implementan autenticación.

Para ejecutar las pruebas de las reglas de creación desde `Backend`:

```powershell
dotnet test tests/Proformas.Application.Tests/Proformas.Application.Tests.csproj
```

## Frontend

```sh
cd Frontend
flutter pub get
flutter run -d chrome --web-port=5173 --dart-define=API_BASE_URL=http://localhost:5000
```

Ajuste `API_BASE_URL` a la dirección de la API. En desarrollo el backend permite solicitudes web desde `http://localhost:5173` y `http://127.0.0.1:5173`. La empresa, usuario y período de prueba se pueden cambiar con `--dart-define=EMPRESA=...`, `USUARIO=...`, `ANIO=...` y `MES=...`; por defecto son `EMP-PRUEBA`, `EVALUADOR`, 2026 y 12.

La pantalla consulta tipos y documentos, permite crear, abrir y editar la cabecera, agregar líneas y modificarlas. En modo editar, pulse **Modificar** en el producto: cantidad, descripción e IVA siguen los permisos del escenario; precio y descuento pueden aparecer bloqueados. **Recalcular** consulta los importes sin guardar; **Guardar cambios** actualiza la línea y devuelve los totales del documento. El frontend no calcula importes de negocio. La modificación conserva producto y medida y no introduce una transacción global; ante un resultado parcial o una respuesta perdida, cierre el modal y actualice el detalle antes de continuar.

La creación libera la marca de uso al volver al listado; al abrir para editar, el botón de regreso la libera explícitamente. Cada pestaña usa un identificador de sesión propio: cerrar o recargar el navegador inesperadamente puede dejar la marca ocupada y requiere recuperación manual.

La apertura editable ya recalcula Impuesto 1 en la rama implementada; su equivalencia con toda la secuencia de `BTNllenaprod_Click` sigue pendiente. Alta y modificación comparten recálculo posterior de impuestos, descuentos automáticos y totales calculados. Estos totales no se escriben automáticamente en `DOC_TOTALVENTA`: se conserva el momento de escritura observado en VB6 y documentado en `ANALISIS.md`. La inserción y el incremento del correlativo se realizan por separado, como en VB6; su mejora transaccional está documentada como propuesta.
