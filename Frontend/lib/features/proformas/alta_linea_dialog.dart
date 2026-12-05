import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import '../../core/presentation.dart';
import 'alta_linea_cubit.dart';

class AltaLineaDialog extends StatefulWidget {
  const AltaLineaDialog({super.key});
  @override
  State<AltaLineaDialog> createState() => _AltaLineaDialogState();
}

class _AltaLineaDialogState extends State<AltaLineaDialog> {
  final producto = TextEditingController();
  final descripcion = TextEditingController();
  final cantidad = TextEditingController(text: '1');
  final precio = TextEditingController();
  final descuento = TextEditingController(text: '0');
  final iva = TextEditingController();
  String? medida;
  bool precioEditado = false;
  @override
  void dispose() {
    for (final c in [producto, descripcion, cantidad, precio, descuento, iva]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> seleccionar() async {
    final cubit = context.read<AltaLineaCubit>();
    if (!await cubit.preparar(producto.text) || !mounted) return;
    final prep = cubit.state.preparacion!;
    final p = prep['producto'] as Map<String, dynamic>;
    final medidas = prep['medidas'] as List<dynamic>;
    setState(() {
      descripcion.text = p['descripcion']?.toString() ?? '';
      cantidad.text = '1';
      descuento.text = '0';
      iva.text = p['iva']?.toString() ?? '0';
      medida = medidas.any((m) => m['codigo'] == p['medida'])
          ? p['medida'] as String
          : medidas.first['codigo'] as String;
      producto.text = p['codigo'] as String;
      precioEditado = false;
    });
    await consultar();
  }

  Future<void> consultar() async {
    final q = double.tryParse(cantidad.text);
    if (q == null || !q.isFinite || medida == null) return;
    await context
        .read<AltaLineaCubit>()
        .consultarPrecio(producto.text, medida!, q);
    if (!mounted) return;
    final respuesta = context.read<AltaLineaCubit>().state.precio;
    if (respuesta != null && !precioEditado) {
      precio.text = respuesta['precio'].toString();
    }
  }

  Future<void> agregar() async {
    final cubit = context.read<AltaLineaCubit>();
    final permisos =
        cubit.state.preparacion!['permisos'] as Map<String, dynamic>;
    final q = double.tryParse(cantidad.text),
        d = double.tryParse(descuento.text),
        i = double.tryParse(iva.text),
        p = double.tryParse(precio.text);
    if (q == null || !q.isFinite || d == null || !d.isFinite || i == null || !i.isFinite || (precioEditado && (p == null || !p.isFinite))) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(
          content:
              Text('Revisa el formato de cantidad, precio, descuento e IVA.')));
      return;
    }
    final datos = <String, dynamic>{
      'producto': producto.text,
      'medida': medida,
      'cantidad': q,
      'descuento': d,
      if (permisos['descripcion'] == true) 'descripcion': descripcion.text,
      if (permisos['iva'] == true) 'porcentajeIva': i,
      if (permisos['precio'] == true && precioEditado) 'precio': p,
    };
    await cubit.agregar(datos);
    if (!mounted) return;
    if (cubit.state.confirmarCosto) {
      final confirmar = await showDialog<bool>(
          context: context,
          builder: (context) => AlertDialog(
                title: const Text('Precio menor al costo'),
                content: Text(cubit.state.error ?? ''),
                actions: [
                  TextButton(
                      onPressed: () => Navigator.pop(context, false),
                      child: const Text('Cancelar')),
                  FilledButton(
                      onPressed: () => Navigator.pop(context, true),
                      child: const Text('Continuar'))
                ],
              ));
      if (!mounted) return;
      if (confirmar == true) {
        await cubit.agregar({...datos, 'confirmarBajoCosto': true});
      }
    }
    if (mounted && cubit.state.resultado != null) {
      Navigator.pop(context, cubit.state.resultado);
    }
  }

