import 'package:flutter_test/flutter_test.dart';
import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:proformas/core/dependencies.dart';
import 'package:proformas/data/proformas_repository.dart';
import 'package:proformas/features/proformas/cabecera_cubit.dart';
import 'package:proformas/features/proformas/cabecera_page.dart';

class CabeceraFake implements ProformasRepository {
  @override
  Future<Map<String, dynamic>> estadoLineas(String tipo, String numero) async =>
      {
        'lineas': [],
        'totales': {'total': 0},
        'descuentoDocumento': 0
      };
  @override
  Future<Map<String, dynamic>> prepararModificacion(
          String tipo, String numero, int item, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> calcularModificacion(
          String tipo, String numero, int item, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> modificarLinea(
          String tipo, String numero, int item, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> prepararLinea(
          String tipo, String numero, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> precioAlta(
          String tipo, String numero, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> agregarLinea(
          String tipo, String numero, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  bool falla = false;
  bool pideConfirmacion = false;
  bool fallaCondicion = false;
  Map<String, dynamic> cabecera = {};
  Map<String, dynamic>? ultimaCabecera;
  String modo = 'modificar';
  String? advertencia;
  int guardadas = 0;
  int liberadas = 0;
  int selecciones = 0;
  String? condicionRecalculada;
  @override
  Future<Map<String, dynamic>> abrir(String tipo, String numero) async => {
        'modo': modo,
        'cabecera': cabecera,
        'lineas': [],
        'advertencia': advertencia
      };
  @override
  Future<Map<String, dynamic>> cliente(String codigo) async =>
      {'codigo': codigo, 'diasCredito': 30};
  @override
  Future<Map<String, dynamic>> seleccionarCliente(
      String tipo, String numero, String codigo) {
    selecciones++;
    if (codigo == 'NOEX')
      throw const ApiException('El cliente no existe.', statusCode: 404);
    if (codigo == 'ERROR') throw const ApiException('No se pudo conectar');
    return cliente(codigo);
  }

  @override
  Future<List<dynamic>> recalcularCondicion(String tipo, String numero,
      String condicion, bool clienteSeleccionado) async {
    if (fallaCondicion)
      throw const ApiException('No se pudo cambiar condición');
    condicionRecalculada = condicion;
    return [
      {'producto': 'PROD01', 'total': 117}
    ];
  }

  @override
  Future<bool> existeVendedor(int vendedor) async => vendedor == 1;
  @override
  Future<String?> nombreVendedor(int vendedor) async =>
      vendedor == 1 ? 'Vendedor de prueba' : null;
  @override
  Future<bool> existeBodega(String bodega) async => bodega == 'BOD01';
  @override
  Future<void> actualizar(
      String tipo, String numero, Map<String, dynamic> datos) async {
    ultimaCabecera = Map<String, dynamic>.from(datos);
    if (falla) throw const ApiException('Documento de solo lectura');
    if (pideConfirmacion && datos['confirmarFechaFueraPeriodo'] != true) {
      throw const ApiException('Confirma la fecha', confirmacionFecha: true);
    }
    guardadas++;
  }

  @override
  Future<void> liberar(String tipo, String numero) async {
    liberadas++;
  }

  @override
  Future<List<Proforma>> listar() => throw UnimplementedError();
  @override
  Future<List<TipoProforma>> tipos() => throw UnimplementedError();
  @override
  Future<void> crear(String tipo, String numero) => throw UnimplementedError();
}

void main() {
  test('distingue cliente inexistente de fallo de conexión', () async {
    final cubit = CabeceraCubit(CabeceraFake(), 'COT', '1');
    expect(await cubit.buscarCliente('NOEX'), isNull);
    expect(cubit.clienteNoEncontrado, isTrue);
    expect(await cubit.buscarCliente('ERROR'), isNull);
    expect(cubit.clienteNoEncontrado, isFalse);
    await cubit.close();
  });
  test('muestra el nombre de vendedor y el mensaje para inexistente', () async {
    final cubit = CabeceraCubit(CabeceraFake(), 'COT', '1');
    await cubit.revisarVendedor('1');
    expect(cubit.state.notice, 'Vendedor de prueba');
    await cubit.revisarVendedor('999');
    expect(cubit.state.notice, 'Vendedor no definido.');
    await cubit.close();
  });
  for (final falla in [false, true]) {
    testWidgets('al salir guarda antes de liberar; error=$falla',
        (tester) async {
      final repo = CabeceraFake()
        ..falla = falla
        ..cabecera = {
          'cliente': 'CLIE',
          'vendedor': 1,
          'bodega': 'BOD01',
          'fecha': '2026-12-04',
          'tipoCambio': 7.8,
          'condicion': 'CON'
        };
      dependencies.registerSingleton<ProformasRepository>(repo);
      addTearDown(() => dependencies.reset());
      final router = GoRouter(initialLocation: '/editar', routes: [
        GoRoute(path: '/', builder: (_, __) => const Text('Listado')),
        GoRoute(
            path: '/editar',
            builder: (_, __) => const CabeceraPage(tipo: 'COT', numero: '1')),
      ]);
      addTearDown(router.dispose);
      await tester.pumpWidget(MaterialApp.router(routerConfig: router));
      await tester.pumpAndSettle();
      await tester.tap(find.byTooltip('Guardar y salir'));
      await tester.pumpAndSettle();
      expect(repo.guardadas, falla ? 0 : 1);
      expect(repo.liberadas, falla ? 0 : 1);
      expect(find.text('Listado'), falla ? findsNothing : findsOneWidget);
    });
  }
  testWidgets('muestra aviso de período sin deshabilitar la edición',
      (tester) async {
    final repo = CabeceraFake()
      ..advertencia = 'La proforma corresponde al período 11/2025.';
    dependencies.registerSingleton<ProformasRepository>(repo);
    addTearDown(() => dependencies.reset());
    await tester.pumpWidget(
        const MaterialApp(home: CabeceraPage(tipo: 'COT', numero: '1')));
    await tester.pumpAndSettle();
    expect(find.text('La proforma corresponde al período 11/2025.'),
        findsOneWidget);
    final cliente = tester.widget<TextField>(find.byWidgetPredicate(
      (widget) =>
          widget is TextField &&
          widget.decoration?.labelText == 'Código de cliente',
    ));
    expect(cliente.enabled, isTrue);
  });
  testWidgets('selecciona el cliente una sola vez al salir del campo',
      (tester) async {
    final repo = CabeceraFake();
    dependencies.registerSingleton<ProformasRepository>(repo);
    addTearDown(() => dependencies.reset());
    await tester.pumpWidget(
        const MaterialApp(home: CabeceraPage(tipo: 'COT', numero: '1')));
    await tester.pumpAndSettle();
    final campo = find.byWidgetPredicate((widget) =>
        widget is TextField &&
        widget.decoration?.labelText == 'Código de cliente');
    await tester.enterText(campo, 'CLIE');
    await tester.tap(find.text('Seleccionar cliente'));
    await tester.pumpAndSettle();
    expect(repo.selecciones, 1);
  });
  test('cambiar condición actualiza las líneas con la respuesta de la API',
      () async {
    final repo = CabeceraFake();
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    expect(await cubit.cambiarCondicion('CRE', true), isTrue);
    expect(repo.condicionRecalculada, 'CRE');
    expect(cubit.state.data?['lineas'][0]['total'], 117);
    await cubit.close();
  });
  test('solicita confirmar fecha y guarda cuando se confirma', () async {
    final repo = CabeceraFake()..pideConfirmacion = true;
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    expect(await cubit.guardar({'fecha': '2026-11-04'}), isTrue);
    expect(repo.guardadas, 0);
    expect(
        await cubit.guardar(
            {'fecha': '2026-11-04', 'confirmarFechaFueraPeriodo': true}),
        isFalse);
    expect(repo.guardadas, 1);
    await cubit.close();
  });
  test('recuerda crédito a contado y de vuelta a crédito hasta guardar',
      () async {
    final repo = CabeceraFake();
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    await cubit.cambiarCondicion('CON', false);
    await cubit.cambiarCondicion('CRE', false);
    repo.pideConfirmacion = true;
    expect(await cubit.guardar({'condicion': 'CRE'}), isTrue);
    expect(repo.ultimaCabecera?['condicionSeleccionada'], isTrue);
    await cubit
        .guardar({'condicion': 'CRE', 'confirmarFechaFueraPeriodo': true});
    expect(repo.ultimaCabecera?['condicionSeleccionada'], isTrue);
    repo.pideConfirmacion = false;
    await cubit.guardar({'condicion': 'CRE'});
    expect(repo.ultimaCabecera?['condicionSeleccionada'], isFalse);
    await cubit.close();
  });
  test('un cambio de condición fallido no marca selección', () async {
    final repo = CabeceraFake()..fallaCondicion = true;
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    expect(await cubit.cambiarCondicion('CON', false), isFalse);
    await cubit.guardar({'condicion': 'CRE'});
    expect(repo.ultimaCabecera?['condicionSeleccionada'], isFalse);
    await cubit.close();
  });
  test('abre, guarda y libera un documento editable', () async {
    final repo = CabeceraFake();
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    expect(cubit.state.data?['modo'], 'modificar');
    await cubit.guardar({'cliente': 'CLIE-CRED'});
    expect(cubit.state.notice, 'Cabecera actualizada.');
    expect(await cubit.salir(), true);
    expect(repo.guardadas, 1);
    expect(repo.liberadas, 1);
    await cubit.close();
  });
  test('un documento de consulta no libera el bloqueo ajeno', () async {
    final repo = CabeceraFake()..modo = 'navegar';
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    expect(await cubit.salir(), true);
    expect(repo.liberadas, 0);
    await cubit.close();
  });
  test('muestra el conflicto recibido al guardar', () async {
    final repo = CabeceraFake()..falla = true;
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    await cubit.guardar({});
    expect(cubit.state.error, 'Documento de solo lectura');
    await cubit.close();
  });
}
