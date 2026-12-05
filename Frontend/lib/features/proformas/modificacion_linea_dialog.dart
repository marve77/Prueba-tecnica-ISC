import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import '../../core/presentation.dart';
import 'modificacion_linea_cubit.dart';

class ModificacionLineaDialog extends StatefulWidget {
  const ModificacionLineaDialog({super.key});
  @override
  State<ModificacionLineaDialog> createState() =>
      _ModificacionLineaDialogState();
}

class _ModificacionLineaDialogState extends State<ModificacionLineaDialog> {
  final descripcion = TextEditingController();
  final campos = {
    for (final i in [2, 16, 17, 7, 19]) i: TextEditingController()
  };
  final valores = <int, double>{};
  final cambios = <Map<String, dynamic>>[];
  bool cargada = false;
  bool pendienteCalculo = false;
  int? campoActivo;
  static const claves = {
    2: 'cantidad',
    16: 'precioBase',
    17: 'tipoCambio',
    7: 'porcentajeDescuentoProducto',
    19: 'porcentajeIva'
  };
  static const etiquetas = {
    2: 'Cantidad',
    16: 'Precio base',
    17: 'Factor de cambio de la línea',
    7: 'Descuento de producto (%)',
    19: 'IVA (%)'
  };

  @override
  void dispose() {
    descripcion.dispose();
    for (final c in campos.values) {
      c.dispose();
    }
    super.dispose();
  }

  void cargar(Map<String, dynamic> vista, {bool inicial = false}) {
    final linea = vista['linea'] as Map<String, dynamic>;
    if (inicial) descripcion.text = linea['descripcion']?.toString() ?? '';
    for (final entrada in claves.entries) {
      final valor = (linea[entrada.value] as num?)?.toDouble() ?? 0;
      campos[entrada.key]!.text = valor.toString();
      valores[entrada.key] = valor;
    }
    cargada = true;
    pendienteCalculo = false;
  }

  bool permitido(int campo, Map<String, dynamic> permisos) => switch (campo) {
        2 => true,
        16 => permisos['precio'] == true,
        17 => permisos['cambio'] == true,
        7 => permisos['descuento'] == true,
        19 => permisos['iva'] == true,
        _ => false
      };

  bool registrar(int campo) {
    final vista = context.read<ModificacionLineaCubit>().state.vista;
    if (vista == null ||
        !cargada ||
        !permitido(campo, vista['permisos'] as Map<String, dynamic>)) {
      return true;
    }
    final valor = double.tryParse(campos[campo]!.text.trim());
    if (valor == null || !valor.isFinite) return false;
    if ((campo == 2 && valor <= 0) || (campo == 7 && valor < 0)) {
      return false;
    }
    if (valor != valores[campo]) {
      cambios.add({'campo': campo, 'valor': valor});
      valores[campo] = valor;
    }
    return true;
  }