  @override
  Widget build(BuildContext context) =>
      BlocBuilder<AltaLineaCubit, AltaLineaState>(builder: (context, state) {
        final prep = state.preparacion;
        final permisos = prep?['permisos'] as Map<String, dynamic>? ?? {};
        final medidas = prep?['medidas'] as List<dynamic>? ?? [];
        final enabled = !state.busy && !state.guardadaConError;
        return PopScope(
            canPop: !state.busy,
            child: Dialog(
              insetPadding: const EdgeInsets.all(16),
              child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 640),
                  child: Column(mainAxisSize: MainAxisSize.min, children: [
                    Padding(
                        padding: const EdgeInsets.fromLTRB(24, 20, 12, 12),
                        child: Row(children: [
                          Expanded(
                              child: Text('Agregar línea',
                                  style:
                                      Theme.of(context).textTheme.titleLarge)),
                          IconButton(
                              tooltip: 'Cerrar',
                              onPressed: state.busy
                                  ? null
                                  : () => Navigator.pop(
                                      context,
                                      state.guardadaConError
                                          ? <String, dynamic>{
                                              'actualizar': true
                                            }
                                          : null),
                              icon: const Icon(Icons.close)),
                        ])),
                    if (state.busy) const LinearProgressIndicator(minHeight: 2),
                    Flexible(
                        child: SingleChildScrollView(
                            padding: const EdgeInsets.fromLTRB(24, 12, 24, 24),
                            child: Column(
                                crossAxisAlignment: CrossAxisAlignment.stretch,
                                children: [
                                  if (state.error != null &&
                                      !state.confirmarCosto)
                                    InlineNotice(
                                        text: state.error!,
                                        kind: NoticeKind.error),
                                  TextField(
                                      controller: producto,
                                      enabled: enabled,
                                      autofocus: true,
                                      onChanged: (_) {
                                        context
                                            .read<AltaLineaCubit>()
                                            .cambiarProducto();
                                        setState(() => medida = null);
                                      },
                                      onSubmitted: (_) => seleccionar(),
                                      decoration: const InputDecoration(
                                          labelText: 'Código de producto')),
                                  const SizedBox(height: 12),
                                  OutlinedButton.icon(
                                      onPressed: enabled &&
                                              producto.text.trim().isNotEmpty
                                          ? seleccionar
                                          : null,
                                      icon: const Icon(Icons.search, size: 18),
                                      label:
                                          const Text('Seleccionar producto')),
                                  if (prep != null) ...[
                                    const SizedBox(height: 24),
                                    TextField(
                                        controller: descripcion,
                                        enabled: enabled &&
                                            permisos['descripcion'] == true,
                                        decoration: const InputDecoration(
                                            labelText: 'Descripción')),
                                    const SizedBox(height: 20),
                                    DropdownButtonFormField<String>(
                                        value: medida,
                                        isExpanded: true,
                                        decoration: const InputDecoration(
                                            labelText: 'Medida de venta'),
                                        items: [
                                          for (final m in medidas)
                                            DropdownMenuItem(
                                                value: m['codigo'] as String,
                                                child: Text(
                                                    '${m['codigo']} · ${m['descripcion'] ?? ''}',
                                                    overflow:
                                                        TextOverflow.ellipsis))
                                        ],
                                        onChanged: enabled
                                            ? (v) async {
                                                setState(() {
                                                  medida = v;
                                                  precioEditado = false;
                                                });
                                                await consultar();
                                              }
                                            : null),
                                    const SizedBox(height: 20),
                                    FieldGrid(children: [
                                      TextField(
                                          controller: cantidad,
                                          enabled: enabled,
                                          keyboardType: const TextInputType
                                              .numberWithOptions(
                                              decimal: true, signed: true),
                                          onSubmitted: (_) => consultar(),
                                          decoration: const InputDecoration(
                                              labelText: 'Cantidad')),
                                      TextField(
                                          controller: precio,
                                          enabled: enabled &&
                                              permisos['precio'] == true,
                                          onChanged: (_) =>
                                              precioEditado = true,
                                          keyboardType: const TextInputType
                                              .numberWithOptions(
                                              decimal: true, signed: true),
                                          decoration: const InputDecoration(
                                              labelText: 'Precio base')),
                                      TextField(
                                          controller: descuento,
                                          enabled: enabled &&
                                              permisos['descuento'] == true,
                                          keyboardType: const TextInputType
                                              .numberWithOptions(
                                              decimal: true, signed: true),
                                          decoration: const InputDecoration(
                                              labelText:
                                                  'Descuento producto (%)')),
                                      TextField(
                                          controller: iva,
                                          enabled: enabled &&
                                              permisos['iva'] == true,
                                          keyboardType: const TextInputType
                                              .numberWithOptions(
                                              decimal: true, signed: true),
                                          decoration: const InputDecoration(
                                              labelText: 'IVA (%)')),
                                    ]),
                                    const SizedBox(height: 12),
                                    if (state.precio != null)
                                      Text(
                                          'Tipo de precio: ${state.precio!['tipoPrecio']} · Lista: ${state.precio!['lista']}',
                                          style: Theme.of(context)
                                              .textTheme
                                              .bodySmall),
                                    Align(
                                        alignment: Alignment.centerLeft,
                                        child: TextButton.icon(
                                            onPressed:
                                                enabled ? consultar : null,
                                            icon: const Icon(Icons.refresh,
                                                size: 17),
                                            label: const Text(
                                                'Consultar precio'))),
                                  ],
                                ]))),
                    const Divider(),
                    Padding(
                        padding: const EdgeInsets.all(20),
                        child: Wrap(
                            alignment: WrapAlignment.end,
                            runSpacing: 8,
                            children: [
                              TextButton(
                                  onPressed: state.busy
                                      ? null
                                      : () => Navigator.pop(
                                          context,
                                          state.guardadaConError
                                              ? <String, dynamic>{
                                                  'actualizar': true
                                                }
                                              : null),
                                  child: Text(state.guardadaConError
                                      ? 'Cerrar y actualizar'
                                      : 'Cancelar')),
                              const SizedBox(width: 8),
                              FilledButton.icon(
                                  onPressed: enabled &&
                                          prep != null &&
                                          state.precio != null
                                      ? agregar
                                      : null,
                                  icon: const Icon(Icons.add, size: 18),
                                  label: Text(state.busy
                                      ? 'Procesando…'
                                      : 'Agregar línea')),
                            ])),
                  ])),
            ));
      });
}
