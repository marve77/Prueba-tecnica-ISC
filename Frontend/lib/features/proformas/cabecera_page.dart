import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';
import '../../core/dependencies.dart';
import '../../core/presentation.dart';
import '../../data/proformas_repository.dart';
import 'cabecera_cubit.dart';
import 'alta_linea_cubit.dart';
import 'alta_linea_dialog.dart';
import 'modificacion_linea_cubit.dart';
import 'modificacion_linea_dialog.dart';

class CabeceraPage extends StatelessWidget {
  const CabeceraPage({super.key, required this.tipo, required this.numero});
  final String tipo;
  final String numero;
  @override
  Widget build(BuildContext context) => BlocProvider(
        create: (_) =>
            CabeceraCubit(dependencies<ProformasRepository>(), tipo, numero)
              ..abrir(),
        child: _Editor(tipo: tipo, numero: numero),
      );
}

class _Editor extends StatefulWidget {
  const _Editor({required this.tipo, required this.numero});
  final String tipo;
  final String numero;
  @override
  State<_Editor> createState() => _EditorState();
}

class _EditorState extends State<_Editor> {
  final campos = {
    for (final name in [
      'cliente',
      'nitFactura',
      'nombreFactura',
      'vendedor',
      'bodega',
      'fecha',
      'tipoCambio',
      'direccionEntrega',
      'observaciones'
    ])
      name: TextEditingController()
  };
  String condicion = 'CON';
  Map<String, dynamic>? clienteConsultado;
  bool clienteSeleccionado = false;
  bool seleccionEnCurso = false;
  bool inicializado = false;
  @override
  void dispose() {
    for (final campo in campos.values) {
      campo.dispose();
    }
    super.dispose();
  }

  void cargar(Map<String, dynamic> datos) {
    final cabecera = datos['cabecera'] as Map<String, dynamic>;
    for (final entrada in campos.entries) {
      final valor = cabecera[entrada.key];
      entrada.value.text = entrada.key == 'fecha' && valor is String
          ? valor.split('T').first
          : valor?.toString() ?? '';
    }
    condicion = cabecera['condicion'] == 'CRE' ? 'CRE' : 'CON';
    clienteConsultado = datos['cliente'] as Map<String, dynamic>?;
    inicializado = true;
  }

  Future<void> seleccionarCliente() async {
    if (seleccionEnCurso || campos['cliente']!.text.trim().isEmpty) return;
    seleccionEnCurso = true;
    try {
      final cliente = await context
          .read<CabeceraCubit>()
          .buscarCliente(campos['cliente']!.text);
      if (!mounted) return;
      if (cliente == null) {
        if (context.read<CabeceraCubit>().clienteNoEncontrado) {
          setState(() {
            clienteConsultado = null;
            clienteSeleccionado = false;
            campos['nitFactura']!.clear();
            campos['nombreFactura']!.text = 'NO Definido';
            campos['direccionEntrega']!.clear();
          });
        }
        return;
      }
      setState(() {
        clienteConsultado = cliente;
        clienteSeleccionado = true;
        campos['cliente']!.text = cliente['codigo']?.toString() ?? '';
        campos['nitFactura']!.text = cliente['nitFactura']?.toString() ?? '';
        campos['nombreFactura']!.text =
            cliente['nombreFactura']?.toString() ?? '';
        campos['direccionEntrega']!.text =
            cliente['direccion']?.toString() ?? '';
        campos['vendedor']!.text = cliente['vendedor']?.toString() ?? '';
      });
    } finally {
      seleccionEnCurso = false;
    }
  }

