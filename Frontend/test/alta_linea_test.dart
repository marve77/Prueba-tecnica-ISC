import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:proformas/core/presentation.dart';
import 'package:proformas/data/proformas_repository.dart';
import 'package:proformas/features/proformas/alta_linea_cubit.dart';
import 'package:proformas/features/proformas/alta_linea_dialog.dart';
import 'package:proformas/features/proformas/cabecera_cubit.dart';

class AltaFake implements ProformasRepository {
  Map<String, dynamic>? solicitud;
  bool confirmar = false, parcial = false, falla = false;
  int altas = 0;
  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
  @override
  Future<Map<String, dynamic>> prepararLinea(
          String t, String n, Map<String, dynamic> datos) async =>
      {
        'producto': {
          'codigo': 'PROD01',
          'descripcion': 'Producto de prueba',
          'iva': 12,
          'medida': 'UND'
        },
        'medidas': [
          {'codigo': 'UND', 'descripcion': 'Unidad', 'equivalencia': 1}
        ],
        'item': 2,
        'permisos': {
          'precio': false,
          'descripcion': true,
          'descuento': true,
          'iva': true
        },
      };
  @override
  Future<Map<String, dynamic>> precioAlta(
      String t, String n, Map<String, dynamic> datos) async {
    solicitud = datos;
    return {'precio': 100, 'tipoPrecio': 'P', 'lista': ''};
  }

  @override
  Future<Map<String, dynamic>> agregarLinea(
      String t, String n, Map<String, dynamic> datos) async {
    altas++;
    solicitud = datos;
    if (falla)
      throw const ApiException('La proforma se encuentra llena.',
          statusCode: 400);
    if (parcial)
      throw const ApiException('Línea guardada; recálculo pendiente',
          lineaGuardada: true);
    if (confirmar && datos['confirmarBajoCosto'] != true)
      throw const ApiException('Precio menor al costo',
          confirmacionCosto: true);
    return {
      'insertada': true,
      'item': 2,
      'lineas': [
        {'producto': 'PROD01', 'total': 117}
      ],
      'totales': {'total': 117},
      'descuentoDocumento': 0,
      'advertencias': []
    };
  }
}

void main() {
  test('envía contexto e ítem preparados sin calcular importes en Flutter',
      () async {
    final repo = AltaFake();
    final contexto = {
      'fecha': '2027-01-01',
      'bodega': 'OTRA',
      'tipoCambio': 2,
      'clienteSeleccionado': true
    };
    final cubit = AltaLineaCubit(repo, 'COT', '3', contexto);
    await cubit.preparar('PROD01');
    await cubit.consultarPrecio('PROD01', 'UND', 2);
    expect(repo.solicitud!['contexto'], contexto);
    await cubit.agregar({'producto': 'PROD01', 'medida': 'UND', 'cantidad': 2});
    expect(repo.solicitud!['item'], 2);
    expect(repo.solicitud!.containsKey('total'), isFalse);
    expect(cubit.state.resultado!['totales']['total'], 117);
    await cubit.close();
  });
  test('conserva borrador tras error de negocio y permite corregir', () async {
    final repo = AltaFake()..falla = true;
    final cubit = AltaLineaCubit(repo, 'COT', '3', {});
    await cubit.preparar('PROD01');
    await cubit.agregar({'cantidad': 1});
    expect(cubit.state.preparacion, isNotNull);
    expect(cubit.state.error, contains('llena'));
    repo.falla = false;
    await cubit.agregar({'cantidad': 2});
    expect(cubit.state.resultado, isNotNull);
    await cubit.close();
  });
  test('no reintenta automáticamente una confirmación ni un alta parcial',
      () async {
    final repo = AltaFake()..confirmar = true;
    final cubit = AltaLineaCubit(repo, 'COT', '3', {});
    await cubit.preparar('PROD01');
    await cubit.agregar({'cantidad': 1});
    expect(repo.altas, 1);
    expect(cubit.state.confirmarCosto, isTrue);
    await cubit.agregar({'cantidad': 1, 'confirmarBajoCosto': true});
    expect(cubit.state.resultado, isNotNull);
    repo.parcial = true;
    await cubit.agregar({'cantidad': 1});
    expect(cubit.state.guardadaConError, isTrue);
    final llamadas = repo.altas;
    await cubit.agregar({'cantidad': 1});
    expect(repo.altas, llamadas);
    await cubit.close();
  });
  test('cambiar código borra medida y precio anteriores', () async {
    final cubit = AltaLineaCubit(AltaFake(), 'COT', '3', {});
    await cubit.preparar('PROD01');
    await cubit.consultarPrecio('PROD01', 'UND', 1);
    cubit.cambiarProducto();
    expect(cubit.state.preparacion, isNull);
    expect(cubit.state.precio, isNull);
    await cubit.close();
  });
  test('cabecera muestra la respuesta de alta y los avisos de recálculo',
      () async {
    final cubit = CabeceraCubit(AltaFake(), 'COT', '3');
    cubit.aplicarAlta({
      'insertada': true,
      'lineas': [],
      'totales': {'total': 117},
      'descuentoDocumento': 10,
      'advertencias': ['Descuento automático revertido.']
    });
    expect(cubit.state.data!['totales']['total'], 117);
    expect(cubit.state.notice, contains('revertido'));
    await cubit.close();
  });
  for (final width in [320.0, 800.0]) {
    testWidgets('alta responsive y precio sin permiso no editable: $width',
        (tester) async {
      tester.view.physicalSize = Size(width, 1000);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.resetPhysicalSize);
      addTearDown(tester.view.resetDevicePixelRatio);
      final cubit = AltaLineaCubit(AltaFake(), 'COT', '3', {});
      addTearDown(cubit.close);
      await tester.pumpWidget(MaterialApp(
          theme: proformasTheme(),
          home: Scaffold(
              body: BlocProvider.value(
                  value: cubit, child: const AltaLineaDialog()))));
      final producto = find.byWidgetPredicate((w) =>
          w is TextField && w.decoration?.labelText == 'Código de producto');
      await tester.enterText(producto, 'PROD01');
      await tester.pump();
      await tester.tap(find.text('Seleccionar producto'));
      await tester.pumpAndSettle();
      final precio = tester.widget<TextField>(find.byWidgetPredicate(
          (w) => w is TextField && w.decoration?.labelText == 'Precio base'));
      expect(precio.enabled, isFalse);
      expect(precio.controller!.text, '100');
      expect(tester.takeException(), isNull);
    });
  }
}
