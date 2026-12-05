# Análisis de migración: proformas

Informe de análisis y seguimiento de la migración. El nivel 1 está implementado funcionalmente con diferencias y verificaciones pendientes; existe una parte del recálculo del nivel 2. No se ha ejecutado el VB6 original ni demostrado paridad completa. Las decisiones sujetas a evidencia adicional se identifican como `PENDIENTE`.

Catálogo de comportamiento observado: [Reglas de negocio extraídas del VB6](entregable/REGLAS_NEGOCIO_VB6.md). Este informe conserva el estado de implementación y las decisiones de migración; el catálogo describe las reglas de los extractos y sus límites.

## Lectura del informe y trazabilidad

### Orientación comunicada por el entrevistador

Según el fragmento de transcripción compartido por el candidato, la evaluación prioriza comprender la lógica y el trabajo realizado sobre completar el cien por ciento del módulo. Se debe poder explicar el punto alcanzado y por qué no se avanzó más. El fragmento visible está incompleto al final; no se deducen instrucciones adicionales de esa parte.

Este criterio no modifica las reglas de negocio del SPEC ni convierte una implementación parcial en completa. Orienta la preparación y las prioridades:

1. Antes de ampliar funcionalidad, recorrer una operación existente desde el evento VB6 hasta Flutter, API, aplicación y SQL, explicando sus entradas, decisiones, escrituras y salida.
2. Para cada cambio, identificar la rutina y línea original, demostrar un caso normal y un caso de rechazo o borde, y distinguir código observado, adaptación técnica y supuesto.
3. Consolidar una porción funcional y comprensible antes de añadir otra; mantener visibles las diferencias de paridad y las limitaciones de pruebas.
4. Explicar el límite alcanzado con razones concretas: por ejemplo, código faltante de Ndatos_Change, ramas de precio aún no migradas o pruebas SQL pendientes. No usar esas razones para declarar probado lo que no se verificó.
5. En la defensa, presentar tanto lo implementado como lo pendiente y poder explicar las líneas entregadas. La IA asistió en el desarrollo; el candidato debe comprender y verificar el resultado.

Próxima prioridad de preparación: defender creación y correlativo, apertura/modos, selección inmediata de cliente, eventos de contado/crédito y consultas de precio. El nivel 2 continúa por porciones verificables, con el cálculo aislado y la consulta de precio identificados como avances parciales.

Las referencias «línea original» son las indicadas en los separadores de los extractos; no son las posiciones actuales de los archivos de texto. «Formulario» corresponde a `01_vb6/Cotizacion_extracto.frm.txt`, «ADO» a `01_vb6/OperacionesADO_extracto.bas.txt` y «generales» a `01_vb6/FuncionesGenerales_extracto.bas.txt`. El listado web, las capas, HTTP y las sustituciones del escenario tienen fuente en el SPEC, no una rutina VB6 equivalente inventada.

Las secciones detalladas siguientes describen el código observado; sus bloques de fuentes identifican las rutinas comunes a los puntos de cada flujo. Las matrices de este apartado consolidan la decisión y el estado actual. Una decisión de replicar una regla todavía no implementada no significa que la API ya la ejecute.

### Cobertura de los cinco requisitos del entregable

| Requisito | Evidencia en este informe | Límite actual |
|---|---|---|
| Reglas, orden, valores y escrituras | Secciones de creación, apertura, cliente, fechas y niveles 2–4; registro de escrituras de abajo. Fuentes principales: formulario `NUMdocumento_KeyPress` (10057), `TXTdatos_LostFocus` (11063), `BTNllenaprod_Click` (6642). | El mapeo completo de columnas de alta/modificación de línea sigue pendiente. |
| Motor de alta frente a modificación | Sección «Análisis detallado: alta frente a modificación»: fórmulas, ajustes 542/543 y ejemplo 100.01. ADO `AGREGAproducto` (2831); formulario `Numabcdatos_LostFocus` (9747), `BTNabcejecutar_Click` (5583). | Los ejemplos son cálculos derivados del extracto; no resultados ejecutados en VB6. |
| Hallazgos y decisión de paridad | Matriz de hallazgos y decisiones de abajo, además del hallazgo de días por evento. | Las diferencias actuales de implementación se distinguen de las correcciones autorizadas. |
| Supuestos y pendientes | Registro consolidado de abajo y pendientes dentro de cada sección. | `Ndatos_Change` no está entregada; no se atribuye a esa rutina una implementación conocida. |
| Nivel alcanzado y continuación | Matriz de alcance de abajo. | Ningún nivel se presenta como paridad completa demostrada. |

### Orden de escrituras y valores: nivel abordado

| Operación y fuente | Lecturas, reglas y orden de escritura | Implementación actual |
|---|---|---|
| Crear: formulario `NUMdocumento_KeyPress` (10057); ADO `IncrementarCorrelativoDOCUMENTO` (2238) | Validar tipo COT/SAL y número; consultar existencia, cierre y correlativo. Insertar `DOCUMENTOS` con empresa/período de sesión, número alineado a 10, fecha y vencimiento iguales, hora, bodega del tipo, estado O, cambio de empresa, usuario, marca de uso y condición del tipo o del escenario. Después incrementar correlativo solo si coincide con el número. | Inserción y actualización del correlativo separadas. El llamador ignora el resultado del incremento, como la ruta observada. Fecha/hora e identidad web difieren del origen de escritorio. |
| Abrir: formulario `NUMdocumento_KeyPress` (10057) y `BTNllenaprod_Click` (6642); ADO `SubtotalPRODDoc` (26720) | Validar COT/SAL; recuperar cabecera; determinar modo por estado, cierre y uso. Avisar otro período en los estados correspondientes. Si se puede editar, escribir `USUARIOENUSO`; después cargar/recalcular líneas. | La marca se confirma antes del recálculo parcial. Se actualizan `VALORIMPU1` y `TOTALPRECIO` para la rama 243/247 y suma de impuesto; falta la rutina completa de descuentos y totales. |
| Seleccionar cliente: formulario `TXTdatos_LostFocus` (11063); ADO `RecuperarCLIENTE_COT` (34647) | Normalizar código; buscar cliente; rechazar categorías I01/I02/I03; cargar derivados en controles/variables; escribir inmediatamente solo `DOCUMENTOS.NITCLIE`. Lista y tipo de precio quedan en memoria. | La selección persiste el código y devuelve derivados a Flutter; las comprobaciones de sesión añadidas siguen siendo una diferencia de la API. |
| Cabecera: formulario `Ndatos_LostFocus` (9102), `TXTdatos_LostFocus` (11063), `FECHAdatos_LostFocus` (8682), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042), `NUMtipocambio_LostFocus` (10494) | Consultar vendedor al salir del campo; validar bodega al salir; tipo de cambio negativo no permitido. Contado asigna 0 días; crédito asigna días del cliente. Los eventos importan aunque la condición final no cambie. | La web consulta en pérdida de foco y conserva la señal de selección de condición hasta guardar. El vencimiento utiliza el supuesto documentado cuando requiere la rutina faltante. |
| Guardar datos de cabecera: formulario `Validaciones` (11594), `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267) | El flujo completo comprueba CF, solicita confirmación de fecha y valida cliente/vendedor; guarda datos y totales, libera uso y procesa evento según permisos. | El endpoint de cabecera guarda `NITCLIE`, `DOC_NIT`, `DOC_NOMREF`, `BODEGASALIDA`, `CODVEN`, fechas, días, condición, cambio, porcentaje de impuesto, dirección y observaciones. No equivale aún a Guardar/Salir completo del nivel 3: faltan CF con totales correctos, otros campos, evento y liberación al guardar. |

### Hallazgos y decisiones de migración

| Hallazgo y fuente original | Decisión y motivo | Estado de la API |
|---|---|---|
| SQL construido concatenando entradas: formulario `NUMdocumento_KeyPress` (10057), `TXTdatos_LostFocus` (11063); ADO `AGREGAproducto` (2831) | **Corregir acceso SQL**, por requisito explícito del SPEC §5.2: Dapper con parámetros. Mantener las reglas observadas. | Parametrizado en lo implementado. No acredita que las operaciones pendientes estén implementadas. |
| Inserción y correlativo separados, con resultado ignorado: formulario `NUMdocumento_KeyPress` (10057); ADO `IncrementarCorrelativoDOCUMENTO` (2238) | **Replicar por paridad.** Transacción única y comprobación de filas afectadas quedan como propuesta, siguiendo la instrucción del usuario de no introducir mejoras de lógica. | Se conserva la separación; falta prueba concurrente con SQL/VB6. |
| Lectura y asignación separadas de `USUARIOENUSO`, y riesgo de marca abandonada: formulario `NUMdocumento_KeyPress` (10057), `BTNsalir_Click` (7267) | **Replicar el mecanismo persistente.** Adquisición condicionada y recuperación automática se dejan como propuestas. | No se garantiza exclusión en carreras. La identidad web y la comprobación adicional de propiedad al liberar son diferencias existentes, pendientes de resolver; no se presentan como cambios aprobados por paridad. |
| Días dependen del evento, incluso al volver a la condición original: formulario `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042) | **Replicar.** No se considera error del VB6 ni se preservan siempre los días históricos contra el evento. | Señal `condicionSeleccionada` y pruebas del caso 45 → 30; pendiente integración completa. |
| Impuesto 1 con distinta precisión en alta y modificación: ADO `AGREGAproducto` (2831); formulario `Numabcdatos_LostFocus` (9747), `ACTUALIZAdescuentoproductos` (11454) | **Replicar las fórmulas por operación**, sin unificar redondeos como mejora. El ejemplo 100.01 produce 5.000500 frente a 5.00 antes del recálculo posterior. | Motor completo todavía no implementado. Empates y conversiones de Format/Double pendientes de caracterización. |
| Ajuste inesperado del descuento con permiso 542: ADO `AGREGAproducto` (2831) | **Replicar la rama observada** en vez de corregirla por intuición. Ejemplo P=10, D=0 deja P=0 y D=0 en esa rama. | Decisión para implementar el nivel 2; no afirmar que el alta ya está migrada. |
| Abrir puede escribir impuestos y ejecutar descuento: formulario `BTNllenaprod_Click` (6642), `VerificaTotal` (11733) | **Replicar los efectos**, no convertir la apertura en una lectura pura. | Solo Impuesto 1 integrado para la rama del escenario. Descuento automático y acumulación completa pendientes. |
| Campos de evento 20–23 por sí solos no activan grabación: formulario `ActualizarDatosEvento` (11829) | **Replicar la condición observada** al abordar nivel 3; no ampliar automáticamente el criterio. | Sin implementación del evento. |

### Supuestos y pendientes consolidados

