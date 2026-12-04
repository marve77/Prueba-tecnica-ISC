# Proformas

Configuración inicial para la prueba técnica. Las funcionalidades de proformas están pendientes.

Requisitos: .NET SDK 8 o superior, Flutter 3.x con Dart 3.5 o superior y SQL Server para el acceso a datos.

## Base de datos

La configuración de SQL Server para desarrollo y la estrategia para cargar las tablas están en [Backend/db](Backend/db/README.md).

## Backend

En PowerShell, con el contenedor de SQL Server iniciado, configure la conexión para la sesión actual (cambie la base o el puerto si corresponde):

```powershell
cd Backend
$claveSql = Read-Host 'Contraseña de SQL Server'
$env:ConnectionStrings__Default = "Server=127.0.0.1,1433;Database=Proformas;User Id=sa;Password=$claveSql;TrustServerCertificate=True;Encrypt=True"
$claveSql = $null
dotnet run --project src/Proformas.Api
```

Swagger está disponible en `http://localhost:5000/swagger` durante desarrollo. `GET /health/database` comprueba la conexión con `SELECT 1`; sus ejemplos están en `Backend/Proformas.http`. La variable de entorno dura solo la sesión actual; no guarde credenciales en el repositorio. Si la contraseña contiene caracteres especiales de una cadena de conexión, configure la cadena con un proveedor de secretos o `SqlConnectionStringBuilder`.

La configuración de permisos y parámetros de la prueba vive en `Backend/src/Proformas.Api/appsettings.json`. Los futuros endpoints de `/api/proformas` requerirán los encabezados `X-Empresa`, `X-Usuario`, `X-Anio` y `X-Mes`. Estos datos son contexto de prueba y no implementan autenticación.

Para ejecutar las pruebas de las reglas de creación desde `Backend`:

```powershell
dotnet test tests/Proformas.Application.Tests/Proformas.Application.Tests.csproj
```

## Frontend

```sh
cd Frontend
flutter pub get
flutter run -d chrome --dart-define=API_BASE_URL=http://localhost:5000
```

Ajuste `API_BASE_URL` a la dirección de la API. La automatización de carga de tablas y el flujo de proformas se implementarán posteriormente.
