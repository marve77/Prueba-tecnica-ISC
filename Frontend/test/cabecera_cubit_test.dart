import 'package:flutter_test/flutter_test.dart';
import 'package:flutter/material.dart';
import 'package:proformas/core/dependencies.dart';
import 'package:proformas/data/proformas_repository.dart';
import 'package:proformas/features/proformas/cabecera_cubit.dart';
import 'package:proformas/features/proformas/cabecera_page.dart';

class CabeceraFake implements ProformasRepository {
  bool falla = false;
  String modo = 'modificar';
  String? advertencia;
  int guardadas = 0;
  int liberadas = 0;
  int selecciones = 0;
  String? condicionRecalculada;
  @override
  Future<Map<String, dynamic>> abrir(String tipo, String numero) async =>
      {'modo': modo, 'cabecera': <String, dynamic>{}, 'lineas': [], 'advertencia': advertencia};
  @override
  Future<Map<String, dynamic>> cliente(String codigo) async =>
      {'codigo': codigo, 'diasCredito': 30};
  @override
  Future<Map<String, dynamic>> seleccionarCliente(String tipo, String numero, String codigo) { selecciones++; return cliente(codigo); }
  @override
  Future<List<dynamic>> recalcularCondicion(String tipo, String numero, String condicion, bool clienteSeleccionado) async { condicionRecalculada = condicion; return [{'producto': 'PROD01', 'total': 117}]; }
  @override
  Future<bool> existeVendedor(int vendedor) async => vendedor == 1;
  @override
  Future<bool> existeBodega(String bodega) async => bodega == 'BOD01';
  @override
  Future<void> actualizar(
      String tipo, String numero, Map<String, dynamic> datos) async {
    if (falla) throw const ApiException('Documento de solo lectura');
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
  testWidgets('muestra aviso de período sin deshabilitar la edición', (tester) async {
    final repo = CabeceraFake()..advertencia = 'La proforma corresponde al período 11/2025.';
    dependencies.registerSingleton<ProformasRepository>(repo);
    addTearDown(() => dependencies.reset());
    await tester.pumpWidget(const MaterialApp(home: CabeceraPage(tipo: 'COT', numero: '1')));
    await tester.pumpAndSettle();
    expect(find.text('La proforma corresponde al período 11/2025.'), findsOneWidget);
    final cliente = tester.widget<TextField>(find.byWidgetPredicate(
      (widget) => widget is TextField && widget.decoration?.labelText == 'Código de cliente',
    ));
    expect(cliente.enabled, isTrue);
  });
  testWidgets('selecciona el cliente una sola vez al salir del campo', (tester) async {
    final repo = CabeceraFake();
    dependencies.registerSingleton<ProformasRepository>(repo);
    addTearDown(() => dependencies.reset());
    await tester.pumpWidget(const MaterialApp(home: CabeceraPage(tipo: 'COT', numero: '1')));
    await tester.pumpAndSettle();
    final campo = find.byWidgetPredicate((widget) => widget is TextField && widget.decoration?.labelText == 'Código de cliente');
    await tester.enterText(campo, 'CLIE');
    await tester.tap(find.text('Seleccionar cliente'));
    await tester.pumpAndSettle();
    expect(repo.selecciones, 1);
  });
  test('cambiar condición actualiza las líneas con la respuesta de la API', () async {
    final repo = CabeceraFake();
    final cubit = CabeceraCubit(repo, 'COT', '1');
    await cubit.abrir();
    expect(await cubit.cambiarCondicion('CRE', true), isTrue);
    expect(repo.condicionRecalculada, 'CRE');
    expect(cubit.state.data?['lineas'][0]['total'], 117);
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