  Future<bool> guardarCabecera() async {
    final vendedor = int.tryParse(campos['vendedor']!.text);
    final cambio = double.tryParse(campos['tipoCambio']!.text);
    final fecha = DateTime.tryParse(campos['fecha']!.text);
    if (vendedor == null || cambio == null || fecha == null) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
          content: Text('Revisa el vendedor, la fecha y el tipo de cambio.')));
      return false;
    }
    final cubit = context.read<CabeceraCubit>();
    final datos = <String, dynamic>{
      'cliente': campos['cliente']!.text,
      'vendedor': vendedor,
      'bodega': campos['bodega']!.text,
      'fecha': fecha.toIso8601String(),
      'condicion': condicion,
      'clienteSeleccionado': clienteSeleccionado,
      'tipoCambio': cambio,
      'nitFactura': campos['nitFactura']!.text,
      'nombreFactura': campos['nombreFactura']!.text,
      'direccionEntrega': campos['direccionEntrega']!.text,
      'observaciones': campos['observaciones']!.text
    };
    final necesitaConfirmacion = await cubit.guardar(datos);
    if (mounted && cubit.state.notice == 'Cabecera actualizada.') {
      setState(() => clienteSeleccionado = false);
    }
    if (!necesitaConfirmacion || !mounted) {
      return cubit.state.notice == 'Cabecera actualizada.';
    }
    final confirmar = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: const Text('Fecha fuera del período'),
        content: const Text(
            'La fecha de la proforma es diferente al período de proceso. ¿Deseas continuar?'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(dialogContext, false),
              child: const Text('Cancelar')),
          FilledButton(
              onPressed: () => Navigator.pop(dialogContext, true),
              child: const Text('Continuar')),
        ],
      ),
    );
    if (confirmar == true && context.mounted) {
      await cubit.guardar({...datos, 'confirmarFechaFueraPeriodo': true});
      if (mounted && cubit.state.notice == 'Cabecera actualizada.') {
        setState(() => clienteSeleccionado = false);
      }
    }
    return cubit.state.notice == 'Cabecera actualizada.';
  }

  Future<void> agregarLinea() => abrirEditorLinea();
  Future<void> modificarLinea(int item) => abrirEditorLinea(item: item);

  Future<void> abrirEditorLinea({int? item}) async {
    final state = context.read<CabeceraCubit>().state;
    if (state.busy || seleccionEnCurso || state.data?['modo'] != 'modificar')
      return;
    final vendedor = int.tryParse(campos['vendedor']!.text);
    final cambio = double.tryParse(campos['tipoCambio']!.text);
    final fecha = DateTime.tryParse(campos['fecha']!.text);
    if (vendedor == null || cambio == null || fecha == null) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
          content: Text('Revisa el vendedor, la fecha y el tipo de cambio.')));
      return;
    }
    final contexto = <String, dynamic>{
      'cliente': campos['cliente']!.text,
      'bodega': campos['bodega']!.text,
      'fecha': fecha.toIso8601String(),
      'condicion': condicion,
      'tipoCambio': cambio,
      'vendedor': vendedor,
      'nitFactura': campos['nitFactura']!.text,
      'nombreFactura': campos['nombreFactura']!.text,
      'dolares': state.data?['cabecera']?['dolares'] ?? false,
      'descuentoDocumento': state.data?['descuentoDocumento'] ??
          state.data?['cabecera']?['porcentajeDescuentoDocumento'] ??
          0,
      'clienteSeleccionado': clienteSeleccionado,
    };
    final resultado = await showDialog<Map<String, dynamic>>(
      context: context,
      barrierDismissible: false,
      builder: (_) => item == null
          ? BlocProvider(
              create: (_) => AltaLineaCubit(dependencies<ProformasRepository>(),
                  widget.tipo, widget.numero, contexto),
              child: const AltaLineaDialog())
          : BlocProvider(
              create: (_) => ModificacionLineaCubit(
                  dependencies<ProformasRepository>(),
                  widget.tipo,
                  widget.numero,
                  item,
                  contexto)
                ..preparar(),
              child: const ModificacionLineaDialog()),
    );
    if (!mounted || resultado == null) return;
    if (resultado['actualizar'] == true) {
      await context.read<CabeceraCubit>().actualizarLineas();
    } else {
      context.read<CabeceraCubit>().aplicarAlta(resultado);
    }
  }

  Widget campo(String key, String label, bool enabled,
          {int maxLines = 1, TextInputType? keyboardType}) =>
      Focus(
        onFocusChange: (focus) {
          if (focus || !enabled) return;
          if (key == 'vendedor') {
            context.read<CabeceraCubit>().revisarVendedor(campos[key]!.text);
          }
          if (key == 'bodega') {
            context.read<CabeceraCubit>().revisarBodega(campos[key]!.text);
          }
        },
        child: TextField(
          controller: campos[key],
          enabled: enabled,
          maxLines: maxLines,
          keyboardType: keyboardType,
          decoration: InputDecoration(
              labelText: label, alignLabelWithHint: maxLines > 1),
        ),
      );

  Widget datosCliente(BuildContext context) {
    final cliente = clienteConsultado;
    if (cliente == null) return const SizedBox.shrink();
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.only(top: 20),
      padding: const EdgeInsets.all(18),
      decoration: BoxDecoration(
          color: AppColors.soft, borderRadius: BorderRadius.circular(8)),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text(cliente['nombre']?.toString() ?? '',
            style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 14),
        Wrap(spacing: 28, runSpacing: 12, children: [
          for (final dato in {
            'Tipo de precio': cliente['tipoPrecio'] ?? '—',
            'Lista': cliente['lista']?.toString().trim().isNotEmpty == true
                ? cliente['lista']
                : '—',
            'Impuesto 1': '${cliente['impuesto1'] ?? 0}%',
            'Días de crédito': '${cliente['diasCredito'] ?? 0}',
          }.entries)
            Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Text(dato.key, style: Theme.of(context).textTheme.bodySmall),
              const SizedBox(height: 2),
              Text('${dato.value}',
                  style: const TextStyle(fontWeight: FontWeight.w600)),
            ]),
        ]),
      ]),
    );
  }

  @override
  Widget build(BuildContext context) =>
      BlocConsumer<CabeceraCubit, CabeceraState>(
        listener: (context, state) {
          if (!inicializado && state.data != null) {
            setState(() => cargar(state.data!));
          }
        },
        builder: (context, state) {
          final editable = state.data?['modo'] == 'modificar';
          final enabled = editable && !state.busy;
          final lineas = state.data?['lineas'] as List<dynamic>? ?? [];
          final cabecera = state.data?['cabecera'] as Map<String, dynamic>?;
          Future<void> salir() async {
            if (state.busy || seleccionEnCurso) return;
            if (editable && !await guardarCabecera()) return;
            if (!context.mounted) return;
            if (await context.read<CabeceraCubit>().salir() &&
                context.mounted) {
              context.go('/');
            }
          }

          return PopScope(
            canPop: false,
            onPopInvokedWithResult: (didPop, _) {
              if (!didPop) salir();
            },
            child: Scaffold(
              appBar: AppBar(
                leading: IconButton(
                    onPressed: state.busy ? null : salir,
                    icon: const Icon(Icons.arrow_back_rounded),
                    tooltip: 'Guardar y salir'),
                title: Text('Proforma ${widget.tipo} ${widget.numero}'),
              ),
              bottomNavigationBar: editable && state.data != null
                  ? SafeArea(
                      top: false,
                      child: Container(
                        decoration: const BoxDecoration(
                            color: Colors.white,
                            border:
                                Border(top: BorderSide(color: AppColors.line))),
                        padding: const EdgeInsets.symmetric(
                            horizontal: 20, vertical: 12),
                        child: Align(
                            heightFactor: 1,
                            child: ConstrainedBox(
                              constraints: const BoxConstraints(maxWidth: 1088),
                              child: Row(children: [
                                Expanded(
                                    child: Text(
                                        state.busy
                                            ? 'Procesando…'
                                            : 'Cabecera del documento',
                                        style: Theme.of(context)
                                            .textTheme
                                            .bodySmall)),
                                const SizedBox(width: 12),
                                FilledButton.icon(
                                  onPressed: state.busy
                                      ? null
                                      : () async {
                                          await guardarCabecera();
                                        },
                                  icon: state.busy
                                      ? const SizedBox(
                                          width: 17,
                                          height: 17,
                                          child: CircularProgressIndicator(
                                              strokeWidth: 2))
                                      : const Icon(Icons.save_outlined,
                                          size: 18),
                                  label: const Text('Guardar cabecera'),
                                ),
                              ]),
                            )),
                      ),
                    )
                  : null,
              body: state.loading
                  ? const Align(
                      alignment: Alignment.topCenter,
                      child: Padding(
                          padding: EdgeInsets.all(24),
                          child: SizedBox(
                              width: 1088,
                              child: SurfacePanel(
                                  padding: EdgeInsets.zero,
                                  child: LoadingRows()))))
                  : state.data == null
                      ? Center(
                          child: Padding(
                              padding: const EdgeInsets.all(24),
                              child: ConstrainedBox(
                                  constraints:
                                      const BoxConstraints(maxWidth: 480),
                                  child: Column(
                                      mainAxisSize: MainAxisSize.min,
                                      children: [
                                        const Icon(Icons.description_outlined,
                                            size: 36, color: AppColors.muted),
                                        const SizedBox(height: 20),
                                        InlineNotice(
                                            text: state.error ??
                                                'No se pudo abrir la proforma.',
                                            kind: NoticeKind.error),
                                        OutlinedButton.icon(
                                            onPressed: () => context
                                                .read<CabeceraCubit>()
                                                .abrir(),
                                            icon: const Icon(
                                                Icons.refresh_rounded,
                                                size: 18),
                                            label: const Text('Reintentar')),
                                      ]))))
                      : LayoutBuilder(builder: (context, viewport) {
                          final compact = viewport.maxWidth < 600;
                          return Align(
                              alignment: Alignment.topCenter,
                              child: ConstrainedBox(
                                constraints:
                                    const BoxConstraints(maxWidth: 1152),
                                child: ListView(
                                    padding: EdgeInsets.symmetric(
                                        horizontal: compact ? 16 : 32,
                                        vertical: compact ? 24 : 32),
                                    children: [
                                      SectionHeading(
                                          title: 'Cabecera',
                                          description:
                                              'Datos de facturación y condiciones de la proforma.',
                                          trailing: StateBadge(
                                              label: editable
                                                  ? 'Edición'
                                                  : 'Solo lectura',
                                              muted: !editable)),
                                      const SizedBox(height: 24),
                                      if (state.data?['advertencia'] != null)
                                        InlineNotice(
                                            text: state.data!['advertencia']
                                                .toString(),
                                            kind: NoticeKind.warning),
                                      if (!editable)
                                        InlineNotice(
                                            text:
                                                'Solo lectura: ${state.data?['motivo'] ?? ''}'),
                                      if (state.error != null)
                                        InlineNotice(
                                            text: state.error!,
                                            kind: NoticeKind.error),
                                      if (state.notice != null)
                                        InlineNotice(
                                            text: state.notice!,
                                            kind: state.notice ==
                                                    'Cabecera actualizada.'
                                                ? NoticeKind.success
                                                : NoticeKind.info),
                                      SurfacePanel(
                                          padding:
                                              EdgeInsets.all(compact ? 20 : 28),
                                          child: Column(
                                              crossAxisAlignment:
                                                  CrossAxisAlignment.start,
                                              children: [
                                                const SectionHeading(
                                                    title:
                                                        'Cliente y facturación'),
                                                const SizedBox(height: 22),
                                                LayoutBuilder(
                                                    builder: (context, size) {
                                                  final cliente = Focus(
                                                    onFocusChange: (focus) {
                                                      if (!focus &&
                                                          editable &&
                                                          !state.busy) {
                                                        seleccionarCliente();
                                                      }
                                                    },
                                                    child: TextField(
                                                        controller:
                                                            campos['cliente'],
                                                        onChanged: (_) =>
                                                            setState(() =>
                                                                clienteConsultado =
                                                                    null),
                                                        enabled: enabled,
                                                        decoration:
                                                            const InputDecoration(
                                                                labelText:
                                                                    'Código de cliente')),
                                                  );
                                                  final seleccionar = OutlinedButton.icon(
                                                      onPressed: enabled
                                                          ? seleccionarCliente
                                                          : null,
                                                      icon: const Icon(
                                                          Icons
                                                              .person_search_outlined,
                                                          size: 19),
                                                      label: const Text(
                                                          'Seleccionar cliente'));
                                                  if (size.maxWidth < 500) {
                                                    return Column(
                                                        crossAxisAlignment:
                                                            CrossAxisAlignment
                                                                .stretch,
                                                        children: [
                                                          cliente,
                                                          const SizedBox(
                                                              height: 12),
                                                          seleccionar
                                                        ]);
                                                  }
                                                  return Row(children: [
                                                    Expanded(child: cliente),
                                                    const SizedBox(width: 16),
                                                    seleccionar
                                                  ]);
                                                }),
                                                datosCliente(context),
                                                const SizedBox(height: 24),
                                                LayoutBuilder(
                                                    builder: (context, size) {
                                                  final nit = campo(
                                                      'nitFactura',
                                                      'NIT de facturación',
                                                      enabled);
                                                  final nombre = campo(
                                                      'nombreFactura',
                                                      'Nombre de facturación',
                                                      enabled);
                                                  if (size.maxWidth < 480) {
                                                    return Column(children: [
                                                      nit,
                                                      const SizedBox(
                                                          height: 20),
                                                      nombre
                                                    ]);
                                                  }
                                                  return Row(children: [
                                                    Expanded(child: nit),
                                                    const SizedBox(width: 16),
                                                    Expanded(
                                                        flex: 2, child: nombre)
                                                  ]);
                                                }),
                                                const SizedBox(height: 28),
                                                const Divider(),
                                                const SizedBox(height: 28),
                                                const SectionHeading(
                                                    title:
                                                        'Condiciones del documento'),
                                                const SizedBox(height: 22),
                                                FieldGrid(children: [
                                                  campo(
                                                      'vendedor',
                                                      'Código de vendedor',
                                                      enabled,
                                                      keyboardType:
                                                          TextInputType.number),
                                                  campo(
                                                      'bodega',
                                                      'Código de bodega',
                                                      enabled),
                                                  campo(
                                                      'fecha',
                                                      'Fecha (AAAA-MM-DD)',
                                                      enabled,
                                                      keyboardType:
                                                          TextInputType
                                                              .datetime),
                                                  DropdownButtonFormField<
                                                      String>(
                                                    value: condicion,
                                                    decoration:
                                                        const InputDecoration(
                                                            labelText:
                                                                'Condición'),
                                                    items: const [
                                                      DropdownMenuItem(
                                                          value: 'CON',
                                                          child:
                                                              Text('Contado')),
                                                      DropdownMenuItem(
                                                          value: 'CRE',
                                                          child:
                                                              Text('Crédito'))
                                                    ],
                                                    onChanged: enabled
                                                        ? (valor) async {
                                                            if (valor == null) {
                                                              return;
                                                            }
                                                            final ok = await context
                                                                .read<
                                                                    CabeceraCubit>()
                                                                .cambiarCondicion(
                                                                    valor,
                                                                    clienteSeleccionado);
                                                            if (ok && mounted) {
                                                              setState(() =>
                                                                  condicion =
                                                                      valor);
                                                            }
                                                          }
                                                        : null,
                                                  ),
                                                  campo('tipoCambio',
                                                      'Tipo de cambio', enabled,
                                                      keyboardType:
                                                          const TextInputType
                                                              .numberWithOptions(
                                                              decimal: true,
                                                              signed: true)),
                                                ]),
                                                const SizedBox(height: 20),
                                                Wrap(
                                                    spacing: 24,
                                                    runSpacing: 6,
                                                    children: [
                                                      Text(
                                                          'Vencimiento al abrir: ${(cabecera?['vencimiento'] as String?)?.split('T').first ?? 'Sin fecha'}',
                                                          style:
                                                              Theme.of(context)
                                                                  .textTheme
                                                                  .bodySmall),
                                                      Text(
                                                          'Días al abrir: ${cabecera?['diasCredito'] ?? 0}',
                                                          style:
                                                              Theme.of(context)
                                                                  .textTheme
                                                                  .bodySmall),
                                                    ]),
                                                const SizedBox(height: 28),
                                                const Divider(),
                                                const SizedBox(height: 28),
                                                const SectionHeading(
                                                    title:
                                                        'Entrega y observaciones'),
                                                const SizedBox(height: 22),
                                                campo(
                                                    'direccionEntrega',
                                                    'Dirección de entrega',
                                                    enabled),
                                                const SizedBox(height: 20),
                                                campo('observaciones',
                                                    'Observaciones', enabled,
                                                    maxLines: 3),
                                              ])),
                                      const SizedBox(height: 28),
                                      SectionHeading(
                                          title: 'Líneas',
                                          description:
                                              '${lineas.length} ${lineas.length == 1 ? 'línea' : 'líneas'}',
                                          trailing: editable
                                              ? OutlinedButton.icon(
                                                  onPressed: state.busy
                                                      ? null
                                                      : agregarLinea,
                                                  icon: const Icon(Icons.add,
                                                      size: 18),
                                                  label: const Text(
                                                      'Agregar línea'))
                                              : null),
                                      const SizedBox(height: 14),
                                      SurfacePanel(
                                          padding: EdgeInsets.zero,
                                          child: Column(children: [
                                            if (lineas.isEmpty)
                                              Padding(
                                                  padding:
                                                      const EdgeInsets.all(32),
                                                  child: Column(children: [
                                                    const Icon(
                                                        Icons.list_alt_outlined,
                                                        size: 30,
                                                        color: AppColors.muted),
                                                    const SizedBox(height: 12),
                                                    Text('Sin líneas.',
                                                        style: Theme.of(context)
                                                            .textTheme
                                                            .titleMedium),
                                                  ]))
                                            else
                                              _Lineas(
                                                  lineas: lineas,
                                                  onModificar: editable &&
                                                          !state.busy &&
                                                          !seleccionEnCurso
                                                      ? modificarLinea
                                                      : null),
                                            if (state.data?['totales'] != null)
                                              Padding(
                                                  padding:
                                                      const EdgeInsets.fromLTRB(
                                                          24, 20, 24, 16),
                                                  child: Wrap(
                                                      spacing: 24,
                                                      runSpacing: 10,
                                                      children: [
                                                        for (final dato in {
                                                          'Subtotal':
                                                              'subtotal',
                                                          'Descuentos':
                                                              'descuentoTotal',
                                                          'IVA': 'iva',
                                                          'Impuesto 1':
                                                              'impuesto1'
                                                        }.entries)
                                                          Text(
                                                              '${dato.key}: ${amount(state.data!['totales'][dato.value])}',
                                                              style: Theme.of(
                                                                      context)
                                                                  .textTheme
                                                                  .bodySmall),
                                                      ])),
                                            const Divider(),
                                            Padding(
                                                padding:
                                                    const EdgeInsets.symmetric(
                                                        horizontal: 24,
                                                        vertical: 20),
                                                child: Row(children: [
                                                  const Expanded(
                                                      child: Text(
                                                          'Total calculado',
                                                          style: TextStyle(
                                                              fontWeight:
                                                                  FontWeight
                                                                      .w600))),
                                                  Text(
                                                      amount(state.data?[
                                                                  'totales']
                                                              ?['total'] ??
                                                          cabecera?['total']),
                                                      style:
                                                          numericStyle.copyWith(
                                                              fontSize: 20,
                                                              fontWeight:
                                                                  FontWeight
                                                                      .w700)),
                                                ])),
                                          ])),
                                    ]),
                              ));
                        }),
            ),
          );
        },
      );
}

