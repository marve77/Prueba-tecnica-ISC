# Análisis de migración: proformas

Estado de entrega: 2026-12-05. Nivel 1 implementado funcionalmente con supuestos y diferencias explícitos; nivel 2 parcial con alta, modificación y recálculo posterior. Eliminación de línea y niveles 3/4 completos no implementados. Se detiene el desarrollo en este alcance por decisión del candidato. No se ejecutó VB6 ni se demuestra paridad integral contra su ejecutable.

Este documento describe el estado actual; no acumula estados históricos contradictorios. La evaluación prioriza comprensión y fidelidad: cada regla distingue el comportamiento observado, la adaptación web y sus límites. La IA asistió el desarrollo; el candidato debe poder recorrer y defender las operaciones y el código entregado.

## 1. Fuentes y criterios de lectura

Las líneas originales proceden de los separadores `=====`, no de la posición actual dentro de los extractos. Las referencias abreviadas son:

| Referencia | Archivo del paquete original proporcionado al candidato |
|---|---|
| F | `01_vb6/Cotizacion_extracto.frm.txt` |
| ADO | `01_vb6/OperacionesADO_extracto.bas.txt` |
| G | `01_vb6/FuncionesGenerales_extracto.bas.txt` |
| Escenario | `03_escenario/escenario.json` |
| DDL | `02_bd/tablas/` |

El paquete se ubica normalmente junto al repositorio en `../ENTREGA_DEV_Prueba_Proformas/`. El evaluador necesita los extractos y DDL originales para contrastar las citas; no se inventaron rutinas para funcionalidades que solo exige el SPEC, como el listado web. [CONTEXTO_VB6.md](CONTEXTO_VB6.md) contiene el mapa de rutinas y dependencias. Este informe es autocontenido respecto a las reglas y hallazgos trabajados y no depende del antiguo enlace a un catálogo fuera del repositorio.

Se aplican R1–R4 del SPEC: documentar toda diferencia; no crear tablas, columnas, vistas, SP, funciones ni triggers; ejecutar cálculos en backend; usar el DDL entregado como fuente de verdad. Las propuestas de mejora transaccional permanecen propuestas, no comportamiento implementado.

## 2. Hasta dónde llegó

