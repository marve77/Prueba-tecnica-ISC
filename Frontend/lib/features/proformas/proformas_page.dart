import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';

import '../../core/config.dart' as config;
import '../../data/proformas_repository.dart';
import 'proformas_cubit.dart';

class ProformasPage extends StatefulWidget {
  const ProformasPage({super.key});

  @override
  State<ProformasPage> createState() => _ProformasPageState();
}

class _ProformasPageState extends State<ProformasPage> {
  final _numero = TextEditingController();
  String? _tipo;

  @override
  void dispose() {
    _numero.dispose();
    super.dispose();
  }

  String _fecha(DateTime? fecha) => fecha == null
      ? '—'
      : '${fecha.day.toString().padLeft(2, '0')}/${fecha.month.toString().padLeft(2, '0')}/${fecha.year}';

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(
          title: const Text('Proformas',
              style: TextStyle(fontWeight: FontWeight.w700)),
          backgroundColor: Colors.white,
          actions: [
            IconButton(
                tooltip: 'Actualizar',
                onPressed: () => context.read<ProformasCubit>().cargar(),
                icon: const Icon(Icons.refresh))
          ],
        ),
        body: BlocConsumer<ProformasCubit, ProformasState>(
            listener: (context, state) {
          if (state.notice != null) {
            final tipo =
                state.tipos.where((t) => t.codigo == _tipo).firstOrNull;
            _numero.text = tipo?.correlativo?.toStringAsFixed(0) ?? '';
          }
        }, builder: (context, state) {
          final selected =
              state.tipos.where((t) => t.codigo == _tipo).firstOrNull;
          return Center(
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 1100),
              child: ListView(padding: const EdgeInsets.all(24), children: [
                Wrap(
                    alignment: WrapAlignment.spaceBetween,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    spacing: 16,
                    runSpacing: 12,
                    children: [
                      const Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text('Documentos del período',
                                style: TextStyle(
                                    fontSize: 25, fontWeight: FontWeight.w700)),
                            SizedBox(height: 4),
                            Text(
                                'Consulta y crea proformas para la empresa seleccionada.'),
                          ]),
                      Chip(
                          avatar: const Icon(Icons.business_outlined, size: 18),
                          label: Text(
                              '${config.empresa}  ·  ${config.mes.toString().padLeft(2, '0')}/${config.anio}')),
                    ]),
                const SizedBox(height: 24),
                if (state.error != null)
                  _Message(text: state.error!, isError: true),
                if (state.notice != null) _Message(text: state.notice!),
                if (state.pendienteTipo != null)
                  Padding(
                    padding: const EdgeInsets.only(bottom: 16),
                    child: OutlinedButton.icon(
                        onPressed: state.creating
                            ? null
                            : () => context.read<ProformasCubit>().liberar(),
                        icon: const Icon(Icons.lock_open),
                        label:
                            const Text('Reintentar liberación del documento')),
                  ),
                DecoratedBox(
                  decoration: BoxDecoration(
                      color: Colors.white,
                      border: Border.all(color: const Color(0xffdce4e3)),
                      borderRadius: BorderRadius.circular(12)),
                  child: Padding(
                    padding: const EdgeInsets.all(20),
                    child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('Nueva proforma',
                              style: TextStyle(
                                  fontSize: 18, fontWeight: FontWeight.w700)),
                          const SizedBox(height: 4),
                          const Text(
                              'Selecciona el tipo y confirma el número sugerido.'),
                          const SizedBox(height: 16),
                          LayoutBuilder(builder: (context, constraints) {
                            final fields = [
                              DropdownButtonFormField<String>(
                                value: selected?.codigo,
                                decoration: const InputDecoration(
                                    labelText: 'Tipo de documento',
                                    border: OutlineInputBorder()),
                                isExpanded: true,
                                items: state.tipos
                                    .map((t) => DropdownMenuItem(
                                        value: t.codigo,
                                        child: Text(
                                            '${t.codigo} · ${t.descripcion}',
                                            overflow: TextOverflow.ellipsis)))
                                    .toList(),
                                onChanged: state.creating ||
                                        state.pendienteTipo != null
                                    ? null
                                    : (value) {
                                        setState(() {
                                          _tipo = value;
                                          final tipo = state.tipos
                                              .where((t) => t.codigo == value)
                                              .firstOrNull;
                                          _numero.text = tipo?.correlativo
                                                  ?.toStringAsFixed(0) ??
                                              '';
                                        });
                                      },
                              ),
                              TextField(
                                  controller: _numero,
                                  enabled: !state.creating &&
                                      state.pendienteTipo == null,
                                  decoration: const InputDecoration(
                                      labelText: 'Número',
                                      border: OutlineInputBorder()),
                                  onChanged: (_) => setState(() {})),
                              FilledButton(
                                  onPressed: selected == null ||
                                          _numero.text.trim().isEmpty ||
                                          state.creating ||
                                          state.pendienteTipo != null
                                      ? null
                                      : () => context
                                          .read<ProformasCubit>()
                                          .crear(selected.codigo,
                                              _numero.text.trim()),
                                  child: Padding(
                                      padding: const EdgeInsets.symmetric(
                                          vertical: 16),
                                      child: Text(state.creating
                                          ? 'Procesando…'
                                          : 'Crear proforma'))),
                            ];
                            if (constraints.maxWidth < 650) {
                              return Column(
                                  crossAxisAlignment:
                                      CrossAxisAlignment.stretch,
                                  children: [
                                    fields[0],
                                    const SizedBox(height: 12),
                                    fields[1],
                                    const SizedBox(height: 12),
                                    fields[2]
                                  ]);
                            }
                            return Row(children: [
                              Expanded(flex: 3, child: fields[0]),
                              const SizedBox(width: 12),
                              Expanded(flex: 2, child: fields[1]),
                              const SizedBox(width: 12),
                              fields[2]
                            ]);
                          }),
                          const SizedBox(height: 12),
                          Text(
                              'La creación registra el documento y libera su uso. Selecciónalo en la lista para editarlo.',
                              style: TextStyle(
                                  color: Colors.blueGrey.shade700,
                                  fontSize: 12)),
                        ]),
                  ),
                ),
                const SizedBox(height: 28),
                Row(children: [
                  const Expanded(
                      child: Text('Proformas',
                          style: TextStyle(
                              fontSize: 19, fontWeight: FontWeight.w700))),
                  Text(
                      '${state.items.length} ${state.items.length == 1 ? 'documento' : 'documentos'}')
                ]),
                const SizedBox(height: 12),
                if (state.loading)
                  const Center(
                      child: Padding(
                          padding: EdgeInsets.all(32),
                          child: CircularProgressIndicator()))
                else if (state.items.isEmpty)
                  Padding(
                      padding: const EdgeInsets.symmetric(vertical: 32),
                      child: Center(
                          child: Text(state.error == null
                              ? 'No hay proformas en este período.'
                              : 'No se pudo cargar la lista. Usa Actualizar para reintentar.')))
                else
                  ...state.items.map((item) =>
                      _ProformaRow(item: item, fecha: _fecha(item.fecha))),
              ]),
            ),
          );
        }),
      );
}

