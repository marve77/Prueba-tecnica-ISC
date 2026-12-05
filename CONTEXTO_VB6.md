# Contexto de los extractos VB6: proformas

Mapa de lectura para orientar la migración. Los tres archivos son extractos literales, no el sistema VB6 completo. Las líneas originales se indican en los encabezados `===== ... =====` de cada extracto. Este documento identifica responsabilidades y dependencias; no sustituye la verificación de cada rama ni demuestra paridad ejecutada.

## Fuentes y límites

- `01_vb6/Cotizacion_extracto.frm.txt`: 33 secciones, incluidas declaraciones generales y rutinas del formulario. Contiene estado de pantalla, validaciones, consultas y escrituras.
- `01_vb6/OperacionesADO_extracto.bas.txt`: 46 funciones, entre ellas alta de productos, selección de precios, consultas y correlativos.
- `01_vb6/FuncionesGenerales_extracto.bas.txt`: `PermiteAcceso` y `Valor`.
- `SPEC.md`, el esquema SQL y `03_escenario/escenario.json` delimitan el ejercicio. Cuando el extracto llama una función ausente, aplicar el resultado fijo que especifique el escenario; si no existe, documentar `PENDIENTE` y no inventar su lógica.
- Los archivos VB6 usan Windows-1252. Las referencias siguientes nombran la rutina y su línea original; el archivo `ANALISIS.md` contiene reglas y hallazgos detallados.

## Modelo de trabajo

Una proforma vincula una cabecera `DOCUMENTOS`, sus productos `DOCPRODUCTOS` y, opcionalmente, datos de evento `DOCCOTIZACION`. La clave habitual de documento es empresa, código de documento y número formateado con espacios a diez caracteres. Empresa, usuario, año y mes son contexto de sesión; los tipos elegibles se leen de `TIPODOCUMENTOS` para `TIPODOC = 'COT'`.

El formulario conserva estado compartido entre eventos: condición de pago, cliente, lista y tipo de precio, porcentaje de Impuesto 1, modo de edición, datos de producto y permisos. No todo ese estado se guarda inmediatamente. Migrar a HTTP requiere identificar qué se vuelve a leer de BD y qué datos debe aportar el cliente; no asumir que los eventos de foco equivalen cada uno a una petición sin consecuencias.

```text
Abrir formulario → seleccionar tipo y número → crear o abrir DOCUMENTOS
  → seleccionar cliente, vendedor y bodega
  → seleccionar producto y medida → calcular/agregar DOCPRODUCTOS
  → recalcular líneas y totales → guardar o salir
  → opcional: evento, descuentos, anular, eliminar o reabrir
```

La creación inserta cabecera antes de guardar; la selección de cliente puede actualizarla inmediatamente; y abrir en modo editable llama a una rutina que puede recalcular importes en líneas. `BTNsalir_Click` puede validar y guardar, por lo que no debe asumirse que salir descarta cambios.

## Índice del formulario