| Nivel/operación | Estado actual | Límite y siguiente paso |
|---|---|---|
| 1: crear, abrir, listar y actualizar cabecera | Funcional en .NET/Flutter; pruebas unitarias de reglas y coordinación | No afirmar paridad completa: vencimiento supuesto, cliente fallido/NULL y efectos completos de apertura/condición siguen limitados. |
| 2: agregar línea | Conectado de extremo a extremo para escenario GT/243, producto ordinario y ramas de precio admitidas | Caracterización completa VB6/SQL y empates de redondeo pendientes. |
| 2: modificar línea | Preparación, vista previa y guardado conectados; pruebas del servicio, cálculo real y Cubit | Se preservan los hallazgos de la edición; falta prueba final contra SQL/VB6. |
| 2: eliminar línea | No implementado | Analizar/conectar F `BTNborrar_Click` (5928) y rama eliminar de `BTNabcejecutar_Click` (5583), incluidos dependientes alcanzables. |
| 2: totales | Dominio puro y recálculo posterior al alta/modificación, impuestos y descuento automático | No se persiste `DOC_TOTALVENTA` aquí por la decisión de seguir el momento de escritura observado. Apertura y condición solo ejecutan el recálculo de Impuesto 1 implementado. |
| 3: guardar completo, evento, anular, eliminar documento y reabrir | No implementado como nivel | Guardar cabecera y liberar al salir son piezas parciales; no equivalen a todo F `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267), evento (11784/11829), anular (5857), eliminar (6572), desactualizar (6129). |
| 4: descuento manual de documento | No implementado como operación de usuario | Existe descuento automático 198 como dependencia del nivel 2. No equivale a completar `BTNdescuentoejecutar_Click` (6159). |

La continuación sería eliminar línea, terminar el recorrido de totales/apertura/condición, nivel 3 y después descuento manual. Los riesgos de concurrencia se mejorarían solo con una decisión separada y comparación con el legado.

## 3. Configuración, arquitectura y contratos

Fuente de permisos: G `PermiteAcceso` (1125), sustituido por el escenario: solo 198, 240, 243, 247, 542 y 543 activos. `PermisosEscenario` implementa el único punto `IPermisos.PermiteAcceso`; parámetros y sustituciones fijas se inyectan desde `appsettings.json`. No se implementa seguridad de usuarios ni JWT. Empresa/usuario/año/mes llegan centralizados por `FiltroSesion`. `X-Sesion` opcional distingue pestañas; no autentica al usuario.

Minimal APIs y Swagger están en API; aplicación coordina consultas, permisos y escrituras; dominio calcula sin HTTP ni BD; infraestructura usa Dapper con SQL fijo y parámetros. Los cálculos productivos de apertura/condición se trasladaron desde infraestructura a `ImpuestoApertura.Recalcular`; no se cambiaron sus dos fronteras transaccionales de apertura. Los SQL de recálculo solo leen columnas y asignan resultados.

Errores: reglas/confirmaciones/autorización requerida 400, recurso inexistente 404, documento no editable 409; fallos técnicos 500 sin SQL ni excepción interna. Un fallo posterior al alta o al UPDATE de modificación devuelve un problema explícito de guardado parcial. La web exige actualizar el detalle antes de reenviar si el resultado es parcial o incierto.

## 4. Nivel 1: reglas, valores y escrituras

### 4.1 Crear y listar

| Fuente original | Regla y adaptación actual |
|---|---|
| F `LLENAtipodedocumentos` (8838) | Tipos de la empresa, `TIPODOC=COT`, `TD_NOHABILITADO=0`, orden por código; permiso 150 inactivo. El listado de proformas por empresa/período es requisito del SPEC. |
| F `NUMdocumento_KeyPress` (10057) | Orden: tipo/número obligatorios y longitudes; tipo COT/SAL; restricciones del correlativo numérico (dígitos, sin cero inicial); buscar documento; cierre del período; número frente a correlativo. Mayor al correlativo se rechaza salvo tipo alfanumérico A; menor se rechaza si `VERIFICACORRELATIVO`. |
| ADO `ExisteCierre` (5591) | Consulta año/mes globales del proceso, aunque reciba parámetros; API usa período de sesión. No usa implícitamente el período de la fecha escrita. |
| ADO `ObtenerCorrelativoDOCUMENTO` (2209), F `BTNcorrelativoDOC_Click` (6053) | Consultar el correlativo no lo consume. `Format(numero,"@@@@@@@@@@")` alinea con espacios hasta diez caracteres; API usa `PadLeft(10)`. |
| ADO `RecuperarParametros` (221), `OBTENER_Fecha` (12747), `OBTENER_Hora` (12727) | Permiso 346 inactivo: VB6 usa reloj del cliente. Flutter envía `fechaHoraCliente`; API lo conserva. Cliente HTTP antiguo sin ese campo usa reloj del servidor: adaptación explícita. Cambio ausente se resuelve a 1; el repositorio no distingue fila ausente de columna NULL: pendiente. |
| F `NUMdocumento_KeyPress` (10057), ADO `IncrementarCorrelativoDOCUMENTO` (2238) | Inserta cabecera inmediatamente. Después intenta incrementar correlativo en su transacción separada, condicionado a que aún coincida. El llamador ignora su resultado, como VB6. |

Escritura inicial en `DOCUMENTOS`: empresa/año/mes de sesión, tipo, número alineado, fecha y vencimiento iguales a la fecha del cliente, hora del cliente, bodega del tipo, `DOC_ESTATUS='O'`, cambio recuperado, usuario, `USUARIOENUSO` e indicador contado/crédito. Condición: `TD_CONCRE` si es CON/CRE, si no `VPAR_concre`. El resto usa defaults del DDL. Fuente: F `NUMdocumento_KeyPress` (10057), rama nueva. Después actualiza `TIPODOCUMENTOS.CORRELATIVO=CORRELATIVO+1` e `ISC_ORIGEN` con identidad web; el origen de escritorio no es idéntico.

Ejemplo: correlativo 1, período 12/2026, EMP-PRUEBA/COT, BOD01, cambio 7.8: número 1 se almacena como nueve espacios y `1`. Si el incremento condicionado se ejecuta, queda 2. La fecha no se obtiene del período de proceso. Fuente: F `NUMdocumento_KeyPress` (10057), ADO `IncrementarCorrelativoDOCUMENTO` (2238).

### 4.2 Abrir, modo y uso

F `NUMdocumento_KeyPress` (10057), rama existente: valida COT/SAL y busca por empresa/tipo/número. Estado A permite navegar y avisa anulación; I/F/T permiten navegar; cierre de período o usuario en uso distinto impiden modificar. Otros estados permiten modificar. El período diferente genera una advertencia en las ramas observadas, no un rechazo de edición. No se infieren nombres no demostrados para I/F/T.

Si se puede editar, se escribe `USUARIOENUSO` y se confirma antes del recálculo. Luego se recuperan líneas y cliente. Si el vencimiento es NULL se muestra la fecha del documento sin persistir esa sustitución. Fuente: F `NUMdocumento_KeyPress` (10057), `BTNllenaprod_Click` (6642).

La apertura web devuelve cabecera, líneas, modo, motivo y aviso de período. En modo editable ejecuta el recálculo de Impuesto 1 de §6. El descuento automático de toda la rutina no está integrado en apertura/condición. `GET .../lineas` devuelve totales calculados sin tomar marca ni escribir. Son contratos distintos, no afirmar que abrir sea una lectura pura.

### 4.3 Cliente y datos derivados

F `TXTdatos_LostFocus` (11063), índice 0; ADO `RecuperarCLIENTE_COT` (34647): trim/mayúsculas, buscar cliente de la empresa, rechazar categorías I01/I02/I03 antes de asignar datos. Se cargan nombre, NIT/nombre facturación, dirección, vendedor, crédito, Impuesto 1, tipo/lista de precio y descuento. `TIPOCLIE` de precio no equivale a `CODTIPOCLIE` de categoría.

La selección escribe **inmediatamente solo `DOCUMENTOS.NITCLIE`**; Flutter llama al salir del campo o al botón Consultar. Los derivados permanecen en controles hasta guardar cabecera. La selección por sí sola no llama a `BTNllenaprod_Click`; elegir contado/crédito sí lo hace. Fuentes: F `TXTdatos_LostFocus` (11063), `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042).

Recuperación fallida en VB6: muestra NO Definido, limpia NIT/dirección, reinicia impuesto/crédito/descuento y usa tipo/lista por defecto sin actualizar el cliente. La web distingue 404 de error de conexión y reproduce parte de la limpieza; no todos los transitorios están demostrados. ADO `ExisteCLIENTE` (1526) usa colación sensible a mayúsculas; recuperación y consulta actual no fuerzan la misma colación: diferencia pendiente, no regla declarada idéntica. Fuente: F `TXTdatos_LostFocus` (11063), `Validaciones` (11594).

### 4.4 Vendedor, bodega, fechas y condición