class _Message extends StatelessWidget {
  const _Message({required this.text, this.isError = false});
  final String text;
  final bool isError;
  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.only(bottom: 16),
        child: Material(
            color: isError ? const Color(0xffffeded) : const Color(0xffe8f4ee),
            borderRadius: BorderRadius.circular(8),
            child: Padding(
                padding: const EdgeInsets.all(14),
                child: Text(text,
                    style: TextStyle(
                        color: isError
                            ? const Color(0xff8b2424)
                            : const Color(0xff195b3a))))),
      );
}

class _ProformaRow extends StatelessWidget {
  const _ProformaRow({required this.item, required this.fecha});
  final Proforma item;
  final String fecha;
  @override
  Widget build(BuildContext context) => Card(
        color: Colors.white,
        elevation: 0,
        shape: RoundedRectangleBorder(
            side: const BorderSide(color: Color(0xffdce4e3)),
            borderRadius: BorderRadius.circular(10)),
        child: ListTile(
          onTap: () => context.go(
              '/proformas/${Uri.encodeComponent(item.tipo)}/${Uri.encodeComponent(item.numero)}'),
          contentPadding:
              const EdgeInsets.symmetric(horizontal: 18, vertical: 6),
          title: Text('${item.tipo} ${item.numero}',
              style: const TextStyle(fontWeight: FontWeight.w700)),
          subtitle: Text(
              '${item.cliente?.trim().isNotEmpty == true ? item.cliente : 'Cliente pendiente'} · $fecha'),
          trailing: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              crossAxisAlignment: CrossAxisAlignment.end,
              children: [
                Text(item.total == null ? '—' : item.total!.toStringAsFixed(2),
                    style: const TextStyle(fontWeight: FontWeight.w700)),
                Text(
                    'Estado: ${item.estatus?.trim().isNotEmpty == true ? item.estatus : '—'}',
                    style: Theme.of(context).textTheme.bodySmall),
              ]),
        ),
      );
}
