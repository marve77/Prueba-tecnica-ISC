# Proformas: migración VB6 a .NET y Flutter web

Entrega acotada: documento/cabecera, agregar y modificar líneas, y recálculo posterior. **Nivel 2 parcial**: no incluye eliminar línea. Tampoco incluye nivel 3 completo (evento, guardar completo, anular, eliminar documento, reabrir) ni descuento manual de nivel 4. Las reglas, escrituras, hallazgos, decisiones de paridad y limitaciones están en [ANALISIS.md](ANALISIS.md).

## 1. Requisitos y archivos originales

- Windows/PowerShell, Git, Docker Desktop con contenedores Linux.
- .NET SDK 8 o superior; Flutter 3.x con Dart >=3.5 y Chrome.
- Paquete original de la prueba con los 27 DDL de `02_bd/tablas/`. No se inventan ni modifican esos scripts.

Distribución utilizada, relativa a la raíz del repositorio:

```text
carpeta-de-trabajo/
  ENTREGA_DEV_Prueba_Proformas/
    01_vb6/
    02_bd/tablas/                 # DDL proporcionados por el evaluador
    03_escenario/escenario.json
  Prueba-tecnica-ISC/             # este repositorio
    ANALISIS.md
    Backend/
    Frontend/
```

Si el paquete está en otra ubicación, cambie `$carpetaTablas` en la guía de BD. El código del proyecto y sus datos de ejemplo están versionados; el paquete original debe obtenerse del material de la prueba. Este cierre no ejecutó inicialización ni modificaciones sobre la BD del usuario.

## 2. SQL Server y carga inicial

Desde la raíz del repositorio:

```powershell
Copy-Item Backend/db/.env.example Backend/db/.env
```

Edite `Backend/db/.env` y configure `MSSQL_SA_PASSWORD`. No sobrescriba un `.env` existente ni lo suba a Git. Con Docker Desktop iniciado:

```powershell
docker compose -f Backend/db/compose.yaml up -d
docker compose -f Backend/db/compose.yaml logs --tail 30 sqlserver
```

