import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';

import '../../core/config.dart' as config;
import '../../core/presentation.dart';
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

  @override
  Widget build(BuildContext context) => Scaffold(
        appBar: AppBar(
          title: const Row(mainAxisSize: MainAxisSize.min, children: [
            Icon(Icons.description_outlined, color: AppColors.accent, size: 23),
            SizedBox(width: 10),
            Text('Proformas'),
          ]),
          actions: [
            Padding(
              padding: const EdgeInsets.only(right: 12),
              child: IconButton(
                  tooltip: 'Actualizar',
                  onPressed: () => context.read<ProformasCubit>().cargar(),
                  icon: const Icon(Icons.refresh_rounded)),
            ),
          ],
        ),
        body: BlocConsumer<ProformasCubit, ProformasState>(
          listener: (context, state) {
            if (state.notice != null) {
              final tipo =
                  state.tipos.where((t) => t.codigo == _tipo).firstOrNull;
              _numero.text = tipo?.correlativo?.toStringAsFixed(0) ?? '';
            }
          },
          builder: (context, state) {
            final selected =
                state.tipos.where((t) => t.codigo == _tipo).firstOrNull;
            final disabled = state.creating || state.pendienteTipo != null;
            return LayoutBuilder(builder: (context, viewport) {
              final compact = viewport.maxWidth < 600;
              return Align(
                  alignment: Alignment.topCenter,
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(maxWidth: 1160),
                    child: ListView(
                        padding: EdgeInsets.symmetric(
                            horizontal: compact ? 16 : 32,
                            vertical: compact ? 24 : 36),
                        children: [
                          Wrap(
                              spacing: 20,
                              runSpacing: 16,
                              crossAxisAlignment: WrapCrossAlignment.center,
                              alignment: WrapAlignment.spaceBetween,
                              children: [
                                Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text('Documentos del período',
                                          style: Theme.of(context)
                                              .textTheme
                                              .headlineMedium),
                                      const SizedBox(height: 8),
                                      const Text(
                                          'Consulta y crea proformas para la empresa seleccionada.',
                                          style: TextStyle(
                                              color: AppColors.muted)),
                                    ]),
                                Column(
                                    crossAxisAlignment:
                                        CrossAxisAlignment.start,
                                    children: [
                                      Text(config.empresa,
                                          style: Theme.of(context)
                                              .textTheme
                                              .titleSmall),
                                      const SizedBox(height: 4),
                                      Text(
                                          'Período ${config.mes.toString().padLeft(2, '0')}/${config.anio}',
                                          style: Theme.of(context)
                                              .textTheme
                                              .bodySmall),
                                    ]),
                              ]),
                          const SizedBox(height: 28),
                          if (state.error != null)
                            InlineNotice(
                                text: state.error!, kind: NoticeKind.error),
                          if (state.notice != null)
                            InlineNotice(
                                text: state.notice!, kind: NoticeKind.success),
                          if (state.pendienteTipo != null)
                            Padding(
                              padding: const EdgeInsets.only(bottom: 16),
                              child: Align(
                                  alignment: Alignment.centerLeft,
                                  child: OutlinedButton.icon(
                                    onPressed: state.creating
                                        ? null
                                        : () => context
                                            .read<ProformasCubit>()
                                            .liberar(),
                                    icon: const Icon(Icons.lock_open_outlined,
                                        size: 18),
                                    label: const Text(
                                        'Reintentar liberación del documento'),
                                  )),
                            ),
                          SurfacePanel(
                              padding: EdgeInsets.all(compact ? 20 : 24),
                              child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    const SectionHeading(
                                        title: 'Nueva proforma',
                                        description:
                                            'Selecciona el tipo y confirma el número sugerido.'),
                                    const SizedBox(height: 24),
                                    LayoutBuilder(
                                        builder: (context, constraints) {
                                      final fields = [
                                        DropdownButtonFormField<String>(
                                          value: selected?.codigo,
                                          decoration: const InputDecoration(
                                              labelText: 'Tipo de documento'),
                                          isExpanded: true,
                                          items: state.tipos
                                              .map((t) => DropdownMenuItem(
                                                  value: t.codigo,
                                                  child: Text(
                                                      '${t.codigo} · ${t.descripcion}',
                                                      overflow: TextOverflow
                                                          .ellipsis)))
                                              .toList(),
                                          onChanged: disabled
                                              ? null
                                              : (value) {
                                                  setState(() {
                                                    _tipo = value;
                                                    final tipo = state.tipos
                                                        .where((t) =>
                                                            t.codigo == value)
                                                        .firstOrNull;
                                                    _numero.text = tipo
                                                            ?.correlativo
                                                            ?.toStringAsFixed(
                                                                0) ??
                                                        '';
                                                  });
                                                },
                                        ),
                                        TextField(
                                            controller: _numero,
                                            enabled: !disabled,
                                            style: numericStyle,
                                            decoration: const InputDecoration(
                                                labelText: 'Número'),
                                            onChanged: (_) => setState(() {})),
                                        FilledButton.icon(
                                          onPressed: selected == null ||
                                                  _numero.text.trim().isEmpty ||
                                                  disabled
                                              ? null
                                              : () => context
                                                  .read<ProformasCubit>()
                                                  .crear(selected.codigo,
                                                      _numero.text.trim()),
                                          icon: state.creating
                                              ? const SizedBox(
                                                  width: 17,
                                                  height: 17,
                                                  child:
                                                      CircularProgressIndicator(
                                                          strokeWidth: 2))
                                              : const Icon(Icons.add, size: 19),
                                          label: Text(state.creating
                                              ? 'Procesando…'
                                              : 'Crear proforma'),
                                        ),
                                      ];
                                      if (constraints.maxWidth < 650) {
                                        return Column(
                                            crossAxisAlignment:
                                                CrossAxisAlignment.stretch,
                                            children: [
                                              fields[0],
                                              const SizedBox(height: 16),
                                              fields[1],
                                              const SizedBox(height: 16),
                                              fields[2]
                                            ]);
                                      }
                                      return Row(children: [
                                        Expanded(flex: 3, child: fields[0]),
                                        const SizedBox(width: 16),
                                        Expanded(flex: 2, child: fields[1]),
                                        const SizedBox(width: 16),
                                        fields[2]
                                      ]);
                                    }),
                                    const SizedBox(height: 16),
                                    const Text(
                                        'La creación registra el documento y libera su uso. Selecciónalo en la lista para editarlo.',
                                        style: TextStyle(
                                            fontSize: 12,
                                            height: 1.5,
                                            color: AppColors.muted)),
                                  ])),
                          const SizedBox(height: 32),
                          SectionHeading(
                              title: 'Proformas',
                              trailing: Text(
                                  '${state.items.length} ${state.items.length == 1 ? 'documento' : 'documentos'}',
                                  style:
                                      Theme.of(context).textTheme.bodySmall)),
                          const SizedBox(height: 14),
                          SurfacePanel(
                              padding: EdgeInsets.zero,
                              child: state.loading
                                  ? const LoadingRows()
                                  : state.items.isEmpty
                                      ? Padding(
                                          padding: const EdgeInsets.symmetric(
                                              horizontal: 24, vertical: 40),
                                          child: Column(children: [
                                            Icon(
                                                state.error == null
                                                    ? Icons.description_outlined
                                                    : Icons.cloud_off_outlined,
                                                size: 32,
                                                color: AppColors.muted),
                                            const SizedBox(height: 16),
                                            Text(
                                                state.error == null
                                                    ? 'No hay proformas en este período.'
                                                    : 'No se pudo cargar la lista.',
                                                textAlign: TextAlign.center,
                                                style: Theme.of(context)
                                                    .textTheme
                                                    .titleMedium),
                                            const SizedBox(height: 8),
                                            Text(
                                                state.error == null
                                                    ? 'Crea una proforma con el formulario de arriba.'
                                                    : 'Usa Actualizar para reintentar.',
                                                textAlign: TextAlign.center,
                                                style: Theme.of(context)
                                                    .textTheme
                                                    .bodySmall),
                                            if (state.error != null) ...[
                                              const SizedBox(height: 16),
                                              OutlinedButton.icon(
                                                  onPressed: () => context
                                                      .read<ProformasCubit>()
                                                      .cargar(),
                                                  icon: const Icon(
                                                      Icons.refresh_rounded,
                                                      size: 18),
                                                  label:
                                                      const Text('Actualizar')),
                                            ],
                                          ]))
                                      : LayoutBuilder(builder: (context, size) {
                                          final wide = size.maxWidth >= 780;
                                          return Column(children: [
                                            if (wide) const _TableHeader(),
                                            for (var i = 0;
                                                i < state.items.length;
                                                i++) ...[
                                              if (i > 0) const Divider(),
                                              _ProformaRow(
                                                  item: state.items[i],
                                                  wide: wide),
                                            ],
                                          ]);
                                        })),
                        ]),
                  ));
            });
          },
        ),
      );
}