| Identificador | Fuente y asunto | Supuesto o trabajo pendiente |
|---|---|---|
| P1 | Formulario `FECHAdatos_LostFocus` (8682), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042) | `Ndatos_Change` es llamada pero no entregada. Se supone fecha + días cuando se requiere su efecto, conservando valores de cabecera si no hubo eventos relevantes. No puede confirmarse su comportamiento completo sin material adicional. |
| P2 | ADO `OBTENER_Fecha` (12747), `OBTENER_Hora` (12727); formulario `NUMdocumento_KeyPress` (10057) | La API usa reloj del servidor; VB6 usa el cliente en el escenario. Justificar zona horaria y revisar `ISC_ORIGEN` e identidad web antes de afirmar igualdad de valores. |
| P3 | Formulario `TXTdatos_LostFocus` (11063), `Validaciones` (11594); ADO `ExisteBODEGA` (1051), `ExisteCLIENTE` (1526) | Se retiró la validación adicional de bodega al guardar. Revisar diferencias de normalización/colación y completar el comportamiento ante cliente no encontrado/NULL. No inferir que un mensaje equivalente garantiza la misma secuencia. |
| P4 | ADO `AGREGAproducto` (2831); formulario `BTNabcejecutar_Click` (5583), `Numabcdatos_LostFocus` (9747) | Completar mapa columna por columna, defaults del DDL, costo, puntos y ramas de precio admitidas; probar redondeos, ceros y valores negativos. |
| P5 | Formulario `BTNllenaprod_Click` (6642), `VerificaTotal` (11733), `ACTUALIZAdescuentoproductos` (11454) | Completar cálculo puro, descuentos, totales y momentos de persistencia. Resolver la diferencia entre cálculo en repositorio SQL actual y dominio puro exigido por SPEC §5.2. |
| P6 | Formulario `NUMdocumento_KeyPress` (10057), `Validaciones` (11594), `BTNsalir_Click` (7267) | Pruebas automatizadas de integración y concurrencia en SQL Server; comparar valores antes/después. No se dispone del proyecto VB6 ejecutable para una comparación de ejecución. |

### Hasta dónde se llegó y qué sigue

