# Proformas

Migración de proformas VB6 a .NET y Flutter. Documento/cabecera y alta de líneas conectados; modificación y eliminación de líneas pendientes. El estado de paridad y las limitaciones se detallan en ANALISIS.md.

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

La pantalla consulta tipos y documentos, permite crear, abrir y editar la cabecera y consultar líneas. La creación libera la marca de uso al volver al listado; al abrir para editar, el botón de regreso la libera explícitamente. Cada pestaña usa un identificador de sesión propio: cerrar o recargar el navegador inesperadamente puede dejar la marca ocupada y requiere recuperación manual. La edición de líneas y sus cálculos pertenecen al nivel 2 y están pendientes; el frontend no calcula reglas de negocio.

La apertura muestra las líneas guardadas, sin ejecutar todavía el recálculo de impuestos que VB6 realiza al abrir en modo editable. Por ello, los cambios de cabecera en documentos con líneas aún no garantizan paridad de importes. La inserción y el incremento del correlativo se realizan por separado, como en VB6; su mejora transaccional está documentada como propuesta en `ANALISIS.md`.
