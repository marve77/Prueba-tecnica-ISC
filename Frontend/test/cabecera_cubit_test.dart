import 'package:flutter_test/flutter_test.dart';
import 'package:proformas/data/proformas_repository.dart';
import 'package:proformas/features/proformas/cabecera_cubit.dart';

class CabeceraFake implements ProformasRepository {
  bool falla = false;
  String modo = 'modificar';
  int guardadas = 0;
  int liberadas = 0;
  @override
  Future<Map<String, dynamic>> abrir(String tipo, String numero) async =>
      {'modo': modo, 'cabecera': <String, dynamic>{}, 'lineas': []};
  @override
  Future<Map<String, dynamic>> cliente(String codigo) async =>
      {'codigo': codigo, 'diasCredito': 30};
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