| Nivel | Análisis | Implementación y verificación | Próximo trabajo |
|---|---|---|---|
| 1: documento y cabecera | Rutas principales analizadas: formulario `NUMdocumento_KeyPress` (10057), `TXTdatos_LostFocus` (11063), eventos de cabecera citados arriba. | Cuatro operaciones presentes, con diferencias/supuestos pendientes. Estado **parcial respecto a paridad y validación integral**. No marcar completo solo por disponer de endpoints. | Resolver P1–P3 y P6 en lo verificable; dejar explícito lo que dependa de código no entregado. |
| 2: líneas y totales | ADO `AGREGAproducto` (2831); formulario `BtnModificar_Click` (6953), `Numabcdatos_LostFocus` (9747), `BTNabcejecutar_Click` (5583), `BTNllenaprod_Click` (6642). | **Parcial:** alta y modificación conectadas a .NET/Flutter; comparten recálculo posterior. Modificación compilada y revisada estáticamente, sin ejecución contra BD. Eliminación pendiente; no se afirma paridad integral. | Implementar eliminación; verificar el recorrido completo y los pendientes numéricos cuando se autorice. No ejecutar pruebas ni alterar la BD durante este avance. |
| 3: guardar y ciclo de vida | Lectura de rutas principales: formulario `Validaciones` (11594), `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267), evento (11784/11829). | **Sin implementación completa del nivel**; confirmación de fecha y liberación explícita son piezas parciales, no Guardar/Salir equivalentes. | Validaciones completas, evento, anular, eliminar y reabrir con decisiones/confirmaciones trazables. |
| 4: descuento de documento | Lectura de fórmulas: formulario `BTNdescuentoejecutar_Click` (6159), `ACTUALIZAdescuentoproductos` (11454), `VerificaTotal` (11733). | **Sin operación manual completa.** Existe aplicación automática por 198 como dependencia del alta/modificación, sin declarar completo este nivel. | Conectar operación manual y confirmar todas las ramas/rollback del nivel. |

**Evidencia disponible:** última ejecución de la suite registrada en este trabajo: 50 pruebas .NET y 13 Flutter correctas, con API compilada. Son principalmente pruebas con repositorios simulados y no demuestran paridad SQL/VB6. La prueba manual de COT 3 mostró una línea con base 100, IVA 12 e Impuesto 1 de 5, total 117; el total de cabecera seguía en cero. Esta evidencia corresponde a la rama de `BTNllenaprod_Click` (6642), no al flujo completo ni a una ejecución del VB6.

**Mantenimiento del entregable:** con cada avance se actualizarán aquí la fuente (rutina y línea original), reglas y escrituras, decisión de replicar/corregir, pruebas y su alcance, pendientes resueltos/nuevos y estado por nivel. Las propuestas de mejora de negocio seguirán documentadas, sin implementarse por iniciativa propia.

## Nivel 1: creación de una proforma

### Fuentes

- `LLENAtipodedocumentos`, formulario VB6, línea original 8838.
- `NUMdocumento_KeyPress`, formulario VB6, línea original 10057.
- `NUMdocumento_LostFocus`, formulario VB6, línea original 10484.
- `BTNcorrelativoDOC_Click`, formulario VB6, línea original 6053.
- `RecuperarParametros`, operaciones ADO, línea original 221.
- `ObtenerCorrelativoDOCUMENTO` e `IncrementarCorrelativoDOCUMENTO`, operaciones ADO, líneas originales 2209 y 2238.
- `ExisteCierre`, operaciones ADO, línea original 5591.
- `OBTENER_Fecha` y `OBTENER_Hora`, operaciones ADO, líneas originales 12747 y 12727.

### Flujo observado

Fuente común de los puntos 2–8: formulario `NUMdocumento_KeyPress` (línea original 10057). Fuentes específicas: punto 1, `LLENAtipodedocumentos` (8838); punto 4, ADO `ExisteCierre` (5591); punto 5, ADO `ObtenerCorrelativoDOCUMENTO` (2209); punto 6, ADO `RecuperarParametros` (221), `OBTENER_Fecha` (12747) y `OBTENER_Hora` (12727); punto 8, ADO `IncrementarCorrelativoDOCUMENTO` (2238).

1. `LLENAtipodedocumentos` consulta `TIPODOCUMENTOS` de la empresa con `TIPODOC = 'COT'` y `TD_NOHABILITADO = 0`, ordenados por código. El filtro de usuario depende del permiso 150, inactivo en el escenario.
2. Al confirmar el número, `NUMdocumento_KeyPress` rechaza un número vacío; para correlativo numérico también restringe la entrada a dígitos y rechaza el cero inicial. Busca el tipo por empresa y código, exige `TIPODOC = 'COT'` y `TIPOTRAN = 'SAL'`, y obtiene la bodega de salida y otros parámetros.
3. Construye `USUARIOENUSO` como `ComputerName|UserName|usuario` y busca `DOCUMENTOS` por empresa, código y número formateado. `Format(numero, "@@@@@@@@@@")` alinea a la derecha con espacios hasta diez caracteres. Si existe, pasa al flujo de apertura, que se analizará por separado.
4. Si no existe, consulta si hay cierre de la empresa para el período de sesión. `ExisteCierre` recibe año y mes, pero su SQL usa las variables globales `Par_Ano` y `Par_Mes`: la implementación debe tenerlo presente al comprobar la paridad.
5. Lee el correlativo. Si no puede obtenerlo, el llamador establece cero. Para tipos distintos de `A`, rechaza un número mayor al correlativo; si `VERIFICACORRELATIVO` es verdadero, rechaza también uno menor. El botón de correlativo muestra el valor actual, no lo incrementa.
6. Obtiene el tipo de cambio desde `EMPRESAS`, la fecha y hora, y determina contado/crédito: usa `TD_CONCRE` si es `CON` o `CRE`; en caso contrario usa `VPAR_concre`. El permiso 346 está inactivo, de modo que fecha y hora proceden del equipo cliente VB6. En una API habrá que definir la zona horaria del servidor y documentar la diferencia; no se debe asumir que los relojes coinciden.
7. Inserta la cabecera inmediatamente, antes de Guardar. Asigna `EMP_NIT`, período, `CODDOC`, número formateado, fecha y vencimiento iguales, hora, bodega, estatus `O`, tipo de cambio, usuario, usuario en uso y condición de pago. Las demás columnas toman los defaults del esquema cuando correspondan.
8. Después llama a `IncrementarCorrelativoDOCUMENTO`, que ejecuta un `UPDATE` condicionado a que el correlativo aún sea igual al número recibido. La función abre y confirma su propia transacción, pero no comprueba las filas afectadas; el llamador no verifica su resultado.

### Ejemplo con los datos de prueba

Para `EMP-PRUEBA`, tipo `COT`, período 12/2026 y correlativo inicial 1, el número `1` es elegible si el documento no existe y el período no tiene cierre. Se guarda como `"         1"` (nueve espacios y un dígito), con bodega `BOD01`, estado `O`, condición `CON` y tipo de cambio de ejemplo `7.80`. Si el incremento condicionado tiene éxito, el correlativo pasa a 2. La fecha y la hora dependen del reloj utilizado; no se derivan automáticamente del período de sesión.

### Propuesta para la API y riesgos

- **Propuesta no implementada:** usar una única transacción que abarque la comprobación protegida del correlativo, la inserción y su actualización, y verificar las filas afectadas. El comportamiento existente se observa en `NUMdocumento_KeyPress` (línea original 10057) e `IncrementarCorrelativoDOCUMENTO` (línea original 2238): la cabecera se inserta primero y la actualización usa una transacción separada. Probar simultaneidad con VB6 antes de adoptar la mejora. SQL parametrizado es un requisito vigente del SPEC.
- Preservar los valores almacenados, los defaults y el formato de número. No asumir que todos los correlativos son numéricos o que siempre debe rechazarse un número inferior: depende del tipo y de `VERIFICACORRELATIVO`.
- `USUARIOENUSO` es un bloqueo de aplicación persistente, no un bloqueo transaccional de SQL. **PENDIENTE:** definir identidad de sesión web, adquisición y liberación compatibles con VB6, comportamiento ante abandono y tratamiento de la longitud real del campo. No eliminar bloqueos ajenos automáticamente.
- La lectura y la actualización del correlativo están separadas de la inserción en VB6; una falla o concurrencia pueden dejar resultados parciales. La transacción única se deja solo como propuesta, sin implementarla.
- `RecuperarParametros` asigna tipo de cambio 1 si no encuentra fila, pero tiene un manejo de error diferente. **PENDIENTE:** definir el comportamiento API ante ausencia, `NULL` o error de acceso sin confundirlos.
- El backend solo puede devolver errores controlados, sin exponer SQL. Las decisiones de apertura y los casos de autorización se completarán al analizar el resto del nivel 1.

### Alcance y siguientes pasos

En esta etapa inicial solo se había analizado la rama principal de creación. El listado y la actualización de cabecera se implementaron posteriormente; su estado y las verificaciones pendientes se detallan al final de este documento.

## Nivel 1: apertura de una proforma existente

### Fuentes

- `NUMdocumento_KeyPress`, formulario VB6, línea original 10057: rama de documento existente y recuperación de cliente y vendedor.
- `ExisteCierre`, operaciones ADO, línea original 5591: consulta de cierre del período de sesión.
- `BTNllenaprod_Click`, formulario VB6, línea original 6642: lectura de líneas y recálculo de totales.
- `BTNsalir_Click`, formulario VB6, línea original 7267: validación, guardado y liberación de `USUARIOENUSO` al salir en modo crear o modificar.
- `dbo.Documentos.sql`: `DOC_NUMERO` es `varchar(10)` y `USUARIOENUSO` es `varchar(200)` nullable, con default de un espacio.

### Determinación del modo

Luego de validar el tipo, VB6 busca por empresa, código y número formateado. Para un registro existente:

1. Si `DOC_ESTATUS = 'A'`, muestra que está anulado y asigna `navegar`.
2. Si el estatus es distinto de `I`, `F`, `A` y `T`, asigna `modificar`. Si el mes o año del documento difieren del período de sesión, muestra un mensaje, pero igualmente asigna `modificar`.
3. Si el estatus es `I`, `F` o `T`, o existe cierre para el período de sesión, asigna `navegar`. No se deben inferir los nombres de todos los estados sin verificar otras rutinas.
4. Si `USUARIOENUSO` contiene texto diferente a la identidad actual, asigna `navegar`. Si no hay conflicto y el modo no es `navegar`, actualiza el campo con la identidad actual. La identidad VB6 es `ComputerName|UserName|usuario`.

**Avance de apertura:** la API comprueba `TIPODOC = COT` y `TIPOTRAN = SAL` antes de buscar el documento. Devuelve un aviso para documentos de otros períodos en los estados donde VB6 lo muestra; el aviso no cambia el modo de edición. Se agregaron pruebas unitarias de tipos, ausencia, período, cierre, estados y documento en uso, además de una prueba de pantalla del aviso. La identidad web sigue siendo distinta de la del VB6; no se ha verificado concurrencia entre ambas aplicaciones ni ejecutado VB6.

Al recuperar datos, usa la fecha del documento como vencimiento si `DOC_FVENCE` es NULL; lee, entre otros, cliente, bodega, vendedor, total, descuento, impuesto y condición de pago. Luego intenta recuperar información derivada del cliente y del vendedor, llama a `LlenarDatosEvento` y a `BTNllenaprod_Click`. El estado y la bitácora figuran fuera de alcance en el SPEC. La llamada a `BTNllenaprod_Click` requiere atención: en modo crear o modificar puede actualizar líneas al recalcular Impuesto 1; por tanto, abrir para edición no es necesariamente una lectura pura.

### Riesgos y propuesta

- La comprobación del usuario y la actualización son operaciones separadas, por lo que dos clientes pueden observar el campo libre antes de escribirlo. **Propuesta no implementada:** adquirir la marca mediante una actualización condicionada y comprobar filas afectadas. Esto reduciría carreras entre peticiones API, pero no garantizaría exclusión frente a un VB6 que ya leyó el campo; comprobar la convivencia antes de adoptar el cambio.
- El campo permite NULL, aunque el default sea un espacio. **PENDIENTE:** determinar el comportamiento real de `Len(Trim(NULL))` en el entorno VB6 y definir su tratamiento en la API sin atribuirle comportamiento no verificado.
- El modo `navegar` debe devolverse con motivo y el frontend debe mostrarlo solo para lectura. Una escritura posterior contra un documento en modo navegar devuelve 409 según el SPEC.
- La rutina libera el campo al salir tras validar y guardar; un cierre inesperado puede dejarlo ocupado. **PENDIENTE:** definir cómo liberar la sesión sin sobrescribir el bloqueo de otro usuario, cómo manejar pestañas y fallos, y cómo actuar con bloqueos abandonados sin modificar el esquema ni liberar automáticamente los ajenos.
- La diferencia de período muestra una advertencia pero no impide modificar. Propuesta inicial: reproducirla y documentar la anomalía, mientras no haya evidencia que justifique cambiarla.
- **PENDIENTE:** comprobar las consecuencias de `On Error Resume Next` y la lista exacta de campos y operaciones de `BTNllenaprod_Click` antes de finalizar la API de apertura.

## Nivel 1: selección del cliente

### Fuentes

- `TXTdatos_LostFocus`, formulario VB6, línea original 11063, rama `Index = 0`.
- `RecuperarCLIENTE_COT`, operaciones ADO, línea original 34647.
- `ExisteCLIENTE`, operaciones ADO, línea original 1526.
- `BTNejecutar_Click` y `BTNsalir_Click`, formulario VB6, líneas originales 6348 y 7267.
- `Validaciones`, formulario VB6, línea original 11594.

### Comportamiento observado

Al salir del campo de cliente, VB6 quita espacios de los extremos y convierte el identificador a mayúsculas. `RecuperarCLIENTE_COT` consulta `CLIENTES` por empresa y `NITCLIE`. Si existe, antes de asignar los datos rechaza `CODTIPOCLIE` igual a `I01`, `I02` o `I03`. Las validaciones de permisos 390, 392, 213 y 339 no se activan con los permisos del escenario. La comprobación condicionada por `VCONF_USU_bodegaCLIE` tiene resultado favorable con la regla fija de `HabilitaUsuario` del escenario, aunque el valor de esa variable no se especifica aquí.

El formulario recibe, entre otros: `NOMCLIE` como nombre de consulta; `NITFACTURA`, `NOMFAC` y `DIRCLIE` para facturación y entrega; `CODVEN`; `LIMITECREDITO` y `DIASCREDITO`; `IMPUESTO1` y `NUMEROREG`; `TIPOCLIE` como tipo de precio; `LISTA`; y `DESCUENTO`. No confundir `TIPOCLIE`, usado como tipo de precio, con `CODTIPOCLIE`, usado en las restricciones I01/I02/I03. Al asignar días al documento, copia `DIASCREDITO` si está seleccionado crédito; en contado asigna cero.

Tras asignar los datos, la rutina ejecuta inmediatamente `UPDATE DOCUMENTOS SET NITCLIE = ...`: el código del cliente se persiste al seleccionarlo. En cambio, en `BTNejecutar_Click` y `BTNsalir_Click` se guardan `NITCLIE`, `DOC_NIT`, `DOC_NOMREF`, `CODVEN`, `DOC_DIASCREDITO`, `DOC_DIRENTREGA` y `DOC_IMPUESTO1` entre otros campos. La lista y el tipo de precio quedan en variables del formulario para procesos posteriores; no se debe afirmar que esta rutina las graba en la cabecera.

**Avance:** la API ahora expone la selección del cliente por proforma; tras validar el cliente escribe inmediatamente solo `NITCLIE`. Flutter la invoca al salir del campo o seleccionar el botón. La API conserva la comprobación de sesión ya existente, que es una diferencia documentada respecto a la sentencia VB6. La selección no dispara por sí misma `BTNllenaprod_Click`: en los extractos esta llamada ocurre al elegir contado o crédito.

Si la recuperación devuelve falso, el formulario muestra `NO Definido`, limpia el NIT y dirección mostrados, reinicia impuesto, crédito y descuento, y usa `VPAR_lista` y `VPAR_tipoprecio`. En esa rama no ejecuta el `UPDATE` de cliente. Más tarde, `Validaciones` llama a `ExisteCLIENTE` y rechaza guardar si no existe; esa función fuerza una intercalación sensible a mayúsculas/minúsculas, mientras que la consulta de recuperación no especifica intercalación. Un error dentro de `RecuperarCLIENTE_COT` también puede devolver falso; la API debe distinguir error de acceso de cliente no encontrado.

### Ejemplo y pendientes

Para `CLIE-CRED` de `datos_prueba.sql`, el vendedor es 2 y los días configurados son 30. Con el documento en contado, el valor inicial de días es 0; con crédito seleccionado, la rama asigna 30. Para `CLIE-IMP1`, el impuesto de ejemplo es 5 %. Para `CLIE-CF`, el código de cliente es `CLIE-CF` y el NIT de facturación es `CF`: son valores distintos.

**PENDIENTE:** comprobar con pruebas el tratamiento de columnas `NULL`, la colación real de la base y qué ocurre si cambia el cliente cuando existen líneas. Determinar el contrato y las escrituras de la API sin confundir la selección inmediata con el guardado completo. La base de prueba contiene valores ficticios; no se han ejecutado estas rutinas de VB6 contra ella.

## Nivel 1: vendedor y bodega

### Fuentes

- `Ndatos_LostFocus`, formulario VB6, línea original 9102; `RecuperarVENDEDOR`, operaciones ADO, línea original 2556.
- `TXTdatos_LostFocus`, formulario VB6, línea original 11063, rama `Index = 2`; `ExisteBODEGA`, operaciones ADO, línea original 1051.
- `NUMdocumento_KeyPress`, formulario VB6, línea original 10057; `Validaciones`, línea original 11594; `BTNejecutar_Click` y `BTNsalir_Click`, líneas originales 6348 y 7267.
- `ExisteVENDEDOR`, operaciones ADO, línea original 1767; `TXTABCdatos_KeyPress`, formulario VB6, línea original 10602.

### Vendedor

Al seleccionar un cliente, el formulario asigna al control de vendedor el `CODVEN` recuperado del cliente. En `Ndatos_LostFocus`, índice 0, consulta `VENDEDORES` por empresa y código y muestra `NOMVEN`, o `No Definido` si no lo recupera. Los controles de acceso de los permisos 390 y 392 están inactivos en el escenario; no debe inferirse que la pérdida de foco impide guardar un código inexistente: en la rutina examinada solo cambia el texto mostrado.

Flutter consulta al salir del campo y muestra `NOMVEN` o Vendedor no definido, siguiendo `Ndatos_LostFocus` (9102) y ADO `RecuperarVENDEDOR` (2556). Al guardar se comprueban cliente y vendedor. Se retiró la consulta duplicada de bodega en ese paso; la consulta se mantiene en la pérdida de foco.

Al guardar, `Validaciones` comprueba la existencia del vendedor por empresa y código, después de comprobar el cliente; `BTNejecutar_Click` y `BTNsalir_Click` guardan el código en `DOCUMENTOS.CODVEN`. La consulta de existencia no filtra `NOHABILITADOVEN`. Por separado, al comenzar el alta de producto, `TXTABCdatos_KeyPress` llama a `Vendedor_NO_HABILITADA`; esa rutina no se entrega y el escenario fija su resultado en `false`. No añadir a esta validación filtros no observados sin documentar la diferencia.

### Bodega

Al crear, `NUMdocumento_KeyPress` exige `TIPOTRAN = 'SAL'` y toma `TIPODOCUMENTOS.BODEGASALIDA` para la nueva cabecera. Si se cambia el campo, `TXTdatos_LostFocus` índice 2 elimina espacios en los extremos y consulta `BODEGAS` por empresa y código mediante `ExisteBODEGA`; muestra error si no existe. La comparación fuerza `SQL_Latin1_General_CP1_CS_AS`, sensible a mayúsculas y minúsculas. El permiso 150 para acceso del usuario a la bodega está inactivo en el escenario. La consulta de existencia no comprueba `NOHABILITADOBOD`.

La inserción inicial y los flujos de guardar y salir escriben la bodega en `DOCUMENTOS.BODEGASALIDA`. La validación examinada ocurre al salir del control; no se ha identificado en `Validaciones` una comprobación equivalente. **PENDIENTE:** completar el rastreo de caminos y decidir cómo el contrato HTTP preservará ese momento sin introducir una validación adicional inadvertida.

Flutter ahora consulta la bodega al salir del campo e informa si no existe. No reproduce el cambio de foco del control VB6; se retiró la validación adicional al guardar.

### Ejemplo y pruebas propuestas

El escenario de datos incluye vendedores 1 y 2 y la bodega `BOD01`, que también está configurada como salida del tipo `COT`. Probar un vendedor existente, uno inexistente, y el código 0; probar `BOD01`, una bodega inexistente y diferencias de mayúsculas; comprobar que las consultas quedan limitadas a la empresa y que un fallo de acceso a SQL no se presenta como si el registro no existiera. **PENDIENTE:** ejecutar las pruebas contra el comportamiento real de VB6 y completar los efectos de seleccionar otro cliente o bodega con líneas existentes.

## Nivel 1: fechas, condición y tipo de cambio

**Fuentes:** `FECHAdatos_LostFocus` (línea original 8682), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042), `NUMtipocambio_LostFocus` (10494), `Validaciones` (11594) y `BTNejecutar_Click` (6348), formulario.

- Al cambiar la fecha del documento con condición `CRE`, VB6 asigna los días de crédito del cliente y llama a `Ndatos_Change 1`. Con contado, calcula vencimiento sumando los días del control a la fecha. Al cambiar vencimiento, calcula la diferencia en días respecto a la fecha del documento. **PENDIENTE:** `Ndatos_Change` no está en el extracto; verificar sus efectos en lugar de inventarlos.
- **Criterio implementado, no paridad comprobada:** si no cambian cliente, condición ni fecha, se conservan los días, vencimiento e impuesto de la cabecera. Al seleccionar cliente, cambiar condición o modificar la fecha, se aplican los días observables del flujo y se supone vencimiento = fecha + días cuando se necesita el efecto de `Ndatos_Change`; este supuesto requiere el código faltante para confirmarse. En contado, al cambiar únicamente la fecha se conservan los días actuales como en `FECHAdatos_LostFocus`.
- Al elegir contado asigna `CON`, cero días y recalcula líneas/totales mediante `BTNllenaprod_Click`. Al elegir crédito asigna `CRE`, recupera los días del cliente y también recalcula. El permiso 109 no está activo: la interfaz deshabilita la edición de días y vencimiento en esas ramas. La restricción condicional de crédito por permiso 213 tampoco está activa.
- **Avance parcial:** al cambiar de condición, la interfaz solicita el recálculo de Impuesto 1 y muestra las líneas devueltas. El porcentaje proviene de la cabecera al abrir o del último cliente seleccionado en esa edición. La condición se persiste al guardar la cabecera. El recálculo de descuento automático y totales aún no está implementado; por ello no equivale a la rutina completa de VB6.
- La pérdida de foco de tipo de cambio rechaza valores menores que cero, no muestra una prohibición de cero. **PENDIENTE:** comprobar divisiones y otras validaciones antes de aceptar cero en una operación completa.
- `Validaciones` primero revisa el límite CF mayor a 2,500 cuando ambas banderas lo requieren; con dólares multiplica el total por el tipo de cambio. Luego, si fecha y período difieren, pide confirmación: el cliente de la API debe enviar esa decisión explícitamente. Después valida cliente y vendedor, en ese orden. Al guardar se escriben las fechas, días, condición y tipo de cambio. El buscador de proformas del SPEC no tiene una rutina equivalente en el extracto: filtrar por empresa y período es requisito del SPEC, no una regla probada en ese VB6.
- **Avance:** la API solicita confirmación explícita antes de guardar una fecha diferente al período; Flutter permite cancelar o confirmar. La comprobación del límite CF sigue pendiente porque depende de totales y del flujo `Validaciones` del nivel 3: la cabecera puede tener un total desactualizado. Se retiraron la validación adicional de bodega al guardar y la condición estricta de propiedad en la actualización. La liberación explícita sigue condicionada a la identidad web, y no se considera paridad confirmada.

### Hallazgo: los días de crédito dependen de los eventos de selección

**Fuente:** `OPcontado_GotFocus` (línea original 12034) y `OPcredito_GotFocus` (12042), `01_vb6/Cotizacion_extracto.frm.txt`. Al abrir, `NUMdocumento_KeyPress` (10057) recupera `DOC_DIASCREDITO`; posteriormente los eventos de selección pueden sustituirlo.

**Comportamiento observado en VB6:** elegir contado asigna cero días; elegir crédito asigna `Vdiascredito`, recuperado del cliente. Ambas rutinas llaman a `Ndatos_Change 1` y a `BTNllenaprod_Click`. Por tanto, la secuencia de eventos importa aunque la condición final sea igual a la condición con la que se abrió el documento.

**Ejemplo ilustrativo:** una proforma abierta en crédito conserva 45 días en su cabecera y el cliente tiene 30 días en el catálogo. Si se ejecutan los eventos contado y luego crédito, el control queda con 30 días. El extracto permite determinar esa asignación; no permite confirmar todos los efectos sobre vencimiento porque `Ndatos_Change` no está entregada. El ejemplo no proviene de una ejecución del VB6.

**Criterio de migración:** conservar el comportamiento de estos eventos de VB6; no sustituirlo por una supuesta mejora que preserve siempre los días históricos cuando la condición final coincida con la original. Este hallazgo no se clasifica como error del VB6.

**Diferencia corregida para el guardado:** Flutter conserva la señal `condicionSeleccionada` cuando se completa una selección de contado/crédito y la envía al guardar. `CabeceraService.ActualizarAsync` utiliza esa señal además de comparar los valores finales. En el ejemplo crédito → contado → crédito, se guardan los 30 días del cliente; para contado se guardan cero días. Guardar sin seleccionar condición conserva los días originales. La señal se conserva ante errores y confirmaciones pendientes y se limpia solo tras guardar correctamente. El cliente HTTP anterior, que no envía la señal, mantiene la comparación de valores finales. Las pruebas cubren la secuencia en el Cubit y el resultado del servicio con acceso a datos simulado; falta ejecutar esta secuencia completa contra SQL Server. Esto no acredita paridad de vencimiento ni del recálculo completo: `Ndatos_Change` sigue ausente y descuentos/totales siguen pendientes.

## Nivel 2: productos y cálculos

### Estado actual e integración de modificación (2026-12-05)

Esta sección actualiza los avances históricos de abajo: **alta y modificación conectadas**, eliminación pendiente. El nivel 2 no se declara terminado. El alta utiliza `AGREGAproducto` (ADO, original 2831) y el recálculo común utiliza `BTNllenaprod_Click` (formulario, original 6642). No se ejecutó VB6; la igualdad de todos los redondeos/casos límite continúa sin demostrarse.

**Alcance de esta entrega:** modificar un ítem existente de COT, producto ordinario, escenario GT/243; producto y medida permanecen fijos. Sin migraciones, tablas/columnas nuevas, movimiento de inventario, pruebas nuevas ni escrituras ejecutadas contra la BD durante el desarrollo. Se adaptaron solamente las firmas de los dobles existentes para mantener compatibilidad de compilación.

#### Rutinas y orden de validaciones

| Paso y fuente original | Regla conservada y adaptación |
|---|---|
| `BtnModificar_Click` 6953; carga 6977–7049 | Rechaza combos y carga la línea existente por empresa/tipo/número/ítem. La API comprueba modo editable, cierre y marca de uso con el mismo control del alta. No reutiliza los chequeos de duplicados, CF ni máximo de filas de una inserción. Combos y cálculos especiales permanecen fuera del alcance del SPEC. |
| `BtnModificar_Click` 7021 y 7075–7087 | Cantidad editable; precio base solo con permiso 5; factor de cambio según `PRODUCTOS.PRODTIPOCAMBIO`; descripción con `Not 212`; IVA con `Not 452`; descuento requiere `Not 275` y también no estar en solo lectura por 542/543. Con el escenario actual, precio y descuento de producto están bloqueados. |
| `Numabcdatos_LostFocus` 9807–9822 | Al cambiar cantidad se exige mayor que cero; al cambiar porcentaje de descuento no se admite negativo. No se aplica una nueva validación global de cantidad a una fila histórica sin un evento de cantidad. Números no finitos o textos inválidos se rechazan como adaptación de entrada HTTP. |
| `Numabcdatos_LostFocus` 9849–9861 | Cambio de cantidad consulta otra vez `BUSCA_PrecioProducto`; con 201 inactivo reemplaza precio base, recupera equivalencia y costo a cinco decimales con el factor actual de la línea. La consulta de una medida ya grabada no aplica los filtros del selector de alta (`VENTAMEDIDA`, bodega). Si la fila de precio falta, el evento deja precio base cero y conserva los demás controles según el extracto. |
| `Numabcdatos_LostFocus` 9862–9913 | Eventos 2/16/17 recalculan venta, cantidad de inventario, subtotal y total costo. Los eventos de descuento/IVA no vuelven a calcular todos esos valores. Se conserva el orden mediante una lista de cambios del formulario, sin aceptar subtotales/impuestos calculados por Flutter. |
| `BTNabcejecutar_Click` 5643–5660 | Recupera el producto y vuelve a consultar precio/costo antes de guardar. El costo se reemplaza; el total costo del panel no se vuelve a calcular en este paso. No se sustituye por la comparación de costo promedio del alta. |
| `BTNabcejecutar_Click` 5661–5734 | Primero máximo de descuento, después precio total unitario frente a costo. Si falta autorización de descuento se devuelve 400. Bajo costo sin clave admite confirmación explícita; si hay clave configurada responde 400, según SPEC §3.2. No se implementan claves ni autorizaciones. |
| `BTNabcejecutar_Click` 5735–5764 | Después mínimo de lista y luego mínimo público/mayorista condicionado a 537. Se conserva la fórmula propia de modificación. El permiso 537 está inactivo en el escenario; si se activa se rechaza explícitamente esa rama pendiente (`RecuperarDESCUENTO`) en vez de omitir la validación. |

#### Motor de cálculo de modificación

Fuente: `Numabcdatos_LostFocus` (original 9747; cálculos 9862–9913). `ImportesLineaGt.RecalcularModificacion` recibe el estado de la línea y el índice del control cambiado, y preserva los valores que ese evento no recalcula. No vuelve a aplicar la secuencia inicial de 542/543 del alta.

- Eventos 2/16/17: `precioVenta = Format(precioBase × factorLinea, ForDECIMALpre)`, `cantidadInv = Format(cantidad × equivalencia, 2)`, `subtotal = Format(cantidad × precioVenta, 2)`, `totalCosto = Format(cantidad × costoDelPanel, 2)`.
- Eventos 2/7/16/17: `descuentoProd = Format(subtotal × porcentajeProd / 100, 2)`. El evento 19 conserva ese valor anterior.
- Para los eventos anteriores y el 19: `subtotalProd = Format(subtotal − descuentoProd, 2)`, `descuentoDoc = Format(subtotalProd × porcentajeDoc / 100, 2)`, `descuentoTotal = Format(descuentoProd + descuentoDoc, 2)`, `base = Format(subtotal − descuentoTotal, 2)`.
- Con 243: `IVA = Format(Format(base × (1 + porcentajeIVA/100), 6) − base, 6)`. Con 247 e IVA positivo: `Impuesto1 = Format(Format(base × (1 + porcentajeImpuesto1/100), 2) − base, 2)`; de lo contrario cero. `total = Format(base + IVA ± Impuesto1, 2)` según `VPAR_impu1SR`.
- El porcentaje de Impuesto 1 representa `VporIMPUESTO1`: último cliente seleccionado en la edición o `DOC_IMPUESTO1` al abrir. El contexto conserva los controles actuales sin guardar previamente la cabecera.

**Ejemplos derivados del código, sin ejecución VB6:** base 123.45, IVA 12%, Impuesto 1 5%: el alta calcula Impuesto 1 intermedio 6.172500, la modificación 6.17. El recálculo posterior puede volver a escribir ese valor. Base 100, IVA 12, Impuesto 1 5, cantidad 1: el mínimo de lista compara 100 en el alta, pero 110 en modificación, porque usa `(117 − 12 + 5)/1`. No unificar estas fórmulas.

#### Contratos y escrituras reales

`AltaLineasService` es parcial: `AltaLineas.cs` conserva el alta y los helpers de precio/recálculo; `ModificacionLineas.cs` contiene preparación, reproducción de eventos y ejecución de edición. La lógica numérica está en dominio y las decisiones/orden en aplicación; Dapper solo consulta o asigna parámetros.

- `POST /api/proformas/{tipo}/{numero}/lineas/{item}/preparar-modificacion`: carga valores y permisos; solo lecturas.
- `POST .../lineas/{item}/calcular-modificacion`: vista previa; solo lecturas. Recibe `cambios:[{campo,valor},...]` en orden. Campos admitidos: 2 cantidad, 7 descuento%, 16 precio base, 17 factor, 19 IVA. Campos calculados, producto y medida no son entradas editables.
- `PUT .../lineas/{item}`: reproduce los mismos cambios desde la fila almacenada, valida y guarda. La descripción es un campo separado. Sin `contexto`, se usan los valores de cabecera guardados; Flutter envía el contexto actual del formulario.

Secuencia de `BTNabcejecutar_Click`, originales **5768–5836**:

1. UPDATE de `DOCPRODUCTOS` por `EMP_NIT/CODDOC/DOC_NUMERO/DOC_ITEM`. Asigna `CANTIDAD`, `VALOR_IDB`, `CANTIDADINV`, `EQUIVALE`, `SUBTOTAL`, `DESCUENTOPROD`, `PORDESCUPROD`, `SUBTOTALPROD`, `DESCUENTOFAC`, `PORDESCUFAC`, `TOTALDESCUENTO`, `COSTO`, `PRECIO`, `TOTALCOSTO`, `PRODPRECIO`, `TIPOCAMBIO`, `PORIVA`, `VALORIVA`, `VALORIMPU1`, `TIPOCLIE`, `LISTA`, `TOTALPRECIO`. Se calculan en aplicación/dominio; `VALOR_IDB = ROUND(cantidad × PRE_IDB × POR_IDB / 100, 2)` se adapta con redondeo alejándose de cero. Todos se pasan como parámetros, sin concatenar valores en SQL.
2. UPDATE separado de `DESCRIPCION`, equivalente al segundo `rs.Update` (originales 5798–5816). `DESEMPAQUE` solo se modifica en la rama especial 014, fuera del alcance. No se crea una transacción que agrupe ambos pasos.
3. `RecalcularAsync`, compartido con alta: Impuesto 1 por umbral de subtotal gravado 100; descuentos automáticos de 198/`VerificaTotal` (11733)/`ACTUALIZAdescuentoproductos` (11454); lectura final y acumulación. La transacción propia de aplicar descuentos, ya presente en VB6, se conserva. Con una fila se actualizan los datos limitados de cabecera de `BTNllenaprod_Click`; **no se escribe `DOC_TOTALVENTA`** en este flujo por decisión de paridad. Guardar los totales pertenece al flujo de nivel 3 observado.

Flutter añade **Modificar** en cada línea solo si el documento se puede editar. El modal carga valores de la API, conserva producto/medida, registra los cambios numéricos en orden y deja recalcular sin guardar. Muestra los importes anteriores como pendientes cuando se escribe un valor nuevo. Guardar actualiza tabla/totales con la respuesta. Tras un fallo parcial o una respuesta perdida bloquea reenvíos y ofrece cerrar/actualizar; no reintenta automáticamente.

#### Hallazgos y decisiones de integridad/concurrencia

| Hallazgo y fuente original | Decisión implementada / propuesta |
|---|---|
| SQL concatenado, `BTNabcejecutar_Click` 5768–5802 | **Corregido por requisito del SPEC**: SQL fijo y parámetros Dapper. No cambia el orden de negocio. |
| Importes, descripción y recálculo separados, `BTNabcejecutar_Click` 5768–5836 | **Replicado**. Si los importes ya se guardaron y falla lo siguiente, API devuelve 500 con título `Modificación parcial de línea`; el modal exige actualizar. Una transacción global queda solo como propuesta. |
| Última escritura gana: WHERE sin versión/valores previos, `BTNabcejecutar_Click` 5789 | **Replicado el riesgo**, no se añade bloqueo SQL ni control optimista. El chequeo de `USUARIOENUSO` es previo y no garantiza exclusión durante toda la operación. Propuesta: control de concurrencia aprobado por separado. |
| No comprueba filas afectadas, `BTNabcejecutar_Click` 5794 y 5812 | **Adaptación HTTP explícita:** cero filas en el primer UPDATE devuelve 404; si desaparece tras guardar importes, se comunica resultado parcial. No se agrega nueva atomicidad ni recuperación automática. |
| COSTO nuevo con TOTALCOSTO anterior, `BTNabcejecutar_Click` 5634, 5654, 5779–5781 | **Replicado**. Ejemplo cantidad 2/costo 10/total 20; una consulta final que devuelve costo 15 puede guardar costo 15/total 20. Recalcular 30 sería corrección propuesta, no aplicada. |
| Puntos, total precio financiero, totales de costo de inventario y timbre omitidos del UPDATE, `BTNabcejecutar_Click` 5768–5789; alta ADO `AGREGAproducto` 3693–3726 | **Replicadas las omisiones**: esos campos no se recalculan ni actualizan automáticamente al editar. Pueden quedar asociados a la cantidad anterior. IDB sí se actualiza según el original. |
| Mínimo de lista usa `+Impuesto1` y no convierte el mínimo con el cambio, `BTNabcejecutar_Click` 5743 | **Replicado**, separado del alta. Ejemplo 100 frente a 110 explicado arriba; no se corrige la fórmula. |
| Dos decimales para Impuesto 1, `Numabcdatos_LostFocus` 9902; alta ADO `AGREGAproducto` 3202 | **Replicado** antes del recálculo posterior; no se presenta como error corregido. |
| División por cero en mínimos, `BTNabcejecutar_Click` 5743/5759, frente a validación de cantidad en LostFocus 9816–9822 | Se rechaza el evento cantidad <=0. Una fila histórica de lista con cantidad cero se rechaza con 400 antes de dividir, en lugar de propagar un error aritmético. La rama 537 está pendiente e inactiva. |
| ToolTipText trunca TIPOCLIE a un carácter, `BtnModificar_Click` 7036; UPDATE `BTNabcejecutar_Click` 5787–5788 | **Replicado**: una línea LO se carga como L y al guardar persiste L con su lista existente; consultar otro precio no sustituye automáticamente esa etiqueta. |

**Supuestos/PENDIENTE:** comprobar empates y cultura de `Format`/`Val` frente a .NET y `ROUND` de SQL; NULL históricos (el modelo numérico actual materializa algunos como cero, incluidos campos IDB), cambios concurrentes de catálogo entre eventos, alcance de 537/393 y ramas fuera del escenario. La web agrupa los eventos válidos y los reproduce en el servidor desde la fila almacenada; catálogos cambiados entre vista previa y guardado pueden dar importes distintos, igual que la consulta final puede cambiar el costo. No se conserva en servidor una sesión completa de controles VB6. El orden se registra al dejar los campos; no se reproducen eventos de foco sin cambio de valor. No se añaden requisitos de autorización ni disponibilidad de stock nuevos.

**Hallazgo en la comprobación manual de COT 3:** una consulta GET de solo lectura confirmó que el ítem 1 `PROD01/UND`, descripción `Linea de prueba de impuesto`, conserva cantidad 1/precio 100/IVA calculado 12, pero tiene `EQUIVALE=0`, `PRODPRECIO=0`, `TIPOCAMBIO=0` y `PORIVA=0`. La línea de prueba antigua no contiene todos los datos de captura necesarios para editar. `BtnModificar_Click` (originales 7014, 7029–7031) carga esos valores sin reconstruirlos; `Numabcdatos_LostFocus` (9851–9867) vuelve a consultar precio al cambiar cantidad y multiplica precio base por el factor guardado. Por ello cantidad 2 produce subtotal cero cuando ese factor es cero. No se cambió la fórmula, no se sustituyó silenciosamente el factor por 1 y no se corrigieron datos de la BD. Para comprobar la edición, agregar una línea ordinaria mediante el alta web (con medida UND explícita), que graba los campos completos, y editar esa nueva línea. Reparar la fila antigua exige una decisión de corrección de datos separada; no se deducen IVA/factor históricos del catálogo actual automáticamente.

**Verificación de este avance:** compilación de API y dependencias en Release, sin restauración, correcta con 0 errores/advertencias. Análisis estático de Flutter sin errores/advertencias; avisos informativos de deprecación Material y estilo. No se ejecutaron tests ni escrituras SQL, no se creó una carpeta de pruebas y no se demuestra todavía la edición real en SQL/Flutter ni la paridad de ejecución con VB6. La guía manual es abrir una COT editable, modificar una línea ordinaria, usar Recalcular sin guardar, confirmar Guardar y volver a abrir para comprobar persistencia; su ejecución queda a cargo del usuario.

### Alta de línea: reglas y preparación de implementación (2026-12-05)

Registro histórico del análisis previo al alta; su estado de implementación queda actualizado por la sección anterior. No acredita ejecución de VB6. La secuencia es F `TXTABCdatos_KeyPress` (10602) → `COMBOmedida_LostFocus` (7984) → `NUMabcdatos_KeyPress` (9172) → ADO `AGREGAproducto` (2831) → F `BTNllenaprod_Click` (6642).

- **Selección y orden:** F `TXTABCdatos_KeyPress` (10602), índice 0, comprueba primero CF con total actual mayor que 2500 y ambas banderas activas (en dólares multiplica por cambio), vendedor no habilitado, duplicados condicionados a 287/648, máximo de líneas, existencia del producto, habilitación, acceso por marca/clase y medidas de venta. En el escenario, el vendedor no habilitado devuelve falso y los accesos devuelven verdadero; 287/648 están inactivos. No agregar una prohibición general de productos repetidos. La comprobación CF usa el total anterior a insertar, no el total proyectado: conservar y documentar ese momento.
- **Medidas:** F `TXTABCdatos_KeyPress` (10602) admite medidas con `VENTAMEDIDA=-1 OR VENTAMEDIDA=1`, ordena por código cuando 383 está inactivo y solo excluye `MEDIDANOHABILITADA` cuando 382 está activo. El DDL de `Precios` define `VENTAMEDIDA` como bit. **Diferencia actual:** `PreciosLineaRepository` excluye medidas por bodega incondicionalmente, aunque 382 no está activo. Ajustar esa condición antes de reutilizarlo para alta; no presentarla como regla incondicional de VB6. F `COMBOmedida_LostFocus` (7984) asigna precio, equivalencia y precio original.
- **Captura:** F `TXTABCdatos_KeyPress` (10602) inicia cantidad en 1 para producto ordinario, permite editar precio solo con permiso 5, descripción con `Not 212`, descuento con `Not 275` e IVA con `Not 452`; F `NUMabcdatos_KeyPress` (9172) decide el avance de foco con otros permisos. En el escenario el precio ordinario no es manual. Antes de insertar, el evento rechaza precio negativo si 248 está inactivo y rechaza descuento negativo en los índices examinados; no deducir una prohibición universal de cantidad cero/negativa a partir de validaciones no encontradas.
- **Precio:** ADO `BUSCA_PrecioProducto` (3761) obtiene producto/medida y tipo del cliente, aplica público, escala con umbral positivo, oferta inclusiva que puede reemplazar escala, especial/mayorista y luego listas/rangos según el camino. La consulta actual solo cubre una parte. Las ramas excluidas por SPEC, como historial, se documentan sin ampliar alcance.
- **Conversión e importes:** ADO `AGREGAproducto` (2831) vuelve a recuperar producto y medida, determina factor de cambio según producto/documento, transforma precio y costo y calcula cantidad equivalente. Para GT/243/247/suma, calcula subtotal y descuentos a 2 decimales, IVA e Impuesto 1 de alta a 6 y total a 2; Impuesto 1 solo si IVA positivo. Un cambio cero puede producir división entre cero en la rama de dólares: pendiente, no convertirlo silenciosamente en otro valor. La rutina interna maneja precio negativo, aunque el evento ordinario lo rechaza con los permisos del escenario.
- **Descuentos y autorización:** ADO `AGREGAproducto` (2831) aplica primero 542 y después consume el máximo con 543 en dos etapas. **Hallazgo:** la comprobación posterior compara el descuento de producto contra ese máximo ya reducido. Ejemplo P=10, D=15, M=20: tras 542 D=5; tras 543 queda máximo residual 5, y la comprobación `10 > 5` solicita autorización. No reemplazar por una comparación contra el máximo original como mejora. El núcleo `ImportesLineaGt` aún no implementa esa validación posterior. Donde corresponda clave, SPEC §3.2 exige 400 con el motivo, sin implementar claves. El control contra costo promedio y las excepciones requieren el mismo rastreo.
- **Escritura real:** ADO `AGREGAproducto` (2831) utiliza `rs.AddNew` y asignaciones seguidas de `rs.Update`; el INSERT anterior está comentado. Mapear todas las asignaciones y los defaults del DDL, incluyendo costos, puntos y campos auxiliares; no limitarse a cantidad/precio/total. El llamador pasa movimiento `NO`: no modifica saldos de inventario, aunque consulta costos y guarda cantidades/costos relacionados.
- **Ítem y colisión:** F `BTNllenaprod_Click` (6642) inicializa `Vitem_prod=0`, toma el primer ítem de una consulta descendente si hay líneas y al final suma 1. ADO `AGREGAproducto` (2831) recibe ese ítem; si ya existe, no inserta y aun así llega a devolver verdadero. Documentar el riesgo concurrente; no introducir reintentos ni garantías transaccionales nuevas sin una decisión explícita.
- **Contexto del formulario:** F `NUMabcdatos_KeyPress` (9172) pasa fecha, bodega, cambio, condición, descripción e impuestos de controles/variables, que pueden diferir de la cabecera aún no guardada. El contrato web debe representar ese contexto y hacer que el backend derive/valide lo que corresponde. No guardar automáticamente toda la cabecera antes del alta para simplificar la implementación: alteraría los momentos de escritura.
- **Después de insertar:** F `NUMabcdatos_KeyPress` (9172) llama a `BTNllenaprod_Click` (6642) y limpia producto/descripción. El recálculo puede escribir impuestos y ejecutar `VerificaTotal` (11733), permiso 198 activo. Completar esa dependencia y distinguir el resultado inmediato de `AGREGAproducto` del resultado final persistido. No declarar completos los totales ni cambiar su momento de escritura sin resolver la discrepancia ya documentada con SPEC §4.

**Plan de trabajo:** (1) cerrar matriz de validaciones/controles y mapa de columnas; (2) corregir la consulta parcial de medidas y ampliar producto, precio, conversión, costos y datos necesarios; (3) completar cálculo puro y validaciones aplicables con pruebas; (4) definir contratos y escrituras Dapper conservando la secuencia, documentando fronteras y riesgos; (5) conectar formulario de alta en Flutter sin cálculos locales; (6) integrar recálculo posterior y pruebas SQL del flujo completo, con estado/uso del documento, CF actual frente al proyectado, repetidos, máximo de líneas, descuentos 542/543, IVA cero/positivo, umbral 99.99/100, cantidades especiales, cambio cero y colisión de ítem. Es un plan, no funcionalidad terminada.

**Fuentes:** `TXTABCdatos_KeyPress` (10602), `COMBOmedida_LostFocus` (7984), `NUMabcdatos_KeyPress` (9172), `Numabcdatos_LostFocus` (9747), `BtnModificar_Click` (6953), `BTNborrar_Click` (5928), `BTNabcejecutar_Click` (5583) y `BTNllenaprod_Click` (6642), formulario; `AGREGAproducto` (2831), `BUSCA_PRODUCTO` (2640), `BUSCA_PrecioProducto` (3761), `RECUPERAR_PRECIOLISTA` (5396), `SubtotalPRODDoc` (26720) y `SubtotalDoc` (6842), operaciones ADO.

### Análisis detallado: alta frente a modificación

**Avance de resolución de precio:** `PrecioProducto` reproduce las ramas ordinarias de ADO `BUSCA_PrecioProducto` (3761): precio público, escala al alcanzar cantidad positiva configurada, oferta en fechas inclusivas después de escala, especial y mayorista. Devuelve precio a cinco decimales, tipo resultante y lista; si no hay cliente recuperado usa los valores del escenario. Fuente de las medidas de venta y su restricción por bodega: formulario `TXTABCdatos_KeyPress` (10602). El endpoint `POST /api/proformas/{tipo}/{numero}/precio-linea` lee la cabecera, cliente y producto/medida con SQL parametrizado y devuelve precio y datos de medida. Es una consulta; no graba líneas ni transforma aún el precio por moneda/tipo de cambio.

Las ramas de ADO `RECUPERAR_PRECIOLISTA` (5396), último precio de factura y rangos siguen pendientes: la consulta responde con un error explícito cuando requiere esas ramas, en lugar de sustituirlas silenciosamente por precio público. Esta restricción temporal es una limitación de migración, no una regla del VB6. Los permisos/ramas fuera del escenario y las particularidades de valores NULL siguen pendientes de verificación. No hay todavía formulario de alta conectado. Las diez pruebas nuevas del resolvedor cubren prioridad de oferta sobre escala, límites de fechas, tipos de cliente, fallback y ramas pendientes; la suite .NET pasó 66 pruebas y la API compiló. Esto no prueba la consulta contra SQL Server ni constituye alta/modificación/eliminación completa.

**Primer avance de código del nivel 2:** `Backend/src/Proformas.Domain/ImportesLineaGt.cs` implementa un núcleo puro de importes, sin HTTP ni BD, para GT, permisos 243/247/542/543 activos y suma de Impuesto 1. Fuente: ADO `AGREGAproducto` (2831), ramas de descuentos/importes; formulario `Numabcdatos_LostFocus` (9747), rama de cambios de cantidad/precio/porcentajes. Recibe precio de venta y costo ya resueltos; devuelve cantidad de inventario, porcentajes y valores de descuento, bases, IVA, Impuesto 1, total y costo. El alta considera precio negativo, tipo de precio O y producto B en las ramas observadas. No incorpora la selección de precio ni todas las variantes del panel de modificación.

Los cálculos usan `double`, como las variables Double observadas en VB6. La adaptación de `Format` mediante formato numérico de .NET es provisional: no se declara equivalencia en empates, cultura ni representaciones binarias límite. Se conserva el pendiente de caracterización de redondeos; no se cambió el esquema SQL. Las seis pruebas nuevas verifican ejemplos sin empates problemáticos, comparación alta/modificación, ajuste 542, tope 543, exento, equivalencia 12, cero y precio negativo. La suite .NET ejecutada tras este avance pasó 56 pruebas.

**Alcance:** este núcleo todavía no está conectado a endpoints, repositorios ni Flutter. No agrega, modifica ni elimina filas; no recalcula ni persiste totales de cabecera. Fuente para los trabajos pendientes: formulario `TXTABCdatos_KeyPress` (10602), `COMBOmedida_LostFocus` (7984), `NUMabcdatos_KeyPress` (9172), `BTNabcejecutar_Click` (5583), `BTNborrar_Click` (5928), `BTNllenaprod_Click` (6642). El siguiente paso es resolver producto/medida/precio y completar el mapa de escritura de `AGREGAproducto` (2831) antes de conectar el alta.

Este apartado describe el camino correspondiente al escenario entregado: país `GT`, permisos 243, 247, 542 y 543 activos, `VPAR_impu1SR = "S"`, cantidades y precios configurados a dos decimales. Las ramas de combos, inventario, recargo de tarjeta y cálculo especial están fuera de alcance según el SPEC; otras ramas de precios requieren su propio análisis. Las fórmulas siguientes son una lectura estática: aún no son evidencia de ejecución de VB6.

**Alta (`AGREGAproducto`, línea original 2831):**

1. Obtiene los datos del producto, el máximo de descuento, la medida, equivalencia y costo. El tipo de cambio aplicado depende de si el producto usa cambio y de si el documento está en dólares. Si el producto no usa tipo de cambio y el documento está en dólares, divide 1 entre el cambio: **PENDIENTE** comprobar el comportamiento cuando es cero. El campo de cabecera por sí solo no basta para asumir que siempre se multiplica por él.
2. Calcula precio de venta mediante el precio recibido, ajustes aplicables y cambio, con `ForDECIMALpre` (dos decimales en este escenario). Calcula cantidad de inventario como cantidad × equivalencia, usando `ForCantidad`; el escenario especifica dos decimales de cantidad.
3. El permiso 542 compara el porcentaje del documento `D` con el porcentaje inicial del producto `P`. Si `D - P >= 0`, deja `P` y sustituye `D` por `D - P`. Si `D - P < 0`, sustituye `P` por `D` y asigna `D = 0`. Esto es el comportamiento del código, aunque resulte inesperado.
4. Con el permiso 543, limita primero `P` al máximo del producto `M`, y después limita `D` a lo que resta de `M` tras `P`.
5. Calcula subtotal `S = Format(cantidad × precio, 2)`, descuento de producto `DP = Format(S × P / 100, 2)`, subtotal de producto `SP = Format(S - DP, 2)`, descuento de documento `DD = Format(SP × D / 100, 2)`, descuento total `DT = Format(DP + DD, 2)` y base `B = Format(S - DT, 2)`.
6. Con 243 activo, calcula IVA como `Format(Format(B × (1 + IVA% / 100), 6) - B, 6)`. Con 247 activo e IVA positivo calcula Impuesto 1 como `Format(Format(B × (1 + Imp1% / 100), 6) - B, 6)`; de lo contrario lo pone en cero. Con `VPAR_impu1SR = "S"` calcula `Format(B + IVA + Imp1, 2)` como total.
7. Luego comprueba reglas de autorización y costo, y agrega un registro `DOCPRODUCTOS` con los campos explícitamente asignados en el recordset. **PENDIENTE:** terminar el mapeo columna por columna y el cálculo de puntos/costos para cada tipo de producto admitido antes de implementar el alta.

**Modificación (`Numabcdatos_LostFocus`, línea original 9747; `BTNabcejecutar_Click`, línea original 5583):**

1. El panel toma equivalencia, cantidad, precio base y tipo de cambio de los índices 1, 2, 16 y 17. Cuando cambia cantidad, vuelve a buscar precio y equivalencia. Según el índice modificado recalcula precio de venta, cantidad de inventario, subtotal y costo.
2. Si cambia el valor de descuento del producto, deriva su porcentaje dividiendo por subtotal; si subtotal es cero divide entre 1. Si cambia el porcentaje o los datos relevantes, recalcula el valor. El descuento del documento se calcula sobre el subtotal después del descuento de producto. La rutina de edición mostrada no repite en esta etapa la misma secuencia de ajuste de 542/543 del alta; la comprobación de máximo se efectúa después en `BTNabcejecutar_Click`.
3. Recalcula la base y el IVA con seis decimales, pero Impuesto 1 con **dos decimales**, y después el total con dos. El evento solo recalcula ciertos valores para determinados índices; el orden de interacción del formulario puede afectar el estado del panel y debe probarse antes de decidir una interfaz de cálculo única.
4. `BTNabcejecutar_Click` valida el máximo de descuento y precio contra costo antes de actualizar explícitamente cantidad, equivalencia, importes, descuentos, costo, precio, tipo de cambio, IVA e Impuesto 1 en `DOCPRODUCTOS`. Algunas ramas solicitan confirmación y/o clave: la confirmación se envía como decisión explícita y el SPEC pide responder 400 cuando falte una autorización por clave.

**Ejemplo 542/543 — sin implementar corrección:** con `P = 10 %`, `D = 0 %` y `M = 20 %`, en el alta el permiso 542 toma la segunda rama y deja `P = 0 %`, `D = 0 %`. La modificación no contiene esa misma secuencia en `Numabcdatos_LostFocus`. No se debe cambiar esta regla por parecer extraña; es un hallazgo que requiere comparar ambas rutas completas y documentar la decisión de paridad.

**Ejemplo de precisión:** si la base es `100.01`, IVA `12 %` e Impuesto 1 `5 %`, el cálculo intermedio de IVA es `12.001200`; Impuesto 1 es `5.000500` en alta y `5.00` en modificación. Con suma de impuesto y el redondeo final correspondiente, ambos totales pueden mostrarse como `117.01`, aunque el valor intermedio difiera. `BTNllenaprod_Click` puede volver a escribir Impuesto 1 y total: hay que comparar los valores en base después del flujo completo. Estos números evitan un caso de empate de redondeo; no prueban la regla de `Format` para puntos medios.

**Próximas pruebas de caracterización:** número positivo y negativo, cantidad cero, producto exento, IVA positivo, máximos 0/10/20, descuentos de producto por encima y por debajo del de documento, subtotal gravado 99.99/100.00, documento en dólares con cambio cero, valores a mitad de centavo, equivalencia de medida distinta de 1 y ausencia de valores. Comparar alta, modificación y recálculo de cabecera, incluyendo las columnas realmente guardadas. Si no es posible ejecutar VB6, marcar el resultado como estimado a partir del extracto y no afirmar paridad probada.

El alta comprueba producto, habilitación, límite de líneas y disponibilidad de medida de venta, consulta precios según cliente, medida, fecha y condición, y llama a `AGREGAproducto` con movimiento de inventario `NO`. La modificación carga la línea y recalcula con los controles del panel; la eliminación prepara la línea y `BTNabcejecutar_Click` ejecuta la operación. Las decisiones de confirmación deben viajar expresamente desde el cliente; donde se requiera una clave, el SPEC exige 400 en vez de implementar la autorización.

Para el escenario GT, permisos 243/247 activos y `VPAR_impu1SR = 'S'`, el camino general calcula, en orden: precio de venta con tipo de cambio y formato configurado; subtotal cantidad × precio a 2 decimales; descuento de producto a 2; subtotal tras descuento de producto; descuento de documento sobre ese subtotal a 2; base = subtotal menos descuentos; IVA sobre la base a 6; Impuesto 1 solo si IVA > 0; total = base + IVA + Impuesto 1 a 2. El alta aplica también las ramas de los permisos 542 y 543 y puede modificar porcentajes por el máximo del producto. Esta descripción no sustituye el rastreo de cada rama de precio y cada campo del recordset.

**Diferencia verificable de fórmula:** el alta calcula Impuesto 1 a 6 decimales en `AGREGAproducto`; la modificación y la aplicación de descuento lo calculan a 2. Con base 100.01, Impuesto 1 de 5 % e IVA positivo, el valor intermedio esperado por esas fórmulas es 5.000500 en alta frente a 5.00 en modificación, antes del recálculo posterior de totales. `BTNllenaprod_Click` puede volver a actualizar las líneas y alterar ese valor: comparar la BD al final del flujo, no solo el cálculo intermedio. **PENDIENTE:** verificar empates de redondeo, conversiones de `Format`/`Double`, tipos SQL y resultado observado en VB6; no asumir que `decimal.Round` o `ROUND` de SQL reproducen todos los casos.

Con permiso 247 y modo crear/modificar, `BTNllenaprod_Click` utiliza `SubtotalPRODDoc` para evaluar el umbral 100. Con permiso 243, ese subtotal suma `SUBTOTALPROD - DESCUENTOFAC` de líneas con `VALORIVA > 0`. Si llega al umbral, actualiza Impuesto 1 y total de líneas gravadas; si no, pone Impuesto 1 a cero y recalcula totales de línea. Después acumula subtotal, descuentos, IVA, impuesto y otros importes, y redondea los impuestos agregados a 2 antes de calcular el total de cabecera en memoria. Cuando hay exactamente una fila, también actualiza algunos datos de cabecera; no concluir que esta rutina graba todos los totales en todos los casos. El SPEC pide persistirlos tras cambios: documentar la diferencia entre ese requisito y los momentos de escritura observados, y verificar el flujo completo.

## Nivel 3: guardar, evento y ciclo de vida

**Fuentes:** `Validaciones` (11594), `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267), `LlenarDatosEvento` (11784), `ActualizarDatosEvento` (11829), `BTNanular_Click` (5857), `BTNeliminar_Click` (6572) y `BTNdesactualiza_Click` (6129), formulario; `ActualizarEstatus` (7820), operaciones ADO.