| Fuente original | Regla y momento |
|---|---|
| F `Ndatos_LostFocus` (9102), ADO `RecuperarVENDEDOR` (2556) | Al salir del vendedor consulta nombre; no definido cambia el texto mostrado. Al guardar se valida existencia después del cliente, sin filtro de vendedor no habilitado. |
| F `TXTdatos_LostFocus` (11063), índice 2; ADO `ExisteBODEGA` (1051) | Valida bodega al salir del campo, sensible a mayúsculas por colación CS. No filtra NOHABILITADOBOD. No se añadió esa validación a Guardar porque `Validaciones` no la muestra. |
| F `TXTABCdatos_KeyPress` (10602) | La validación separada de vendedor no habilitado al iniciar alta devuelve false fijo según escenario; no se sustituyó por otro filtro. |
| F `FECHAdatos_LostFocus` (8682) | Fecha cambia días/vencimiento según condición; llama a `Ndatos_Change`, no entregado. Supuesto web: fecha + días al cambiar datos relevantes, conservar vencimiento si no hay esos eventos. |
| F `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042) | Contado asigna CON/0 días; crédito CRE/días del cliente. Importa el evento, incluso si la condición final coincide con la inicial. Permisos 109 y 213 inactivos. |
| F `NUMtipocambio_LostFocus` (10494) | Rechaza negativos, no cero. No se añadió prohibición global de cero a cabecera; operaciones con división deben tratarlo expresamente. |
| F `Validaciones` (11594), `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267) | El flujo completo revisa CF, confirma fecha fuera del período, valida cliente y vendedor, y guarda. La API de cabecera implementa confirmación/cliente/vendedor; CF de Guardar completo, evento y demás campos del nivel 3 no están completados. |

Ejemplo de eventos: abrir crédito con 45 días guardados y cliente con 30; elegir contado y después crédito deja 30, aunque la condición final siga CRE. `condicionSeleccionada` conserva esa intención hasta guardar correctamente. No demuestra el vencimiento exacto de `Ndatos_Change`. Fuentes: F `OPcontado_GotFocus` (12034), `OPcredito_GotFocus` (12042).

Guardar cabecera actualiza `NITCLIE`, `DOC_NIT`, `DOC_NOMREF`, `BODEGASALIDA`, `CODVEN`, `DOC_FECHA`, `DOC_FVENCE`, `DOC_DIASCREDITO`, `DOC_CONTADOCREDITO`, `DOC_TIPOCAMBIO`, `DOC_IMPUESTO1`, `DOC_DIRENTREGA`, `DOC_OBS`. No guarda totales/evento ni libera por sí solo. La flecha guarda/confirma la cabecera y después libera; si falla conserva la edición. Fuente: F `BTNejecutar_Click` (6348), `BTNsalir_Click` (7267). Es una adaptación parcial de salir, no todo el nivel 3.

## 5. Nivel 2: motor y escrituras de línea

### 5.1 Agregar

Cadena original: F `TXTABCdatos_KeyPress` (10602) → `COMBOmedida_LostFocus` (7984) → `NUMabcdatos_KeyPress` (9172) → ADO `AGREGAproducto` (2831) → F `BTNllenaprod_Click` (6642).

1. Selección: comprobar CF usando el total **anterior**, no el proyectado, mayor a 2500 y ambas banderas; convertir a quetzales si documento dólar. Después vendedor no habilitado, repetidos según 287/648, máximo de filas, producto/habilitación, accesos de marca/clase y medidas. 287/648 inactivos: repetir producto está permitido. Fuente: F `TXTABCdatos_KeyPress` (10602).
2. Medidas de venta: VENTAMEDIDA bit activo; excluir por bodega solo con 382; ordenar por equivalencia solo con 383, si no por código. La selección ordinaria toma la primera medida; CAJA precede UND en estos datos. Cantidad inicia en 1; precio editable con 5, descripción Not 212, descuento Not 275, IVA Not 452. Fuente: F `TXTABCdatos_KeyPress` (10602), `COMBOmedida_LostFocus` (7984).
3. Precio: producto/medida/cliente/fecha/condición; público, escala si alcanza umbral positivo, oferta inclusiva puede reemplazar escala; especial/mayorista o lista/rango. Lista usa factor contado/crédito (0 se trata como 1); oferta de lista no multiplica por ese factor. Múltiples coincidencias se procesan en el orden devuelto, sin inventar prioridad estable. Historial F y ramas sin soporte se rechazan explícitamente. Fuente: ADO `BUSCA_PrecioProducto` (3761), `RECUPERAR_PRECIOLISTA` (5396).
4. Conversión: producto local/documento local factor 1; producto dólar/documento local factor cambio; ambos dólar factor 1; producto local/documento dólar factor 1/cambio. Cero en esta última rama rechaza con 400 en lugar de dividir. Costo de medida × factor a cinco decimales; precio a `ForDECIMALpre` (2). Fuente: ADO `AGREGAproducto` (2831).
5. El evento ordinario rechaza precio negativo sin 248 y descuento negativo; no se inventa una prohibición universal de cantidad cero/negativa para todas las ramas de alta. Internamente precio negativo elimina descuentos e invierte costo positivo. Precio O o producto B elimina descuentos en la rama del escenario. Fuente: F `NUMabcdatos_KeyPress` (9172), ADO `AGREGAproducto` (2831).
6. Descuentos: con 542, si D−P >=0, D=D−P; si es negativo, P=D y D=0. Con 543 se consume el máximo primero con P y luego D. La comprobación posterior compara P contra el **máximo residual**, no el original. Si pide autorización, API devuelve 400. Fuente: ADO `AGREGAproducto` (2831).
7. Costo: comparar total unitario con costo promedio × equivalencia en la rama PROMEDIO, con conversiones y excepciones E/G/L/BajoCosto del original. Sin clave, confirmación explícita; con clave, 400. Mínimo de lista compara neto sin impuestos contra mínimo × factor. Fuente: ADO `AGREGAproducto` (2831).

Fórmulas GT/243/247, con cantidad Q, equivalencia E, precio V, descuentos P/D e impuesto I. Fuente: ADO `AGREGAproducto` (2831), descuentos/importes; `Format` convierte número a texto y después a Double:

| Valor | Fórmula y precisión |
|---|---|
| Cantidad inventario | Format(Q×E, 2) |
| Subtotal S | Format(Q×V, 2) |
| Descuento producto DP | Format(S×P/100, 2) |
| Subtotal producto SP | Format(S−DP, 2) |
| Descuento documento DD | Format(SP×D/100, 2) |
| Descuento total DT; base B | Format(DP+DD, 2); Format(S−DT, 2) |
| IVA | Format(Format(B×(1+IVA%/100), 6)−B, 6), con 243 |
| Impuesto 1 | Format(Format(B×(1+I/100), 6)−B, 6), con 247 e IVA>0; de lo contrario 0 |
| Total; total costo | Format(B+IVA±Impuesto1, 2); Format(Q×costo, 2) |

El signo depende de VPAR_impu1SR. El escenario suma. `double` conserva el modelo de variables Double y columnas FLOAT; el formato .NET es una adaptación provisional para los empates de VB6, no una equivalencia demostrada.

Auxiliares conservados de ADO `AGREGAproducto` (2831) y `CALCULOdePUNTOS` (16675): factorIVA=1+IVA de empresa/100, anterior o actual según fecha de cambio; para producto U el coeficiente de timbre se usa directamente, sin dividir otra vez entre 100. Si el precio incluye timbre, precioBase=Format(precioBase−precioBase/(factorIVA+coeficiente)×coeficiente,2); timbre=Format(Format(total/factorIVA,2)×coeficiente,2). IDB de alta, cuando PRE_IDB>0, es Format(Q×PRE_IDB×POR_IDB/100,2). IMPCOMBUSTIBLE conserva PRECIOIDP, o su división por cambio a 2 cuando documento dólar/producto local. Los costos de inventario provienen del período de sesión, no se generan saldos faltantes.

Puntos: producto L devuelve Q; tipo01=factor×Q;02=Format(precio/factor×Q,2);03=Format(precio/factorIVA/factor×Q,2);04=Format(precio×factor×Q,2);05=Format(precio/factorIVA×factor×Q,2);06=Format(total×factor/100,2). Factor cero en 02/03 da 0. Los demás tipos dan 0. No se afirma cobertura de toda combinación de auxiliares: son ramas admitidas con pruebas parciales. Fuente: ADO `CALCULOdePUNTOS` (16675).

Escritura: el INSERT comentado del extracto no se ejecuta; se siguieron las asignaciones activas de `rs.AddNew/Update`. ADO `AGREGAproducto` (2831), asignaciones originales 3659–3733. En `DOCPRODUCTOS` se asignan:

| Grupo | Columnas y valores |
|---|---|
| Identidad | EMP_NIT, DOC_ANO, DOC_MES de sesión; CODDOC, DOC_NUMERO alineado, DOC_ITEM próximo; CODPROD, DESCRIPCION, CODMEDIDA, BODEGASALIDA de captura. |
| Importes | CANTIDAD, EQUIVALE, CANTIDADINV, COSTO, PRECIO, TOTALCOSTO, SUBTOTALPROD, SUBTOTAL, PORDESCUFAC, DESCUENTOFAC, TOTALDESCUENTO, TOTALPRECIO, DESCUENTOPROD, PORDESCUPROD, PRODPRECIO, TIPOCAMBIO con el cálculo anterior. |
| Precio/impuestos | TIPOCLIE, LISTA, PORIVA, VALORIVA, VALORIMPU1; PRECIOFIN convertido y TOTALPRECIOFIN=Format(Q×precioFin−DT,2); PRECIO_ORIGEN, PRECIOMINIMO_ORIGEN. |
| Costos | COSTOINV/TOTALCOSTOINV, COSTOINVDOL/TOTALCOSTOINVDOL desde PRODCOSTOS; COSTOINVBOD/TOTCOSINVBOD desde INVSALDO; totales con cantidad inventario a 2 decimales. No mueve inventario. |
| Auxiliares calculados | TOTALPUNTOS según CALCULOdePUNTOS; PRE_IDB, POR_IDB, VALOR_IDB; IMPCOMBUSTIBLE; PORTIMBREPRENSA, VALORTIMBREPRENSA para tipo U. Fuente adicional: ADO `CALCULOdePUNTOS` (16675). |
| Ceros/cadenas del llamador | CODFAC/NUMFAC vacíos, ITEMFAC=0, DOCPESO=0, NOAFECTAINV=0, FLETE=0, CANTIDADBONI=0, CODINV/NUMINV vacíos, ITEMINV=0, NOLOTE='SN', NCUENTAMESA='', CODVENPROD=0, DESEMPAQUE='', SOBREPRECIO/COMIVEN/CANTIDADORIGINAL/CANTIDADMODIFICADA=0, CODTIPODESCU='', CANTIDADPIEZAS=0, CODPRODLEECODIGO/NSERIETARJETA/CODPROD_RECARGOTC='', PRECIO_RECARGOTC=0. |

`TIPOVENTA` del VB6 no existe en el DDL, por lo que se omite expresamente; no se crea la columna. Los no asignados usan defaults del esquema. `GRUPORANGO` de PRECIOS y campos de rangos referidos por esa rama no están en los DDL entregados: no se simulan objetos inexistentes. El flete de lista puede consultarse, pero F `NUMabcdatos_KeyPress` (9172) pasa 0 al alta: se guarda 0.

El contrato recibe contexto de controles actuales sin guardar toda la cabecera: cliente/bodega/fecha/condición/cambio/dólares/vendedor/facturación/descuento y señal de cliente seleccionado. El porcentaje de Impuesto 1 viene del cliente seleccionado o de DOC_IMPUESTO1 al abrir. Fuente: F `NUMabcdatos_KeyPress` (9172).

El ítem se propone como máximo+1 (F `BTNllenaprod_Click`, 6642). Si ya existe, ADO `AGREGAproducto` (2831) no inserta y aun así devuelve éxito; API distingue Insertada=false con aviso y no reintenta. La inserción queda confirmada antes del recálculo posterior. Un error posterior se comunica como alta parcial.

### 5.2 Modificar