class _Lineas extends StatelessWidget {
  const _Lineas({required this.lineas, this.onModificar});
  final List<dynamic> lineas;
  final ValueChanged<int>? onModificar;
  Widget producto(dynamic linea) => _Producto(
      item: linea,
      onModificar: onModificar != null && linea['item'] is num
          ? () => onModificar!((linea['item'] as num).toInt())
          : null);
  @override
  Widget build(BuildContext context) => LayoutBuilder(builder: (context, size) {
        final wide = size.maxWidth >= 680;
        return Column(children: [
          if (wide)
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 14),
              decoration: const BoxDecoration(
                  color: AppColors.soft,
                  borderRadius:
                      BorderRadius.vertical(top: Radius.circular(12))),
              child: const DefaultTextStyle(
                  style: TextStyle(
                      fontSize: 12,
                      color: AppColors.muted,
                      fontWeight: FontWeight.w600),
                  child: Row(children: [
                    Expanded(child: Text('Producto')),
                    SizedBox(width: 90, child: Text('Medida')),
                    SizedBox(
                        width: 90,
                        child: Text('Cantidad', textAlign: TextAlign.right)),
                    SizedBox(
                        width: 110,
                        child: Text('Precio', textAlign: TextAlign.right)),
                    SizedBox(
                        width: 110,
                        child: Text('Total', textAlign: TextAlign.right)),
                  ])),
            ),
          for (var i = 0; i < lineas.length; i++) ...[
            if (i > 0) const Divider(),
            Padding(
                padding: const EdgeInsets.all(24),
                child: wide
                    ? Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                            Expanded(
                                child: Padding(
                                    padding: const EdgeInsets.only(right: 20),
                                    child: producto(lineas[i]))),
                            SizedBox(
                                width: 90,
                                child: Text('${lineas[i]['medida'] ?? '—'}')),
                            SizedBox(
                                width: 90,
                                child: Text('${lineas[i]['cantidad'] ?? 0}',
                                    textAlign: TextAlign.right,
                                    style: numericStyle)),
                            SizedBox(
                                width: 110,
                                child: Text(amount(lineas[i]['precio']),
                                    textAlign: TextAlign.right,
                                    style: numericStyle)),
                            SizedBox(
                                width: 110,
                                child: Text(amount(lineas[i]['total']),
                                    textAlign: TextAlign.right,
                                    style: numericStyle.copyWith(
                                        fontWeight: FontWeight.w600))),
                          ])
                    : Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                            producto(lineas[i]),
                            const SizedBox(height: 16),
                            Wrap(spacing: 20, runSpacing: 8, children: [
                              Text('Cantidad: ${lineas[i]['cantidad'] ?? 0}'),
                              Text('Medida: ${lineas[i]['medida'] ?? '—'}'),
                            ]),
                            const SizedBox(height: 12),
                            Row(children: [
                              Expanded(
                                  child: Text(
                                      'Precio: ${amount(lineas[i]['precio'])}',
                                      style: Theme.of(context)
                                          .textTheme
                                          .bodySmall)),
                              Text(amount(lineas[i]['total']),
                                  style: numericStyle.copyWith(
                                      fontWeight: FontWeight.w600))
                            ]),
                          ])),
          ],
        ]);
      });
}

class _Producto extends StatelessWidget {
  const _Producto({required this.item, this.onModificar});
  final dynamic item;
  final VoidCallback? onModificar;
  @override
  Widget build(BuildContext context) =>
      Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text('${item['producto'] ?? ''}',
            style: const TextStyle(fontWeight: FontWeight.w600)),
        const SizedBox(height: 4),
        Text('${item['descripcion'] ?? ''}',
            style: Theme.of(context).textTheme.bodySmall),
        if (onModificar != null)
          TextButton.icon(
              onPressed: onModificar,
              icon: const Icon(Icons.edit_outlined, size: 16),
              label: const Text('Modificar')),
      ]);
}