  Map<String, dynamic>? solicitud() {
    // Primero termina el último control editado; después cualquier cambio pendiente.
    final orden = {if (campoActivo != null) campoActivo!, ...campos.keys};
    for (final campo in orden) {
      if (!registrar(campo)) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(
            content: Text('Revisa ${etiquetas[campo]!.toLowerCase()}.')));
        return null;
      }
    }
    final permisos = context
        .read<ModificacionLineaCubit>()
        .state
        .vista!['permisos'] as Map<String, dynamic>;
    return {
      'cambios': cambios.map((c) => Map<String, dynamic>.from(c)).toList(),
      if (permisos['descripcion'] == true) 'descripcion': descripcion.text
    };
  }

  Future<void> recalcular() async {
    final datos = solicitud();
    if (datos == null) return;
    final cubit = context.read<ModificacionLineaCubit>();
    if (await cubit.calcular(datos) && mounted) {
      setState(() => cargar(cubit.state.vista!));
    }
  }

  Future<void> guardar() async {
    final datos = solicitud();
    if (datos == null) return;
    final cubit = context.read<ModificacionLineaCubit>();
    await cubit.guardar(datos);
    if (!mounted) return;
    if (cubit.state.confirmarCosto) {
      final continuar = await showDialog<bool>(
          context: context,
          builder: (dialogContext) => AlertDialog(
                  title: const Text('Precio menor al costo'),
                  content: Text(cubit.state.error ?? ''),
                  actions: [
                    TextButton(
                        onPressed: () => Navigator.pop(dialogContext, false),
                        child: const Text('Cancelar')),
                    FilledButton(
                        onPressed: () => Navigator.pop(dialogContext, true),
                        child: const Text('Continuar'))
                  ]));
      if (!mounted) return;
      if (continuar == true) {
        await cubit.guardar({...datos, 'confirmarBajoCosto': true});
      }
    }
    if (mounted && cubit.state.resultado != null) {
      Navigator.pop(context, cubit.state.resultado);
    }
  }

  void cerrar(ModificacionLineaState state) => Navigator.pop(context,
      state.actualizarDetalle ? <String, dynamic>{'actualizar': true} : null);

  @override
  Widget build(BuildContext context) =>
      BlocConsumer<ModificacionLineaCubit, ModificacionLineaState>(
          listener: (context, state) {
        if (!cargada && state.vista != null) {
          cargar(state.vista!, inicial: true);
        }
      }, builder: (context, state) {
        final linea = state.vista?['linea'] as Map<String, dynamic>?;
        final permisos =
            state.vista?['permisos'] as Map<String, dynamic>? ?? {};
        final enabled = !state.busy && !state.actualizarDetalle;
        return PopScope(
            canPop: !state.busy && !state.actualizarDetalle,
            child: Dialog(
                insetPadding: const EdgeInsets.all(16),
                child: ConstrainedBox(
                    constraints: const BoxConstraints(maxWidth: 640),
                    child: Column(mainAxisSize: MainAxisSize.min, children: [
                      Padding(
                          padding: const EdgeInsets.fromLTRB(24, 20, 12, 12),
                          child: Row(children: [
                            Expanded(
                                child: Text('Modificar línea',
                                    style: Theme.of(context)
                                        .textTheme
                                        .titleLarge)),
                            IconButton(
                                tooltip: 'Cerrar',
                                onPressed:
                                    state.busy ? null : () => cerrar(state),
                                icon: const Icon(Icons.close))
                          ])),
                      if (state.busy)
                        const LinearProgressIndicator(minHeight: 2),
                      Flexible(
                          child: SingleChildScrollView(
                              padding:
                                  const EdgeInsets.fromLTRB(24, 12, 24, 24),
                              child: Column(
                                  crossAxisAlignment:
                                      CrossAxisAlignment.stretch,
                                  children: [
                                    if (state.error != null) ...[
                                      InlineNotice(
                                          text: state.error!,
                                          kind: NoticeKind.error),
                                      const SizedBox(height: 16)
                                    ],
                                    if (linea != null) ...[
                                      Text(
                                          '${linea['producto']} · ${linea['medida']}',
                                          style: Theme.of(context)
                                              .textTheme
                                              .titleMedium),
                                      const SizedBox(height: 20),
                                      TextField(
                                          controller: descripcion,
                                          enabled: enabled &&
                                              permisos['descripcion'] == true,
                                          maxLength: 1000,
                                          decoration: const InputDecoration(
                                              labelText: 'Descripción')),
                                      const SizedBox(height: 12),
                                      LayoutBuilder(
                                          builder: (context, constraints) {
                                        final ancho = constraints.maxWidth >=
                                                460
                                            ? (constraints.maxWidth - 16) / 2
                                            : constraints.maxWidth;
                                        return Wrap(
                                            spacing: 16,
                                            runSpacing: 16,
                                            children: [
                                              for (final entrada
                                                  in campos.entries)
                                                SizedBox(
                                                    width: ancho,
                                                    child: Focus(
                                                        onFocusChange: (focus) {
                                                          if (focus) {
                                                            campoActivo =
                                                                entrada.key;
                                                          } else if (!state
                                                              .busy) {
                                                            registrar(
                                                                entrada.key);
                                                          }
                                                        },
                                                        child: TextField(
                                                            controller:
                                                                entrada.value,
                                                            enabled: enabled &&
                                                                permitido(
                                                                    entrada.key,
                                                                    permisos),
                                                            keyboardType:
                                                                const TextInputType
                                                                    .numberWithOptions(
                                                                    decimal:
                                                                        true,
                                                                    signed:
                                                                        true),
                                                            onChanged: (_) =>
                                                                setState(() =>
                                                                    pendienteCalculo =
                                                                        true),
                                                            decoration: InputDecoration(
                                                                labelText:
                                                                    etiquetas[
                                                                        entrada
                                                                            .key]))))
                                            ]);
                                      }),
                                      if (permisos['descuento'] != true) ...[
                                        const SizedBox(height: 12),
                                        Text(
                                            'El descuento de producto no se puede editar en esta configuración.',
                                            style: Theme.of(context)
                                                .textTheme
                                                .bodySmall)
                                      ],
                                      const SizedBox(height: 24),
                                      SurfacePanel(
                                          child: Column(
                                              crossAxisAlignment:
                                                  CrossAxisAlignment.stretch,
                                              children: [
                                            Text(
                                                pendienteCalculo
                                                    ? 'Importes anteriores · pendiente de recalcular'
                                                    : 'Importes de la línea',
                                                style: Theme.of(context)
                                                    .textTheme
                                                    .titleSmall),
                                            const SizedBox(height: 12),
                                            Wrap(
                                                spacing: 20,
                                                runSpacing: 8,
                                                children: [
                                                  Text(
                                                      'Subtotal: ${amount(linea['subtotal'])}'),
                                                  Text(
                                                      'Descuentos: ${amount(linea['descuentoTotal'])}'),
                                                  Text(
                                                      'IVA: ${amount(linea['iva'])}'),
                                                  Text(
                                                      'Impuesto 1: ${amount(linea['impuesto1'])}')
                                                ]),
                                            const SizedBox(height: 12),
                                            Text(
                                                'Total: ${amount(linea['total'])}',
                                                style: numericStyle.copyWith(
                                                    fontWeight:
                                                        FontWeight.w700))
                                          ])),
                                      const SizedBox(height: 12),
                                      Text(
                                          'Los totales del documento se recalculan al guardar.',
                                          style: Theme.of(context)
                                              .textTheme
                                              .bodySmall),
                                    ] else if (!state.busy)
                                      OutlinedButton(
                                          onPressed: () => context
                                              .read<ModificacionLineaCubit>()
                                              .preparar(),
                                          child: const Text('Volver a cargar')),
                                  ]))),
                      const Divider(),
                      Padding(
                          padding: const EdgeInsets.all(20),
                          child: Wrap(
                              spacing: 12,
                              runSpacing: 12,
                              alignment: WrapAlignment.end,
                              children: [
                                TextButton(
                                    onPressed:
                                        state.busy ? null : () => cerrar(state),
                                    child: Text(state.actualizarDetalle
                                        ? 'Cerrar y actualizar'
                                        : 'Cancelar')),
                                if (!state.actualizarDetalle) ...[
                                  OutlinedButton(
                                      onPressed: enabled && linea != null
                                          ? recalcular
                                          : null,
                                      child: const Text('Recalcular')),
                                  FilledButton.icon(
                                      onPressed: enabled && linea != null
                                          ? guardar
                                          : null,
                                      icon: const Icon(Icons.save_outlined,
                                          size: 18),
                                      label: const Text('Guardar cambios')),
                                ]
                              ]))
                    ]))));
      });
}