Fuentes: F `BtnModificar_Click` (6953), `Numabcdatos_LostFocus` (9747), `BTNabcejecutar_Click` (5583). Se carga el ítem existente, bloquea combo y limita los cálculos especiales fuera del SPEC. Producto y medida no se sustituyen. No se aplican los chequeos de duplicados/máximo de filas propios de insertar.

Permisos de edición: cantidad editable; precio base 5; factor de línea según PRODTIPOCAMBIO; descripción Not 212; IVA Not 452; porcentaje descuento Not 275 y también sin ReadOnly de 542/543. Con el escenario el descuento y precio manual están bloqueados. Fuente: F `BtnModificar_Click` (7021, 7075–7087).

La web registra cambios válidos en orden: índices 2 cantidad, 7 descuento%, 16 precio base, 17 factor de línea y 19 IVA. No envía totales calculados. Se agrupan y reproducen en servidor desde la fila guardada; no se reproduce foco sin cambio de valor ni una sesión completa de controles VB6. Cambio de catálogo entre vista previa y guardado puede alterar el resultado. Fuentes: F `Numabcdatos_LostFocus` (9747), adaptación HTTP documentada.

| Evento y fuente original | Reglas/cálculo |
|---|---|
| Cantidad, `Numabcdatos_LostFocus` 9816–9861 | Exigir >0, volver a consultar precio/equivalencia/costo. Con 201 inactivo reemplazar precio base. Costo a 5 decimales con factor actual de línea. La consulta de medida existente no aplica filtros del selector de alta. Si falla conserva equivalencia/costo y pone precio base 0. |
| Índices 2/16/17, 9862–9872 | V=Format(precioBase×factor, ForDECIMALpre), inventario=Format(Q×E,2), S=Format(Q×V,2), totalCosto=Format(Q×costoDelPanel,2). |
| Índices 2/7/16/17, 9881–9884 | DP=Format(S×P/100,2). Descuento negativo se rechaza en el evento de porcentaje. |
| Índice 19, 9885–9913 | Conserva DP anterior; recalcula SP, DD, DT, base, IVA e Impuesto 1. IVA a 6 decimales e Impuesto 1 a **2**, solo si IVA>0. Total a 2. No repite ajuste inicial 542/543 del alta. |
| Confirmar, `BTNabcejecutar_Click` 5643–5764 | Recuperar producto/precio/costo otra vez; validar máximo descuento, total unitario contra costo de medida, mínimo lista y mínimo público condicionado a 537. No usar costo promedio/excepciones del alta en este camino. Autorizaciones: 400; confirmación bajo costo sin clave explícita. 537 inactivo; activarlo devuelve pendiente por RecuperarDESCUENTO. |

Al confirmar, COSTO se reemplaza con la consulta reciente, pero TOTALCOSTO no se recalcula en ese punto: se conserva la inconsistencia observada. Fuente: F `BTNabcejecutar_Click` (5634, 5654, 5779–5781).

Escrituras en orden de F `BTNabcejecutar_Click` (5768–5836):

1. UPDATE DOCPRODUCTOS por empresa/tipo/número/ítem: CANTIDAD, VALOR_IDB, CANTIDADINV, EQUIVALE, SUBTOTAL, DESCUENTOPROD, PORDESCUPROD, SUBTOTALPROD, DESCUENTOFAC, PORDESCUFAC, TOTALDESCUENTO, COSTO, PRECIO, TOTALCOSTO, PRODPRECIO, TIPOCAMBIO, PORIVA, VALORIVA, VALORIMPU1, TIPOCLIE, LISTA, TOTALPRECIO. IDB=ROUND(Q×PRE_IDB×POR_IDB/100,2) calculado en dominio. Todos los valores son parámetros SQL.
2. UPDATE separado de DESCRIPCION. DESEMPAQUE solo cambia en la rama especial 014, fuera del alcance. No se añadió transacción global.
3. Recálculo compartido con el alta (§6); devuelve líneas y totales. Si falla después del paso 1, comunica modificación parcial y la web bloquea reenvíos hasta actualizar.

Puntos, total precio financiero, totales auxiliares de inventario y timbre no figuran en ese UPDATE; no se actualizan automáticamente. Fuente: F `BTNabcejecutar_Click` (5768–5789), comparado con ADO `AGREGAproducto` (3693–3726).

### 5.3 Diferencias con ejemplos y decisión

| Fuente | Ejemplo derivado de las fórmulas | Decisión |
|---|---|---|
| ADO `AGREGAproducto` (2831); F `Numabcdatos_LostFocus` (9902) | Base 100.01, IVA 12%, I1 5%: IVA 12.001200; I1 alta 5.000500, modificación 5.00. Ambos pueden mostrar 117.01 antes del recálculo posterior. | Replicar precisión por camino; no unificar como mejora. |
| ADO `AGREGAproducto` (2831), permiso 542 | P=10, D=0, M=20 deja P=0/D=0 en alta. En edición no repite ese ajuste. P=10/D=15/M=20 deja máximo residual 5 y pide autorización porque 10>5. | Replicar la condición extraña y rechazar autorización con 400. |
| F `BTNabcejecutar_Click` (5743); ADO `AGREGAproducto` (3455) | Base 100, IVA 12, I1=5, Q=1: alta compara neto 100; modificación compara (117−12+5)/1=110. Mínimo 105 se rechaza en alta y puede pasar al modificar. Edición no convierte el mínimo con factor de cambio. | Replicar y documentar como hallazgo; fórmula corregida solo propuesta. |
| F `BTNabcejecutar_Click` (5654, 5779–5781) | Q=2, costo inicial10/total20, consulta final costo15: puede guardar costo15/total20. | Replicar; no sustituir automáticamente por total30. |

Estos ejemplos no son resultados ejecutados en VB6. Las pruebas unitarias caracterizan la traducción de las ramas citadas.

## 6. Recálculo del documento y pureza del cálculo

F `BTNllenaprod_Click` (6642), ADO `SubtotalPRODDoc` (26720), F `VerificaTotal` (11733), `ACTUALIZAdescuentoproductos` (11454):

