# Análisis de migración: proformas

Documento de análisis para orientar el desarrollo. La implementación y las pruebas de paridad aún están pendientes. Las decisiones sujetas a evidencia adicional se identifican como `PENDIENTE`.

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

Flutter consulta al salir del campo e informa si el vendedor existe; todavía no muestra `NOMVEN`. Al guardar, aplicación comprueba cliente y vendedor antes de bodega. La comprobación de bodega también se ejecuta al guardar, a diferencia del evento de pérdida de foco observado en VB6: es una diferencia pendiente de resolver y no debe presentarse como paridad exacta.

Al guardar, `Validaciones` comprueba la existencia del vendedor por empresa y código, después de comprobar el cliente; `BTNejecutar_Click` y `BTNsalir_Click` guardan el código en `DOCUMENTOS.CODVEN`. La consulta de existencia no filtra `NOHABILITADOVEN`. Por separado, al comenzar el alta de producto, `TXTABCdatos_KeyPress` llama a `Vendedor_NO_HABILITADA`; esa rutina no se entrega y el escenario fija su resultado en `false`. No añadir a esta validación filtros no observados sin documentar la diferencia.

### Bodega

Al crear, `NUMdocumento_KeyPress` exige `TIPOTRAN = 'SAL'` y toma `TIPODOCUMENTOS.BODEGASALIDA` para la nueva cabecera. Si se cambia el campo, `TXTdatos_LostFocus` índice 2 elimina espacios en los extremos y consulta `BODEGAS` por empresa y código mediante `ExisteBODEGA`; muestra error si no existe. La comparación fuerza `SQL_Latin1_General_CP1_CS_AS`, sensible a mayúsculas y minúsculas. El permiso 150 para acceso del usuario a la bodega está inactivo en el escenario. La consulta de existencia no comprueba `NOHABILITADOBOD`.

La inserción inicial y los flujos de guardar y salir escriben la bodega en `DOCUMENTOS.BODEGASALIDA`. La validación examinada ocurre al salir del control; no se ha identificado en `Validaciones` una comprobación equivalente. **PENDIENTE:** completar el rastreo de caminos y decidir cómo el contrato HTTP preservará ese momento sin introducir una validación adicional inadvertida.

Flutter ahora consulta la bodega al salir del campo e informa si no existe. No reproduce el cambio de foco del control VB6; sigue vigente la validación adicional al guardar indicada arriba.

### Ejemplo y pruebas propuestas

El escenario de datos incluye vendedores 1 y 2 y la bodega `BOD01`, que también está configurada como salida del tipo `COT`. Probar un vendedor existente, uno inexistente, y el código 0; probar `BOD01`, una bodega inexistente y diferencias de mayúsculas; comprobar que las consultas quedan limitadas a la empresa y que un fallo de acceso a SQL no se presenta como si el registro no existiera. **PENDIENTE:** ejecutar las pruebas contra el comportamiento real de VB6 y completar los efectos de seleccionar otro cliente o bodega con líneas existentes.

## Nivel 1: fechas, condición y tipo de cambio

**Fuentes:** `FECHAdatos_LostFocus` (línea original 8682), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042), `NUMtipocambio_LostFocus` (10494), `Validaciones` (11594) y `BTNejecutar_Click` (6348), formulario.

- Al cambiar la fecha del documento con condición `CRE`, VB6 asigna los días de crédito del cliente y llama a `Ndatos_Change 1`. Con contado, calcula vencimiento sumando los días del control a la fecha. Al cambiar vencimiento, calcula la diferencia en días respecto a la fecha del documento. **PENDIENTE:** `Ndatos_Change` no está en el extracto; verificar sus efectos en lugar de inventarlos.
- Al elegir contado asigna `CON`, cero días y recalcula líneas/totales mediante `BTNllenaprod_Click`. Al elegir crédito asigna `CRE`, recupera los días del cliente y también recalcula. El permiso 109 no está activo: la interfaz deshabilita la edición de días y vencimiento en esas ramas. La restricción condicional de crédito por permiso 213 tampoco está activa.
- **Avance parcial:** al cambiar de condición, la interfaz solicita el recálculo de Impuesto 1 y muestra las líneas devueltas. El porcentaje proviene de la cabecera al abrir o del último cliente seleccionado en esa edición. La condición se persiste al guardar la cabecera. El recálculo de descuento automático y totales aún no está implementado; por ello no equivale a la rutina completa de VB6.
- La pérdida de foco de tipo de cambio rechaza valores menores que cero, no muestra una prohibición de cero. **PENDIENTE:** comprobar divisiones y otras validaciones antes de aceptar cero en una operación completa.
- `Validaciones` primero revisa el límite CF mayor a 2,500 cuando ambas banderas lo requieren; con dólares multiplica el total por el tipo de cambio. Luego, si fecha y período difieren, pide confirmación: el cliente de la API debe enviar esa decisión explícitamente. Después valida cliente y vendedor, en ese orden. Al guardar se escriben las fechas, días, condición y tipo de cambio. El buscador de proformas del SPEC no tiene una rutina equivalente en el extracto: filtrar por empresa y período es requisito del SPEC, no una regla probada en ese VB6.