- Guardar valida y actualiza cabecera; tanto guardar como salir liberan `USUARIOENUSO` en los caminos observados. Salir en modo crear/modificar también guarda; no es un descarte. Impresión y el cambio a `I` por imprimir están fuera de alcance.
- Evento: lectura y alta/actualización en `DOCCOTIZACION`. La rutina de actualización solo continúa si hay contenido en alguno de los controles 11 a 19; los campos 20 a 23 por sí solos no superan esa condición. No se observa borrado automático al dejar todo vacío. Mantener esta particularidad o documentar expresamente una corrección.
- Anular valida cliente y vendedor, pide confirmación, elimina líneas, actualiza cabecera con `DOC_ESTATUS = 'A'`, limpia usuario en uso y pone a cero los campos expresamente indicados; también elimina combos. No asumir que borra el evento o todos los totales: revisar la lista concreta de columnas.
- Eliminar pide confirmación y borra líneas, cabecera, estados, evento y combos. Si número + 1 equivale al correlativo actual, lo retrocede al número borrado. El manejo de `DOCESTATUS` está fuera de alcance según el SPEC; documentar esta delimitación al implementar. La reversión del correlativo necesita protección ante concurrencia.
- Reabrir establece `DOC_ESTATUS = 'O'` y llama a `ActualizarEstatus`; el detalle de estatus está fuera de alcance del SPEC. Probar estados permitidos y proteger el documento en uso sin inventar restricciones invisibles.

