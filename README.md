# Proformas

Configuración inicial para la prueba técnica. Las funcionalidades de proformas están pendientes.

Requisitos: .NET SDK 8 o superior, Flutter 3.x con Dart 3.5 o superior y SQL Server para el acceso a datos.

## Base de datos

La configuración de SQL Server para desarrollo y la estrategia para cargar las tablas están en [Backend/db](Backend/db/README.md).

## Backend

```sh
cd Backend
dotnet restore src/Proformas.Api
dotnet run --project src/Proformas.Api
```

Swagger está disponible en `/swagger` durante desarrollo. Configure la conexión a SQL Server mediante secretos o variables de entorno cuando se implemente el acceso a datos; no guarde credenciales en el repositorio.

## Frontend

```sh
cd Frontend
flutter pub get
flutter run -d chrome --dart-define=API_BASE_URL=http://localhost:5000
```

Ajuste `API_BASE_URL` a la dirección de la API. La carga de tablas, los datos de prueba y el flujo de proformas se implementarán posteriormente.