1. Con permiso (247) y modo editable, subtotal gravado=SUM(SUBTOTALPROD−DESCUENTOFAC) de filas con VALORIVA>0. Si >=100, actualizar solo esas filas con I1=ROUND(ROUND(CAST(base AS DECIMAL(18,6))×(1+porcentaje/100),6)−base,6) y total=base+IVA±I1. Si <100, todas las filas reciben I1=0 y total=SUBTOTAL−TOTALDESCUENTO+IVA.
2. Con 198, comprobar VerificaTotal(0) y después subtotal del documento. Rangos por VALORINICIAL, extremos inclusivos, primera coincidencia. El recálculo de descuento resta P con 542, limita a cero y al máximo restante con (543), aplica sobre SUBTOTALPROD y recalcula IVA6/I1 con 2 decimales. Si falta autorización de documento, no se aplica y se avisa; si una línea queda bajo costo o cantidad cero impide la comparación, no se aplica el lote, preservando la inserción/modificación previa.
3. Leer por ítem descendente y sumar subtotal, descuentos, costos, IVA, I1, exentos, IDB y timbre; IVA/I1 agregados se formatean a 2 y total=Format(subtotal−descuentoTotal+IVA±I1+timbre,2). Porcentajes agregados DP/subtotal a 2, DT/subtotal a 6; si subtotal 0 son0. La condición de I1 se ejecuta antes del descuento automático y no se repite al final.
4. Con exactamente una fila, guardar solo DOC_FECHA, NITCLIE, DOC_NIT, DOC_NOMREF, DOC_DOLARES y CODVEN de controles en cabecera. El total calculado se devuelve a Flutter; **DOC_TOTALVENTA no se graba en esta rutina**. F `BTNejecutar_Click` (6348)/`BTNsalir_Click` (7267) contienen su guardado posterior. Se eligió seguir esa secuencia pese al texto resumido de nivel 2 del SPEC; esta diferencia queda explícita, no se considera resuelta por mostrar el total.

Producción después del cierre: `ImpuestoApertura.Recalcular` calcula apertura/condición, con filas nullable para conservar la propagación NULL del SQL; `TotalesProforma` calcula cambios de líneas/total/descuento. Infraestructura no contiene las fórmulas de impuestos. La rama de apertura/condición continúa limitada a GT/243/247/suma; no incorpora descuento automático ni toda la rutina al cambiar cabecera. El helper decimal anterior de ImpuestoApertura conserva pruebas de caracterización; el flujo productivo usa Recalcular, probado también.

Al mover la fórmula de SQL a dominio se conserva la transacción existente y se leen las filas con UPDLOCK hasta confirmar el UPDATE colectivo: adaptación técnica para evitar que la nueva separación lectura/cálculo/escritura sobrescriba esas filas con valores obsoletos. No es un nuevo bloqueo de aplicación, no protege inserciones fantasma ni resuelve correlativo/USUARIOENUSO. No se añade transacción global a creación/alta/modificación. Las conversiones FLOAT/DECIMAL de SQL frente a .NET todavía requieren comparación de puntos medios extremos, planes de suma y límites de precisión; las pruebas unitarias no prueban igualdad para todo FLOAT.

## 7. Registro consolidado de hallazgos y decisiones