## Nivel 4: descuento de documento

**Fuentes:** `NUMdescuento_LostFocus` (10014), `BTNdescuentoejecutar_Click` (6159), `ACTUALIZAdescuentoproductos` (11454) y `VerificaTotal` (11733), formulario.

El porcentaje no puede ser negativo en la validación del control. Si supera el máximo de documento, se sigue la rama de autorización; ante una clave requerida la API debe rechazar con 400 según el SPEC. Con permiso 542 se resta al porcentaje solicitado el descuento de producto y se limita a cero; con 543 se limita al máximo restante del producto. Se calcula el descuento sobre `SUBTOTALPROD`, se actualizan descuentos, impuestos y total por línea; si una línea queda por debajo del costo, la transacción se revierte. Verificar cantidad cero antes de la división y documentar cualquier cambio respecto a VB6.

Con permiso 198, `VerificaTotal` consulta rangos de `DESCUENTOS` por empresa y tipo, ordenados por valor inicial, y selecciona el primero que contiene el total con ambos extremos incluidos. La rama de descuento del cliente requiere también permiso 639, inactivo en el escenario. El valor booleano de retorno y la doble llamada desde `BTNllenaprod_Click` requieren pruebas específicas para rangos vacíos, sin coincidencia y solapados.

## Plan para desarrollo y verificación