class _TableHeader extends StatelessWidget {
  const _TableHeader();
  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 14),
        decoration: const BoxDecoration(
            color: AppColors.soft,
            borderRadius: BorderRadius.vertical(top: Radius.circular(12))),
        child: const DefaultTextStyle(
            style: TextStyle(
                fontSize: 12,
                fontWeight: FontWeight.w600,
                color: AppColors.muted),
            child: Row(children: [
              SizedBox(width: 130, child: Text('Documento')),
              Expanded(child: Text('Cliente')),
              SizedBox(width: 110, child: Text('Fecha')),
              SizedBox(
                  width: 120, child: Text('Total', textAlign: TextAlign.right)),
              SizedBox(
                  width: 110,
                  child: Text('Estado', textAlign: TextAlign.center)),
              SizedBox(width: 24),
            ])),
      );
}

class _ProformaRow extends StatelessWidget {
  const _ProformaRow({required this.item, required this.wide});
  final Proforma item;
  final bool wide;

  @override
  Widget build(BuildContext context) {
    final date = item.fecha;
    final fecha = date == null
        ? '—'
        : '${date.day.toString().padLeft(2, '0')}/${date.month.toString().padLeft(2, '0')}/${date.year}';
    final cliente = item.cliente?.trim().isNotEmpty == true
        ? item.cliente!
        : 'Cliente pendiente';
    final estado =
        item.estatus?.trim().isNotEmpty == true ? item.estatus!.trim() : '—';
    final documento = Text('${item.tipo} ${item.numero}',
        style: const TextStyle(
            fontWeight: FontWeight.w600, color: AppColors.accent));
    final total = Text(amount(item.total),
        textAlign: TextAlign.right,
        style: numericStyle.copyWith(fontWeight: FontWeight.w600));
    final badge = StateBadge(label: 'Estado $estado', muted: estado != 'O');
    return Material(
        color: Colors.transparent,
        child: InkWell(
          borderRadius: BorderRadius.circular(8),
          onTap: () => context.go(
              '/proformas/${Uri.encodeComponent(item.tipo)}/${Uri.encodeComponent(item.numero)}'),
          child: Padding(
              padding: EdgeInsets.all(wide ? 24 : 20),
              child: wide
                  ? Row(children: [
                      SizedBox(width: 130, child: documento),
                      Expanded(
                          child: Padding(
                              padding: const EdgeInsets.only(right: 20),
                              child: Text(cliente))),
                      SizedBox(
                          width: 110,
                          child: Text(fecha,
                              style: const TextStyle(color: AppColors.muted))),
                      SizedBox(width: 120, child: total),
                      SizedBox(width: 110, child: Center(child: badge)),
                      const Icon(Icons.chevron_right_rounded,
                          size: 24, color: AppColors.muted),
                    ])
                  : Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                          Row(children: [
                            Expanded(child: documento),
                            badge,
                            const SizedBox(width: 8),
                            const Icon(Icons.chevron_right_rounded,
                                size: 20, color: AppColors.muted)
                          ]),
                          const SizedBox(height: 12),
                          Text(cliente),
                          const SizedBox(height: 12),
                          Row(children: [
                            Expanded(
                                child: Text(fecha,
                                    style:
                                        Theme.of(context).textTheme.bodySmall)),
                            total
                          ]),
                        ])),
        ));
  }
}