| ID / fuente original | Hallazgo | Decisión actual y motivo |
|---|---|---|
| H01 F NUMdocumento_KeyPress (10057), TXTdatos_LostFocus (11063); ADO AGREGAproducto (2831) | Concatenación SQL: inyección/formato regional. | Corregido por SPEC: Dapper parametrizado. |
| H02 F NUMdocumento_KeyPress (10057); ADO IncrementarCorrelativoDOCUMENTO (2238) | Inserción y correlativo separados; resultado/filas afectadas ignorados. Dos usuarios pueden leer el mismo número y competir. | Replicado. PK impide dos cabeceras con la misma clave, pero una carrera puede terminar en error técnico y no hay garantía conjunta. Transacción única, filas afectadas y recuperación quedan solo propuestas. |
| H03 F NUMdocumento_KeyPress (10057), BTNsalir_Click (7267) | USUARIOENUSO se consulta y asigna por separado; cierre inesperado deja marca. | Replicado el riesgo. Identidad WEB/sesión y liberación condicionada son adaptaciones web, no autenticación. No se libera automáticamente una marca ajena. Adquisición atómica/recuperación, propuestas. |
| H04 ADO ExisteCierre (5591) | Recibe período pero usa globales. | API usa sesión centralizada, coherente con escenario; probar convivencia pendiente. |
| H05 ADO OBTENER_Fecha (12747)/Hora (12727), RecuperarParametros (221) | Cliente/servidor y ausencia de fila/NULL pueden producir valores distintos. | Fecha cliente implementada; fallback servidor/cambio1 explícitos. No confundir SQL fallido con ausencia; NULL vs ausencia pendiente. |
| H06 F TXTdatos_LostFocus (11063); ADO ExisteCLIENTE (1526) | Selección guarda cliente antes que derivados; recuperación y validación pueden usar colaciones distintas. | Momento de NITCLIE replicado; limpieza fallida/NULL/colación completa pendientes. |
| H07 F Ndatos_LostFocus (9102), TXTdatos_LostFocus (11063), Validaciones (11594) | Vendedor/bodega no siempre se validan en el mismo momento ni filtran deshabilitados. | Replicado lo observado; no se agregan filtros de estado ni validación de bodega al guardar. |
| H08 F OPcontado_GotFocus (12034)/OPcredito_GotFocus (12042) | Volver a la condición inicial también sustituye días. Ndatos_Change falta. | Eventos replicados; vencimiento fecha+días es supuesto, no código recuperado. |
| H09 F TXTABCdatos_KeyPress (10602); Validaciones (11594) | CF en alta comprueba total anterior, puede permitir superar 2500 al agregar. Guardar completo tiene otra comprobación. | Alta replicada; CF de Guardar nivel 3 pendiente. No usar total proyectado como mejora. |
| H10 F TXTABCdatos_KeyPress (10602); ADO AGREGAproducto (2831) | Repetidos dependen de permisos; faltan garantías al proponer/insertar ítem. Ítem ya existente devuelve éxito sin insertar. | Repetidos permitidos en escenario; aviso Insertada=false, sin reasignar ítem ni reintentar. Carrera de PK produce error controlado. |
| H11 ADO BUSCA_PrecioProducto (3761)/RECUPERAR_PRECIOLISTA (5396) | Oferta puede reemplazar escala; listas sin orden estable pueden depender de la última coincidencia. Flete consultado no se pasa al alta. | Replicado el orden de ramas y FLETE0 del llamador F NUMabcdatos_KeyPress (9172). No inventar orden para listas solapadas. |
| H12 ADO AGREGAproducto (2831) | 542 puede reducir P aD;543 consume máximo y luego compara contra residual. | Replicado con ejemplos de §5.3 y rechazo (400) al faltar autorización. |
| H13 ADO AGREGAproducto (2831); F Numabcdatos_LostFocus (9747)/ACTUALIZAdescuentoproductos (11454) | I1 de alta 6 vs modificación/descuento2; el recálculo posterior puede reescribir. | Replicado por camino. Comparar valor final de BD, no solo el visible/intermedio. |
| H14 ADO AGREGAproducto (2831); F BTNabcejecutar_Click (5583) | Alta y edición comparan costos diferentes y no comparten todas las excepciones. | Replicado; reutilizar solo las piezas compatibles. |
| H15 F BTNabcejecutar_Click (5768)–5836 | UPDATE importes, descripción y recálculo sin transacción global; resultado parcial posible. | Replicado. Problema (500) parcial y refresco obligatorio en web; transacción global propuesta. |
| H16 F BTNabcejecutar_Click (5789) | Última escritura gana, sin versión ni valor previo; puede desaparecer la fila. | Riesgo replicado. Adaptación HTTP: cero filas inicial (404); desaparición posterior se comunica parcial. No hay control optimista nuevo. |
| H17 F BTNabcejecutar_Click (5654)/5779–5781 | COSTO nuevo y TOTALCOSTO anterior. | Replicado, ejemplo §5.3. Recalcular total propuesto. |
| H18 F BTNabcejecutar_Click (5768)–5789; ADO AGREGAproducto (3693)–3726 | Editar cantidad no actualiza puntos/totales auxiliares/timbre. | Omisiones replicadas; IDB sí se recalcula. Corregir derivados sería mejora separada. |
| H19 F BTNabcejecutar_Click (5743) | Mínimo suma I1 y no convierte mínimo con cambio. | Replicado y probado con ejemplo (100)/110, sin cambiar fórmula. |
| H20 F Numabcdatos_LostFocus (9816)–9822; BTNabcejecutar_Click (5743)/5759 | Cantidad cero histórica puede dividir en mínimos; el evento normal evita cero. | Evento cantidad>0 replicado; fila de lista con cero devuelve (400) antes de dividir. Adaptación de error, no reparación automática de datos. |
| H21 F BtnModificar_Click (7036); BTNabcejecutar_Click (5787)–5788 | ToolTipText trunca LO aL. | Replicado; guarda L/lista original, aunque otra consulta de precio cambie oferta. |
| H22 F BTNllenaprod_Click (6642)/VerificaTotal (11733)/ACTUALIZAdescuentoproductos (11454) | Impuesto por umbral precede descuento; rollback del descuento no deshace alta previa. | Orden y atomicidad del lote replicados; validación previa al lote en API añade ventana de concurrencia, no garantiza igualdad bajo carreras. |
| H23 ADO AGREGAproducto (2831)/BUSCA_PrecioProducto (3761); DDL | TIPOVENTA/GRUPORANGO y referencias de esa rama ausentes del esquema. | No se crean columnas: TIPOVENTA omitido, grupo de rangos no simulado. Limitación explícita. |
| H24 G Valor (1725); operaciones Format/Double en ADO (2831)/F (9747); DDL EMPRESAS/DOCUMENTOS/DOCPRODUCTOS | NULL, Val y formato numérico no son equivalentes. PAR_TIPOCAMBIO es REAL; DOC_TIPOCAMBIO y TIPOCAMBIO son FLOAT. El REAL 7.8 puede exponerse como 7.800000190734863 al convertirse a Double. | Se conserva el esquema/Double. No se cambia a decimal(10,2); esa migración queda propuesta. Formato/empates/NULL históricos pendientes. |
| H25 ADO BUSCA_COSTOINV (5745)/BUSCA_COSTOINVDOL (11316) | ForDECIMALcos no está especificado en escenario. | Se usa DECIMALCOSTO de empresa o5 por defecto: supuesto explícito, pendiente de confirmar. |
| H26 F BtnModificar_Click (7014)/7029–7031; Numabcdatos_LostFocus (9851)–9867 | Línea antigua de prueba COT3/ítem1: factor/base/equivalencia/PORIVA0, pero precio (100)/IVA 12. Cambiar cantidad da0. | Hallazgo de datos, no de fórmula VB6. No se reparó BD ni se impuso factor1. Probar con línea creada desde alta; test asegura que no se repara silenciosamente. |
| H27 F BTNllenaprod_Click (6642); BTNejecutar_Click (6348)/BTNsalir_Click (7267) | Total visible recalculado y DOC_TOTALVENTA guardado pueden diferir. | Se conserva momento VB6; listado puede mostrar total almacenado anterior. Se documenta la diferencia con el resumen del SPEC nivel 2. |

## 8. Supuestos, exclusiones y pendientes