1. **Nivel 1:** contratos y contexto de sesión; configuración inyectada; consultas, creación y correlativo según la secuencia de VB6; apertura, lista y cabecera. Pruebas de número, cierre, tipo, estados, usuarios concurrentes y datos derivados.
2. **Nivel 2:** implementar por separado cálculo puro de alta/modificación/totales y acceso Dapper; comparar todas las columnas relevantes tras cada operación. Casos: impuesto positivo/cero, umbral 99.99/100, descuentos topados, equivalencia 12, cantidad cero, precios negativos y empates de redondeo.
3. **Nivel 3:** guardar/salir, evento, anular, eliminar y reabrir con transacciones y confirmaciones; verificar exactamente qué se borra y libera.
4. **Nivel 4:** descuento y rangos, con prueba de rollback cuando una sola línea falla y concurrencia durante la actualización.
5. Flutter consume reglas del backend y muestra carga, error y modo de solo lectura. Agregar pruebas de Cubit/Bloc; documentar llamadas durante edición. Entregar Swagger, ejemplos `.http` y arranque reproducible.

**Estado real actualizado:** nivel 1 implementado funcionalmente con diferencias y verificaciones pendientes; nivel 2 parcial con alta, modificación y recálculo posterior conectados, eliminación pendiente; niveles 3 y 4 sin implementación completa. La sección «Estado actual e integración de modificación» detalla la implementación y la evidencia de este avance. No se ha ejecutado VB6 ni demostrado paridad integral. No se ejecutaron nuevas pruebas ni escrituras a la BD para la modificación.

