import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';
import '../../core/dependencies.dart';
import '../../data/proformas_repository.dart';
import 'cabecera_cubit.dart';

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
      final cliente = await context.read<CabeceraCubit>().buscarCliente(campos['cliente']!.text);
      if (cliente == null || !mounted) return;
      setState(() {
        clienteConsultado = cliente;
        clienteSeleccionado = true;
        campos['cliente']!.text = cliente['codigo']?.toString() ?? '';
        campos['nitFactura']!.text = cliente['nitFactura']?.toString() ?? '';
        campos['nombreFactura']!.text = cliente['nombreFactura']?.toString() ?? '';
        campos['direccionEntrega']!.text = cliente['direccion']?.toString() ?? '';
        campos['vendedor']!.text = cliente['vendedor']?.toString() ?? '';
      });
    } finally {
      seleccionEnCurso = false;
    }
  }

  @override
  Widget build(BuildContext context) =>
      BlocConsumer<CabeceraCubit, CabeceraState>(
        listener: (context, state) {
          if (!inicializado && state.data != null)
            setState(() => cargar(state.data!));
        },
        builder: (context, state) {
          final editable = state.data?['modo'] == 'modificar';
          final lineas = state.data?['lineas'] as List<dynamic>? ?? [];
          Future<void> salir() async {
            if (await context.read<CabeceraCubit>().salir() && context.mounted)
              context.go('/');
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
                        icon: const Icon(Icons.arrow_back),
                        tooltip: 'Volver y liberar'),
                    title: Text('Proforma ${widget.tipo} ${widget.numero}')),
                body: state.loading
                    ? const Center(child: CircularProgressIndicator())
                    : state.data == null
                        ? Center(
                            child: Column(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                Text(state.error ??
                                    'No se pudo abrir la proforma.'),
                                TextButton(
                                    onPressed: () =>
                                        context.read<CabeceraCubit>().abrir(),
                                    child: const Text('Reintentar'))
                              ]))
                        : Center(
                            child: ConstrainedBox(
                                constraints:
                                    const BoxConstraints(maxWidth: 950),
                                child: ListView(
                                    padding: const EdgeInsets.all(24),
                                    children: [
                                      if (state.data?['advertencia'] != null)
                                        Padding(
                                          padding: const EdgeInsets.only(bottom: 16),
                                          child: Text(state.data!['advertencia'].toString()),
                                        ),
                                      if (!editable)
                                        Padding(
                                            padding: const EdgeInsets.only(
                                                bottom: 16),
                                            child: Text(
                                                'Solo lectura: ${state.data?['motivo'] ?? ''}',
                                                style: const TextStyle(
                                                    fontWeight:
                                                        FontWeight.bold))),
                                      if (state.error != null)
                                        Padding(
                                            padding: const EdgeInsets.only(
                                                bottom: 16),
                                            child: Text(state.error!,
                                                style: TextStyle(
                                                    color: Theme.of(context)
                                                        .colorScheme
                                                        .error))),
                                      if (state.notice != null)
                                        Padding(
                                            padding: const EdgeInsets.only(
                                                bottom: 16),
                                            child: Text(state.notice!)),
                                      const Text('Cabecera',
                                          style: TextStyle(
                                              fontSize: 22,
                                              fontWeight: FontWeight.bold)),
                                      const SizedBox(height: 16),
                                      Wrap(
                                          spacing: 16,
                                          runSpacing: 16,
                                          children: [
                                            SizedBox(
                                                width: 280,
                                                child: Focus(
                                                  onFocusChange: (focus) {
                                                    if (!focus && editable && !state.busy) seleccionarCliente();
                                                  },
                                                  child: TextField(
                                                    controller:
                                                        campos['cliente'],
                                                    onChanged: (_) => setState(
                                                        () => clienteConsultado = null),
                                                    enabled:
                                                        editable && !state.busy,
                                                    decoration: const InputDecoration(
                                                        labelText:
                                                            'Código de cliente',
                                                        border:
                                                            OutlineInputBorder())))),
                                            OutlinedButton(
                                                onPressed: !editable ||
                                                        state.busy
                                                    ? null
                                                    : seleccionarCliente,
                                                child: const Text(
                                                    'Seleccionar cliente')),
                                            if (clienteConsultado != null)
                                              SizedBox(
                                                width: 280,
                                                child: Text(
                                                  'Cliente: ${clienteConsultado!['nombre'] ?? ''}\n'
                                                  'Tipo de precio: ${clienteConsultado!['tipoPrecio'] ?? ''}\n'
                                                  'Lista: ${clienteConsultado!['lista'] ?? ''}\n'
                                                  'Impuesto 1: ${clienteConsultado!['impuesto1'] ?? 0}%\n'
                                                  'Días de crédito: ${clienteConsultado!['diasCredito'] ?? 0}',
                                                ),
                                              ),
                                            SizedBox(
                                              width: 280,
                                              child: Text(
                                                'Vencimiento al abrir: ${(state.data?['cabecera']?['vencimiento'] as String?)?.split('T').first ?? 'Sin fecha'}\n'
                                                'Días al abrir: ${state.data?['cabecera']?['diasCredito'] ?? 0}',
                                              ),
                                            ),
                                            for (final entrada in {
                                              'nitFactura':
                                                  'NIT de facturación',
                                              'nombreFactura':
                                                  'Nombre de facturación',
                                              'vendedor': 'Código de vendedor',
                                              'bodega': 'Código de bodega',
                                              'fecha': 'Fecha (AAAA-MM-DD)',
                                              'tipoCambio': 'Tipo de cambio',
                                              'direccionEntrega':
                                                  'Dirección de entrega',
                                              'observaciones': 'Observaciones'
                                            }.entries)
                                              SizedBox(
                                                  width: 280,
                                                  child: Focus(
                                                    onFocusChange: (focus) {
                                                      if (focus || !editable || state.busy) return;
                                                      if (entrada.key == 'vendedor') context.read<CabeceraCubit>().revisarVendedor(campos['vendedor']!.text);
                                                      if (entrada.key == 'bodega') context.read<CabeceraCubit>().revisarBodega(campos['bodega']!.text);
                                                    },
                                                    child: TextField(
                                                      controller:
                                                          campos[entrada.key],
                                                      enabled: editable &&
                                                          !state.busy,
                                                      decoration: InputDecoration(
                                                          labelText:
                                                              entrada.value,
                                                          border:
                                                              const OutlineInputBorder())))),
                                            SizedBox(
                                                width: 280,
                                                child: DropdownButtonFormField<
                                                        String>(
                                                    value: condicion,
                                                    decoration:
                                                        const InputDecoration(
                                                            labelText:
                                                                'Condición',
                                                            border:
                                                                OutlineInputBorder()),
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
                                                    onChanged: editable &&
                                                            !state.busy
                                                        ? (valor) async {
                                                            if (valor == null) return;
                                                            final ok = await context.read<CabeceraCubit>().cambiarCondicion(valor, clienteSeleccionado);
                                                            if (ok && mounted) setState(() => condicion = valor);
                                                          }
                                                        : null)),
                                          ]),
                                      const SizedBox(height: 20),
                                      if (editable)
                                        Align(
                                            alignment: Alignment.centerLeft,
                                            child: FilledButton(
                                                onPressed: state.busy
                                                    ? null
                                                    : () {
                                                        final vendedor =
                                                            int.tryParse(campos[
                                                                    'vendedor']!
                                                                .text);
                                                        final cambio = double
                                                            .tryParse(campos[
                                                                    'tipoCambio']!
                                                                .text);
                                                        final fecha =
                                                            DateTime.tryParse(
                                                                campos['fecha']!
                                                                    .text);
                                                        if (vendedor == null ||
                                                            cambio == null ||
                                                            fecha == null) {
                                                          ScaffoldMessenger.of(
                                                                  context)
                                                              .showSnackBar(
                                                                  const SnackBar(
                                                                      content: Text(
                                                                          'Revisa el vendedor, la fecha y el tipo de cambio.')));
                                                          return;
                                                        }
                                                        context
                                                            .read<
                                                                CabeceraCubit>()
                                                            .guardar({
                                                          'cliente':
                                                              campos['cliente']!
                                                                  .text,
                                                          'vendedor': vendedor,
                                                          'bodega':
                                                              campos['bodega']!
                                                                  .text,
                                                          'fecha': fecha
                                                              .toIso8601String(),
                                                          'condicion':
                                                              condicion,
                                                          'tipoCambio': cambio,
                                                          'nitFactura': campos[
                                                                  'nitFactura']!
                                                              .text,
                                                          'nombreFactura': campos[
                                                                  'nombreFactura']!
                                                              .text,
                                                          'direccionEntrega':
                                                              campos['direccionEntrega']!
                                                                  .text,
                                                          'observaciones': campos[
                                                                  'observaciones']!
                                                              .text
                                                        });
                                                      },
                                                child: Text(state.busy
                                                    ? 'Guardando…'
                                                    : 'Guardar cabecera'))),
                                      const SizedBox(height: 28),
                                      const Text('Líneas',
                                          style: TextStyle(
                                              fontSize: 20,
                                              fontWeight: FontWeight.bold)),
                                      if (lineas.isEmpty)
                                        const Padding(
                                            padding: EdgeInsets.symmetric(
                                                vertical: 16),
                                            child: Text('Sin líneas.')),
                                      for (final item in lineas)
                                        ListTile(
                                            title: Text(
                                                '${item['producto'] ?? ''} · ${item['descripcion'] ?? ''}'),
                                            subtitle: Text(
                                                'Cantidad: ${item['cantidad'] ?? 0} · Precio: ${item['precio'] ?? 0}'),
                                            trailing:
                                                Text('${item['total'] ?? 0}')),
                                      Text(
                                          'Total: ${state.data?['cabecera']?['total'] ?? 0}'),
                                    ]))),
              ));
        },
      );
}