| ID / fuente | Pendiente o límite |
|---|---|
| P01 F FECHAdatos_LostFocus (8682), OPcontado (12034)/OPcredito (12042) | Falta Ndatos_Change: no demostrar vencimiento más allá del supuesto fecha+días. |
| P02 ADO RecuperarParametros (221)/RecuperarCLIENTE_COT (34647); G Valor (1725) | Distinguir ausencia/NULL, colaciones y transitorios de cliente fallido. Algunas propiedades del modelo de líneas materializan NULL como0. El nuevo recálculo de cabecera sí propaga NULL explícitamente. |
| P03 ADO AGREGAproducto (2831); F Numabcdatos_LostFocus (9747)/BTNllenaprod (6642) | Caracterizar puntos medios, FLOAT/DECIMAL, límites de escala18,6, cultura de Format/CVDate/Val y orden de suma contra SQL/VB6. No basta la compilación o tests de ejemplos. |
| P04 F NUMdocumento_KeyPress (10057)/BTNsalir (7267)/BTNabcejecutar (5583) | Integración con SQL, pruebas concurrentes, abandono de pestañas y comparación del ejecutable original no realizados en este cierre. |
| P05 F BTNllenaprod (6642)/OPcontado (12034)/OPcredito (12042) | Completar efectos de descuento/total al abrir y al cambiar cabecera. No se incluyeron en este cierre. |
| P06 ADO BUSCA_PrecioProducto (3761)/RECUPERAR_PRECIOLISTA (5396); F BTNabcejecutar (5583) | Historial fuera de alcance; grupo de rangos sin DDL; 537 y otras ramas fuera del escenario permanecen explícitamente pendientes. No se anuncian todos los regímenes/países como implementados. |
| P07 F BTNborrar (5928), BTNabcejecutar (5583); operaciones niveles3/4 de §2 | Funcionalidades dentro del SPEC pero no abordadas: eliminación de línea, ciclo de vida/evento completos y descuento manual. No se clasifican como exclusiones. |

Exclusiones del SPEC §3.2 y escenario: HabilitaUsuario/accesos por usuario con resultados fijos, vendedor no habilitado=false, acceso marca/clase=true; campos adicionales; impresión y estatus por impresión; existencias/reservas; combos/recetas/roscas/cortes; recargo tarjeta/utilidad/historial; SAT/saldo vencido; DOCESTATUS y bitácora. Donde se requiere clave,400 sin implementar claves. Fuentes de llamadas: F TXTABCdatos_KeyPress (10602), NUMabcdatos_KeyPress (9172), BTNabcejecutar (5583), Validaciones (11594); ADO AGREGAproducto (2831)/BUSCA_PrecioProducto (3761). El llamador de alta pasa movimiento de inventario NO: no actualiza saldos.

## 9. Verificación y defensa de la entrega

Pruebas unitarias actuales: **139 .NET y 30 Flutter correctas**. Son pruebas con datos en memoria/repositorios simulados, sin modificar la BD ni ejecutar el legado. Base previa al refactor: 98 .NET correctas. API Release compilada con 0 errores/advertencias; análisis estático Flutter sin errores/advertencias, con 19 avisos informativos de deprecación/estilo ya existentes. Se validaron sintaxis de bloques PowerShell y enlaces locales, sin ejecutar la carga de BD. La comparación de ejecución con VB6 y la validación final SQL permanecen pendientes; no se sustituyen por estos números.

| Evidencia versionada | Qué prueba y fuente VB6 |
|---|---|
| Backend/tests/Proformas.Application.Tests/CreacionTests.cs, CabeceraTests.cs | Orden de inserción/correlativo, tipos/modos, selección, fechas/eventos y cálculo de apertura antes de leer líneas. F NUMdocumento_KeyPress (10057), TXTdatos_LostFocus (11063), OPcontado (12034)/OPcredito (12042). |
| ImportesLineaGtTests.cs, AltaLineasTests.cs, PrecioProductoTests.cs | Precisión alta/modificación, permisos (542)/543, precios negativos/cero, equivalencia, autorizaciones, CF anterior, umbral, listas y orden de escrituras. ADO AGREGAproducto (2831), BUSCA_PrecioProducto (3761). |
| ModificacionLineasTests.cs | Flujo productivo de edición: permisos, vista previa sin escritura, cantidad/precio en orden, modo navegar, ítem inexistente, máximo/costo, fallos parciales, costo/totales antiguos, mínimo peculiar y factor0 histórico. F BtnModificar_Click (6953), Numabcdatos_LostFocus (9747), BTNabcejecutar_Click (5583). |
| CierreNumericoTests.cs, ImpuestoAperturaTests.cs | Nuevo motor de apertura con NULL/umbral/6 decimales; edición con I1 a 2, signo suma/resta, IVA sin repetir DP, negativos, IDB y formato .NET con empates ±1.125, cero en mínimos/totales y tope de descuento automático. F BTNllenaprod_Click (6642), Numabcdatos_LostFocus (9747), BTNabcejecutar_Click (5583), ACTUALIZAdescuentoproductos (11454). Los empates .NET se caracterizan sin atribuirles equivalencia VB6 probada. |
| Frontend/test/*cubit_test.dart, alta_linea_test.dart | Estado con repositorio simulado; modificación envía contexto y eventos sin importes, muestra errores, confirmación explícita, no duplica solicitudes y exige refresco ante resultado parcial o incierto. Adaptación web del SPEC R3. |

Comandos reproducibles de compilación/pruebas y arranque: [README.md](README.md). La guía no se ejecutó contra la BD del usuario durante el cierre. Los scripts DDL siguen siendo los originales; no se añadieron objetos de BD ni se corrigieron automáticamente filas antiguas.

Para defender una operación: mostrar rutina/cita anterior; entradas y orden; fórmula y valores escritos; ruta Flutter→API→aplicación→dominio→Dapper; prueba relevante; diferencia/supuesto que permanece. Una funcionalidad no se anuncia completa solo por tener endpoint o pantalla. Las mejoras sugeridas se separan de los comportamientos que efectivamente se entregan.