### Avance de implementación del nivel 1

Se implementaron consultas de tipos y listado del período, creación y liberación explícita del campo de uso. La inserción de cabecera se realiza primero y el incremento del correlativo se intenta en una transacción separada, como en VB6. El resultado de esa función no determina la respuesta de creación. **PENDIENTE:** pruebas comparativas con VB6, recuperación de bloqueos abandonados, pruebas automatizadas de integración y paridad de fechas.

Las reglas y la coordinación de la creación se encuentran en `DocumentosService`, en aplicación. Infraestructura conserva la conexión y el SQL parametrizado, expuestos mediante `ICreacionDocumento`. El incremento tiene su propia transacción, posterior a la inserción. Las pruebas unitarias simulan el acceso a datos para comprobar reglas y orden; no demuestran el comportamiento SQL ni la concurrencia con VB6.

### Apertura y cabecera: avance posterior

La API expone apertura, consulta de cliente y actualización de cabecera. Flutter usa `X-Sesion` para distinguir pestañas de un mismo usuario y libera al salir de forma explícita. Para compatibilidad con clientes anteriores el encabezado es opcional; no representa autenticación. Una caída o recarga puede dejar marcas abandonadas. La lectura del campo y su actualización no garantizan exclusión frente a accesos simultáneos; la mejora queda documentada como propuesta.