Espere a que SQL Server esté listo. **Solo si es una instalación nueva**, siga [la guía exacta de creación, carga de las 27 tablas y datos](Backend/db/README.md#instalacion-nueva-desde-la-raiz-del-repositorio). Si ya tiene `Proformas` con sus tablas y datos, omita la inicialización. No se borra ni reconstruye una base existente.

Compose levanta SQL Server 2022; la API y Flutter se ejecutan localmente en los pasos siguientes. La BD se llama **Proformas**, accesible por `localhost,1433` o `MSSQL_PORT` de `.env`; el nombre se define en `Backend/iniciar-local.ps1`. El volumen conserva los datos. Cambiar `.env` después de inicializar el volumen no cambia la contraseña almacenada en SQL Server.

El script versionado [datos_prueba.sql](Backend/db/datos_prueba.sql) contiene EMP-PRUEBA, período 12/2026, IVA 12%, cambio 7.8, COT/correlativo1, BOD01, tres clientes, dos vendedores y diez productos con precios/medidas, exentos y CAJA de equivalencia 12. Es ficticio y no repara filas existentes; rangos de descuento nivel 4 no incluidos. No inserte líneas manuales incompletas para comprobar edición: créelas desde la aplicación.

## 3. Iniciar backend

Desde la raíz, en una terminal:

```powershell
.\Backend\iniciar-local.ps1
```

El script lee la contraseña y puerto de `.env`, configura la conexión solo para el proceso y ejecuta `dotnet run`; la primera ejecución restaura paquetes y compila. Si la política de PowerShell bloquea scripts, puede habilitarla únicamente en esa terminal:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\Backend\iniciar-local.ps1
```

- API: `http://localhost:5000`.
- Swagger: `http://localhost:5000/swagger` en Development (perfil local).
- Diagnóstico de conexión: `GET http://localhost:5000/health/database` (consulta SELECT1).
- Ejemplos por endpoint: [Backend/Proformas.http](Backend/Proformas.http), utilizables con un cliente HTTP del editor.

Permisos y parámetros están en `Backend/src/Proformas.Api/appsettings.json`. Los endpoints de proformas requieren `X-Empresa`, `X-Usuario`, `X-Anio`, `X-Mes`; el escenario usa `EMP-PRUEBA`, `EVALUADOR`, `2026`, `12`. `X-Sesion` identifica la pestaña y debe conservarse entre abrir/editar/liberar; los ejemplos HTTP usan un GUID fijo. No es JWT ni autenticación. `FiltroSesion` centraliza el contexto y `IPermisos` la consulta de permisos.

## 4. Iniciar Flutter web

En otra terminal, desde la raíz:

```powershell
cd Frontend
flutter pub get
flutter run -d chrome --web-port=5173 --dart-define=API_BASE_URL=http://localhost:5000
```

La API permite CORS de desarrollo para `http://localhost:5173` y `http://127.0.0.1:5173`. Mantenga ese puerto o ajuste la política explícitamente. `API_BASE_URL`, `EMPRESA`, `USUARIO`, `ANIO` y `MES` se pueden reemplazar con `--dart-define`; los defaults coinciden con el escenario. Flutter crea una identidad distinta por pestaña.

## 5. Cuándo el editor consulta la API (R3)

Flutter captura datos y muestra importes del servidor; no multiplica cantidades/precios ni calcula impuestos/descuentos/totales. Los campos calculados son de lectura. La API vuelve a validar todas las decisiones de negocio, aunque se invoque directamente por HTTP.

| Momento | Solicitud y motivo |
|---|---|
| Entrar a lista/nueva proforma | Consulta tipos/correlativo y proformas del período; crear envía tipo, número y fecha/hora cliente. |
| Abrir proforma | `POST .../abrir` determina modo/marca y recálculo parcial de apertura; después `GET .../lineas` muestra el resumen calculado. Abrir editable puede escribir Impuesto1. |
| Cliente, vendedor y bodega | Cliente al perder foco o Consultar (guarda NITCLIE inmediatamente); vendedor/bodega se consultan al perder foco. La cabecera restante se guarda por su botón. |
| Elegir contado/crédito | Solicita recálculo de condición; conserva la señal del evento para guardar días aunque vuelva a la condición inicial. |
| Agregar: seleccionar producto | `POST .../lineas/preparar` obtiene producto, medidas, próximo ítem y permisos; consulta precio para la medida/cantidad seleccionadas. |
| Agregar: cambiar medida/cantidad o Consultar precio | `POST .../lineas/precio` resuelve precio por cliente, cantidad, fecha y condición. Al guardar, el servidor consulta otra vez; la vista previa no congela el catálogo. |
| Agregar: confirmar | `POST .../lineas` inserta, recalcula y devuelve líneas/totales. No se guarda toda la cabecera como requisito previo. |
| Modificar: abrir modal | `POST .../lineas/{item}/preparar-modificacion` devuelve la fila existente y permisos. Producto/medida permanecen fijos. |
| Modificar: Recalcular | `POST .../lineas/{item}/calcular-modificacion` reproduce los cambios numéricos en orden sin escribir. No consulta en cada tecla; termina el control editado y permite revisar antes de guardar. |
| Modificar: Guardar cambios | `PUT .../lineas/{item}` valida y guarda importes, después descripción y recálculo, como el legado; devuelve tabla/totales. |

Precio manual está bloqueado con permiso 5 inactivo; descuento de modificación con 542/543 activos. Confirmación bajo costo se envía solo tras aceptar; claves requeridas se rechazan con400 según SPEC. Un resultado parcial o una respuesta de guardado perdida obliga a cerrar/actualizar antes de reenviar; no hay reintentos automáticos. En modo navegar no se habilitan las escrituras.

## 6. Recorrido manual de demostración

1. Crear una COT usando el número que devuelve el correlativo actual; no asumir siempre1 o3.
2. Abrirla y consultar `CLIE-IMP1`; vendedor1, bodega `BOD01`, condición contado y fecha del período. Guardar cabecera.
3. Agregar `PROD01`, seleccionar **UND** (la primera medida por código puede ser CAJA), cantidad1. Con precio100, sin descuento, IVA 12% e I1=5%, subtotal100/total117 en este caso.
4. Modificar esa línea: cantidad2, Recalcular. Debe mostrar subtotal200, IVA24, I1=10 y total234 en el mismo caso sin descuentos. Guardar cambios y volver a abrir para comprobar persistencia.
5. Cantidad0 al modificar debe rechazarse; Cancelar deja la línea anterior. En otra pestaña, un documento ocupado se abre para navegar.

La línea histórica de COT3/ítem1 creada manualmente para probar impuestos tenía factor/base/equivalencia/PORIVA0. No sirve para demostrar una captura completa: cambiar cantidad puede producir cero. No se sustituye el factor por1 ni se reparan esos datos automáticamente. Consulte H26 de ANALISIS.md.

Los totales mostrados se recalculan, pero `DOC_TOTALVENTA` puede seguir con su valor anterior: no se añadió el Guardar completo de nivel 3. La flecha guarda cabecera y libera la marca explícitamente; cerrar/recargar el navegador inesperadamente puede dejar `USUARIOENUSO` ocupado. No se implementó recuperación automática de bloqueos ajenos.

## 7. Compilación y pruebas sin BD

Desde la raíz del repositorio:

```powershell
dotnet build Backend/src/Proformas.Api/Proformas.Api.csproj --configuration Release
dotnet test Backend/tests/Proformas.Application.Tests/Proformas.Application.Tests.csproj
cd Frontend
flutter test --no-pub
flutter analyze --no-fatal-infos
```

Último cierre: **139 pruebas .NET y 30 Flutter correctas**. Cubren reglas numéricas y coordinación con repositorios simulados, incluidas las nuevas rutas de modificación. No acceden al SQL Server del usuario ni sustituyen pruebas de integración/concurrencia o una comparación con el ejecutable VB6. La compilación/análisis y las limitaciones de redondeo están registrados en ANALISIS.md.

## 8. Límites y entrega

- .NET 8 Minimal APIs, Dapper parametrizado; sin EF ni objetos nuevos de BD. Correlativo y USUARIOENUSO mantienen los riesgos documentados del legado; su mejora transaccional no se implementó.
- Apertura/condición no ejecutan todavía toda la rutina de descuentos/totales del VB6; fecha de vencimiento depende del supuesto por ausencia de `Ndatos_Change`.
- Sin eliminar línea, evento/ciclo de vida completos, descuento manual, historial, combos, existencias ni claves. Las exclusiones del SPEC se distinguen de las funciones pendientes en el análisis.
- Sin garantía de paridad en todo punto medio FLOAT/Format/DECIMAL ni bajo carreras. Los hallazgos conservados se justifican uno por uno, sin corregir silenciosamente el negocio.

El historial de Git es incremental. La referencia principal de evaluación es ANALISIS.md; este README explica cómo ejecutar lo efectivamente entregado.