| Responsabilidad | Rutinas y línea original |
|---|---|
| Estado e inicio | Declaraciones (5530–5578), `Form_Load` (8705), `INI_DATOS` (8762), `LLENAtipodedocumentos` (8838). |
| Documento | `NUMdocumento_KeyPress` (10057), `NUMdocumento_LostFocus` (10484), `BTNcorrelativoDOC_Click` (6053). |
| Cabecera | `TXTdatos_LostFocus` (11063), `Ndatos_LostFocus` (9102), `FECHAdatos_LostFocus` (8682), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042), `NUMtipocambio_LostFocus` (10494). |
| Alta de línea | `TXTABCdatos_KeyPress` (10602), `COMBOmedida_LostFocus` (7984), `NUMabcdatos_KeyPress` (9172); esta última llama a `AGREGAproducto` y luego a `BTNllenaprod_Click`. |
| Edición y eliminación | `Numabcdatos_LostFocus` (9747), `BtnModificar_Click` (6953), `BTNborrar_Click` (5928), `BTNabcejecutar_Click` (5583). |
| Cálculo y guardado | `BTNllenaprod_Click` (6642), `Validaciones` (11594), `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267). |
| Descuentos | `NUMdescuento_LostFocus` (10014), `BTNdescuentoejecutar_Click` (6159), `ACTUALIZAdescuentoproductos` (11454), `VerificaTotal` (11733). |
| Evento y ciclo de vida | `LlenarDatosEvento` (11784), `ActualizarDatosEvento` (11829), `BTNanular_Click` (5857), `BTNeliminar_Click` (6572), `BTNdesactualiza_Click` (6129). |

El archivo de formulario está organizado como extracto y sus secciones no siguen necesariamente el orden numérico de las líneas originales. La tabla anterior no implica un orden único de ejecución.

## Índice de funciones auxiliares

| Grupo | Funciones y responsabilidad |
|---|---|
| Motor y puntos | `AGREGAproducto` (2831) obtiene datos, calcula, valida y escribe la línea; `CALCULOdePUNTOS` (16675) calcula puntos según modalidad. El motor es general para varios documentos: solo deben seguirse las ramas alcanzables de proformas y del escenario. |
| Producto y medidas | `BUSCA_PRODUCTO` (2640) busca información del producto; `RecuperarMEDIDA` (1022), `ProdHabilitado` (6868), `ProdEsCombo` (8419), `DocumentoYaTieneProd` (10478), `VERIFICAcantidaddecimalMEDIDA` (14404) y `VERIFICAcantidaddecimalPROD` (13026) consultan medidas, habilitación o cantidades. El escenario excluye combos, pero no permite omitir indiscriminadamente otras validaciones. |
| Precio y lista | `BUSCA_PrecioProducto` (3761), `RECUPERAR_PRECIOLISTA` (5396), `RECUPERAR_PRECIO_RANGOS` (38116), `RECUPERAR_PRECIO_FACTURA` (36230), `BUSCA_TIPOPRECIO_BODEGA_FECHAS` (24195), `RecuperarCOSTOyPRECIOS` (6399), `RecuperarLISTAS` (7852) y `CALCULAPRECIOS` (8169). El precio puede depender de cliente, medida, cantidad, fecha, condición y lista; el precio histórico está fuera de alcance según el SPEC. |
| Descuento y precio mínimo | `RecuperarDESCUENTOMAYORISTA_ESCALA` (7485), `PORCENTAJEMAYORISTA` (6203), `RecuperarDESCUENTO` (6772), `BUSCA_PRECIO_MINIMOMARCA` (9966) y `CALCULAPRECIOSMINIMOMARCA` (10021). Comprobar permisos y rutas alcanzables antes de aplicar una rama. |
| Costos e impuestos auxiliares | `BUSCA_COSTOINV` (5745), `BUSCA_COSTOINVDOL` (11316), `BUSCA_COSTOINV_BODEGA` (24033), `BUSCA_PROD_BAJOcosto` (24229) y `RecuperarPORTIMBREPRENSA` (14433). No confundir consultar costos con mover existencias: la llamada de proforma a `AGREGAproducto` indica `PARtraninventario = "NO"`. |
| Cliente, vendedor y sesión | `BUSCA_CLIENTE_DOC` (27855), `RECUPERA_CLIENTE_DOC` (22349), `ExisteCLIENTE` (1526), `ExisteVENDEDOR` (1767), `ExisteBODEGA` (1051), `ExisteCierre` (5591), `RecuperarCLIENTE_COT` (34647), `RecuperarCLIENTE` (2489), `RecuperarVENDEDOR` (2556), `RecuperarNOMNITCLIE` (23906) y `RecuperarParametros` (221). |
| Documento y agregados | `ObtenerCorrelativoDOCUMENTO` (2209), `IncrementarCorrelativoDOCUMENTO` (2238), `ObtenerTIPOdoc` (12853), `SubtotalPRODDoc` (26720), `SubtotalDoc` (6842) y `ActualizarEstatus` (7820). El detalle de estatus está fuera de alcance del SPEC; revisar su efecto sobre `DOCUMENTOS` al tratar cada operación. |
| Fecha y hora | `OBTENER_Fecha` (12747) y `OBTENER_Hora` (12727) eligen reloj del servidor o del equipo según permiso 346; el escenario no activa ese permiso. |

## Funciones generales y escenario

`PermiteAcceso` (línea original 1125) consulta el nivel de seguridad y la opción correspondiente. Para esta prueba, el escenario sustituye esa implementación: únicamente están activos `198`, `240`, `243`, `247`, `542` y `543`. Deben inyectarse y consultarse desde un solo punto.

`Valor` (línea original 1725) devuelve cero para `Null` y, si no, devuelve el parámetro convertido al tipo de retorno `Double`. **No es lo mismo que `Val(texto)`**, que interpreta un prefijo numérico de una cadena. La diferencia importa al traducir datos nulos y conversiones.

## Dependencias de datos principales

| Área | Tablas identificadas en los extractos |
|---|---|
| Documento y sesión | `DOCUMENTOS`, `TIPODOCUMENTOS`, `CIERRES`, `EMPRESAS`. |
| Cliente y vendedores | `CLIENTES`, `VENDEDORES`, `BODEGAS`. |
| Producto y precio | `PRODUCTOS`, `PRECIOS`, `MEDIDAS`, `LISTAS`, `LISTAPRECIOS`, `RANGOS`, `BODTIPOPREFECHAS`, `MARCAS`. |
| Líneas, costo y habilitación | `DOCPRODUCTOS`, `PRODCOSTOS`, `INVSALDO`, `PRODNOHABILITADO`, `MEDIDANOHABILITADA`. |
| Evento y descuento | `DOCCOTIZACION`, `DESCUENTOS`; el código también referencia `DOCUMENTOSCOMBOS` y `DOCESTATUS` en operaciones cuyo alcance debe contrastarse con el SPEC. |

Esta tabla es un mapa de orientación, no una afirmación de que todas las tablas o ramas sean necesarias para el escenario activo. Confirmar los DDL y los predicados concretos antes de escribir cada consulta.

## Puntos críticos para la migración

1. **Persistencia y concurrencia:** la creación y el incremento del correlativo suceden por separado en VB6; una transacción conjunta es una propuesta de mejora documentada, no comportamiento a introducir sin autorización. `USUARIOENUSO` también tiene riesgos de carrera y abandono.
2. **Cálculo y redondeo:** el alta, la modificación y el recálculo de totales no usan siempre la misma precisión. Los permisos 542 y 543 alteran descuentos; las fórmulas y ejemplos están en `ANALISIS.md`. No se ha comprobado el redondeo VB6 ejecutando el sistema.
3. **Modo y estados:** abrir puede producir `modificar` o `navegar` según estado, cierre y usuario en uso; una advertencia por período diferente no impide modificar en la rama observada.
4. **Ausencias y errores:** `On Error Resume Next`, funciones que retornan valores por referencia y resultados por defecto afectan los caminos. Distinguir lo observado de lo que falta en los extractos; no traducir excepciones de SQL a falsas inexistencias sin analizar el comportamiento y las exigencias del SPEC.
5. **Fuera de alcance:** impresión, movimientos y reservas de inventario, combos, claves, consulta SAT y otros temas enumerados en el SPEC no se deben implementar como funcionalidades completas. Sus llamadas se resuelven conforme al escenario cuando corresponda.

## Estado de confianza y próximos pasos

Se revisaron los índices de los tres extractos, las funciones generales completas y las rutas principales de documento, cabecera, líneas, totales, descuento y ciclo de vida. La revisión no certifica que cada condición y cada asignación de las 48 funciones auxiliares haya sido verificada. No se ejecutó VB6; persisten dudas de redondeo, ramas de precio, funciones omitidas y resultados en concurrencia. Antes de implementar cada caso de uso, leer el cuerpo completo de sus funciones alcanzables, contrastar columnas con el DDL y construir pruebas de caracterización. Las mejoras de lógica se documentan como propuestas, no se introducen automáticamente.