**Nivel 1 aún no se considera completamente validado:** se integró el recálculo de Impuesto 1 al abrir en modo editable para el escenario GT; falta el descuento automático de `BTNllenaprod_Click`. Los cambios de cabecera con líneas pueden dejar importes sin recalcular. También faltan pruebas comparativas con VB6, cierre inesperado de sesión y precisión del tratamiento de fechas y del cliente.

## Inventario de pendientes y funciones fuera de alcance

### Correcciones de los flujos conectados tras comparar el catálogo

- **C07:** la creación utiliza cambio 1 cuando la recuperación devuelve ausencia de valor. Fuente: ADO `RecuperarParametros` (221), llamado desde F `NUMdocumento_KeyPress` (10057). La interfaz actual del repositorio no distingue ausencia de fila de columna NULL; esa diferencia sigue pendiente y los errores de SQL no se transforman en ausencia.
- **C09:** Flutter envía `fechaHoraCliente` al crear y la API conserva esa fecha/hora local. Fuente: ADO `OBTENER_Fecha` (12747), `OBTENER_Hora` (12727), permiso 346 inactivo en el escenario. Para clientes HTTP anteriores que no envíen el valor se mantiene el reloj del servidor como compatibilidad explícita, no como paridad de escritorio.
- **H05:** ante 404 de selección se limpian NIT/dirección y se muestra NO Definido en facturación; un fallo de conexión no limpia los campos. Fuente: F `TXTdatos_LostFocus` (11063). Sigue pendiente reproducir todos los valores transitorios de impuesto/crédito/descuento de la rama fallida y sus efectos al recalcular.
- **H06:** la consulta de vendedor devuelve el nombre, no solo existencia. Fuente: F `Ndatos_LostFocus` (9102), ADO `RecuperarVENDEDOR` (2556).
- **V02, parte de cabecera:** la flecha usa el guardado/confirmación de la cabecera antes de liberar y navegar. Si falla, conserva el documento abierto y no libera su marca. Fuente: F `BTNsalir_Click` (7267). No equivale todavía al flujo completo de VB6: siguen pendientes totales, evento y las demás operaciones de niveles posteriores.

Se retiraron la condición estricta de propiedad de la sesión en selección/actualización/recálculo y la consulta adicional de bodega al guardar; se mantiene el modo de solo lectura por estado, cierre o uso por otra identidad. La liberación explícita conserva su condición de propietario y sigue siendo una diferencia documentada. Tampoco se consideran migrados los descuentos automáticos, el control CF con totales completos ni las operaciones de línea que aún no están conectadas. La verificación automatizada usa repositorios simulados y no sustituye ejecutar los flujos contra SQL Server.

Referencia: `SPEC.md`, secciones 3.2 y 4, y `03_escenario/escenario.json`. Este inventario distingue lo que la prueba excluye de lo que sí pide y aún falta. No se ha ejecutado el VB6 para comprobar paridad.

### Nivel 1: funcionalidades requeridas pendientes de completar o verificar

Avance posterior: al abrir, si `DOC_FVENCE` es NULL, la API devuelve como vencimiento la fecha del documento sin cambiar el valor almacenado. Al consultar un cliente, Flutter muestra su tipo y lista de precio, Impuesto 1 y días de crédito. Estas modificaciones no completan el recálculo de líneas ni demuestran paridad integral.

La apertura también devuelve los datos derivados del cliente existente, si se encuentra en el catálogo; si ya no existe, conserva el código de cabecera y permite abrir sin datos derivados. La pantalla muestra estos datos y los días y vencimiento recibidos al abrir. Pruebas unitarias comprueban ambos casos de cliente; no sustituyen una prueba de integración con SQL Server.

El recálculo de Impuesto 1 de la rama GT con permisos 243 y 247 y `VPAR_impu1SR = S` está conectado a la apertura editable y al cambio de condición. Fuente: formulario `BTNllenaprod_Click` (6642), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042); ADO `SubtotalPRODDoc` (26720). Aplicación decide el umbral; SQL Server ejecuta la fórmula sobre columnas `float`, con parámetros y `CAST` decimal como en VB6. La marca de uso se confirma antes del recálculo, que se ejecuta en una transacción separada; falta comparar los límites de error y las operaciones posteriores con VB6. La implementación aislada con `decimal` sirve para estudiar la fórmula, pero no realiza la escritura de producción. Falta integrar `VerificaTotal` (11733), descuento automático y recálculo completo de los efectos de cabecera.

Se comprobó una fórmula en SQL Server, sin leer ni modificar datos: base `float` 100.01, IVA 12.0012 y tasa 5 % dan impuesto aproximado 5.0005 y total 117.0117. Esto no valida el flujo completo, umbrales ni descuentos.

| Funcionalidad o rutina | Estado y motivo |
|---|---|
| Abrir una proforma y `BTNllenaprod_Click` | La API devuelve cabecera, líneas y modo; en modo editable recalcula Impuesto 1 para el escenario GT. Falta el descuento automático y validar el flujo completo contra SQL Server. Su implementación completa pertenece al nivel 2, pero afecta la paridad de apertura del nivel 1 cuando existen líneas. |
| `TXTdatos_LostFocus` y cambios de condición | Seleccionar cliente guarda `NITCLIE`; cambiar condición solicita el recálculo parcial de Impuesto 1. Faltan descuento automático, totales, el comportamiento completo si falla la selección y pruebas de integración sobre líneas existentes. |
| `FECHAdatos_LostFocus` y `Ndatos_Change` | `Ndatos_Change` es invocada pero no está en los extractos; no se pueden verificar todos sus efectos con el material entregado. La implementación actual calcula el vencimiento sumando días a la fecha: hay que contrastar esa interpretación y documentar cualquier diferencia. |
| Apertura y control de uso | Se determina modo y se marca el documento, pero faltan pruebas de integración y paridad de estados, períodos, sesiones simultáneas y cierre inesperado. La liberación explícita no resuelve por sí sola una sesión abandonada. |
| Crear, listar y actualizar cabecera | Las operaciones existen, pero su presencia no demuestra todas las validaciones, campos y efectos del SPEC y VB6. Faltan pruebas de integración y comparación de casos normales y de borde. |

### Exclusiones y sustituciones indicadas por el SPEC

| Función o grupo | Tratamiento y razón |
|---|---|
| `PermiteAcceso` y variables globales | Usar permisos y parámetros del escenario; no construir el sistema original de permisos. Solo los permisos listados están activos. |
| `HabilitaUsuario`, `Vendedor_NO_HABILITADA`, `Usuario_PRODacceso*`, `BUSCA_VENDEDOR_CONFUSUARIO` | Aplicar los valores fijos indicados en el escenario; los mecanismos originales de permisos por usuario no forman parte de la prueba. |
| `CLAVE`, `ClaveOPE`, `BUSCA_AUTORIZACION_Doc`, `RecuperarclaveVENDEDOR` | No implementar claves. Cuando una operación requiera autorización, devolver HTTP 400 indicando cuál falta; esta respuesta debe implementarse y probarse en las ramas que la alcancen. |
| `IngresoCamposADICIONALES`, `TIENE_CAMPOSABLIGATORIOS`, `BTNcamposADICIONALES_Click` | Campos adicionales fuera de alcance; `TIENE_CAMPOSABLIGATORIOS` se sustituye por `false` según el escenario. |
| Impresión Crystal/Jasper | Fuera de alcance, incluido el cambio a estatus `I` causado por imprimir. |
| `BUSCAexistencia`, reservas, combos, recetas, roscas, cortes y actualización de inventario | Fuera de alcance o sin efecto según el escenario; no hay combos ni cálculos especiales en los datos de prueba y la proforma llama al alta sin movimiento de inventario. |
| Recargo por tarjeta, utilidad, historial de precios, consulta de NIT a SAT y saldo vencido | Fuera de alcance; donde corresponda se emplea el resultado fijo del escenario. |
| `DOCESTATUS`, grilla de estatus y bitácora | Fuera de alcance; `CrearBITACORA` no tiene efecto, con registro opcional en log. Esto no excluye respetar el estatus principal del documento requerido por otros flujos. |
| `Desplegar_ADOErrors`, `Apariencia`, `CAMBIO_DE_TITULOS` | Son rutinas propias de interfaz; no requieren reproducción literal en la API. |

Las operaciones de líneas y totales, guardar y ciclo de vida, evento y descuento de documento **sí están dentro del SPEC**: corresponden a los niveles 2, 3 y 4 y siguen pendientes, no se consideran exclusiones.