## Nivel 2: productos y cálculos

**Fuentes:** `TXTABCdatos_KeyPress` (10602), `COMBOmedida_LostFocus` (7984), `NUMabcdatos_KeyPress` (9172), `Numabcdatos_LostFocus` (9747), `BtnModificar_Click` (6953), `BTNborrar_Click` (5928), `BTNabcejecutar_Click` (5583) y `BTNllenaprod_Click` (6642), formulario; `AGREGAproducto` (2831), `BUSCA_PRODUCTO` (2640), `BUSCA_PrecioProducto` (3761), `RECUPERAR_PRECIOLISTA` (5396), `SubtotalPRODDoc` (26720) y `SubtotalDoc` (6842), operaciones ADO.

### Análisis detallado: alta frente a modificación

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

**Estado real:** análisis de rutas principales completado para planificar; el nivel 1 está parcialmente implementado y los niveles 2 a 4 están pendientes. No se ha ejecutado VB6 ni se han comprobado resultados de paridad. **PENDIENTE antes de cada implementación:** completar las ramas y campos pertinentes, resolver funciones no entregadas sin inventar comportamiento, ejecutar pruebas de base y documentar divergencias. Las pruebas de datos existentes aún no incluyen rangos de descuento.

### Avance de implementación del nivel 1

Se implementaron consultas de tipos y listado del período, creación y liberación explícita del campo de uso. La inserción de cabecera se realiza primero y el incremento del correlativo se intenta en una transacción separada, como en VB6. El resultado de esa función no determina la respuesta de creación. **PENDIENTE:** pruebas comparativas con VB6, recuperación de bloqueos abandonados, pruebas automatizadas de integración y paridad de fechas.

Las reglas y la coordinación de la creación se encuentran en `DocumentosService`, en aplicación. Infraestructura conserva la conexión y el SQL parametrizado, expuestos mediante `ICreacionDocumento`. El incremento tiene su propia transacción, posterior a la inserción. Las pruebas unitarias simulan el acceso a datos para comprobar reglas y orden; no demuestran el comportamiento SQL ni la concurrencia con VB6.

### Apertura y cabecera: avance posterior

La API expone apertura, consulta de cliente y actualización de cabecera. Flutter usa `X-Sesion` para distinguir pestañas de un mismo usuario y libera al salir de forma explícita. Para compatibilidad con clientes anteriores el encabezado es opcional; no representa autenticación. Una caída o recarga puede dejar marcas abandonadas. La lectura del campo y su actualización no garantizan exclusión frente a accesos simultáneos; la mejora queda documentada como propuesta.

**Nivel 1 aún no se considera completamente validado:** se integró el recálculo de Impuesto 1 al abrir en modo editable para el escenario GT; falta el descuento automático de `BTNllenaprod_Click`. Los cambios de cabecera con líneas pueden dejar importes sin recalcular. También faltan pruebas comparativas con VB6, cierre inesperado de sesión y precisión del tratamiento de fechas y del cliente.

## Inventario de pendientes y funciones fuera de alcance

Referencia: `SPEC.md`, secciones 3.2 y 4, y `03_escenario/escenario.json`. Este inventario distingue lo que la prueba excluye de lo que sí pide y aún falta. No se ha ejecutado el VB6 para comprobar paridad.

### Nivel 1: funcionalidades requeridas pendientes de completar o verificar

Avance posterior: al abrir, si `DOC_FVENCE` es NULL, la API devuelve como vencimiento la fecha del documento sin cambiar el valor almacenado. Al consultar un cliente, Flutter muestra su tipo y lista de precio, Impuesto 1 y días de crédito. Estas modificaciones no completan el recálculo de líneas ni demuestran paridad integral.

La apertura también devuelve los datos derivados del cliente existente, si se encuentra en el catálogo; si ya no existe, conserva el código de cabecera y permite abrir sin datos derivados. La pantalla muestra estos datos y los días y vencimiento recibidos al abrir. Pruebas unitarias comprueban ambos casos de cliente; no sustituyen una prueba de integración con SQL Server.

El recálculo de Impuesto 1 de la rama GT con permisos 243 y 247 y `VPAR_impu1SR = S` está conectado a la apertura editable. Aplicación decide el umbral; SQL Server ejecuta la fórmula original sobre columnas `float`, con parámetros y `CAST` decimal como en VB6. La marca de uso se confirma antes del recálculo, que se ejecuta en una transacción separada; falta comparar los límites de error y las operaciones posteriores con VB6. La implementación aislada con `decimal` sirve para estudiar la fórmula, pero no realiza la escritura de producción. Falta integrar `VerificaTotal` y el descuento automático (permiso 198), y recalcular al cambiar la cabecera.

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
