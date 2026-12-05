import 'package:flutter_test/flutter_test.dart';
import 'package:proformas/data/proformas_repository.dart';
import 'package:proformas/features/proformas/proformas_cubit.dart';

class FakeRepository implements ProformasRepository {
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
  @override
  Future<Map<String, dynamic>> seleccionarCliente(
          String tipo, String numero, String codigo) =>
      throw UnimplementedError();
  @override
  Future<List<dynamic>> recalcularCondicion(String tipo, String numero,
          String condicion, bool clienteSeleccionado) =>
      throw UnimplementedError();
  @override
  Future<bool> existeVendedor(int vendedor) => throw UnimplementedError();
  @override
  Future<String?> nombreVendedor(int vendedor) => throw UnimplementedError();
  @override
  Future<bool> existeBodega(String bodega) => throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> abrir(String tipo, String numero) =>
      throw UnimplementedError();
  @override
  Future<Map<String, dynamic>> cliente(String codigo) =>
      throw UnimplementedError();
  @override
  Future<void> actualizar(
          String tipo, String numero, Map<String, dynamic> datos) =>
      throw UnimplementedError();
  bool fallaLista = false;
  bool fallaLiberacion = false;
  int creadas = 0;
  int liberaciones = 0;
  @override
  Future<List<Proforma>> listar() async {
    if (fallaLista) throw const ApiException('Error al listar');
    return const [Proforma(tipo: 'COT', numero: '1')];
  }

  @override
  Future<List<TipoProforma>> tipos() async => const [
        TipoProforma(
            codigo: 'COT',
            descripcion: 'Proforma',
            correlativo: 2,
            primero: true)
      ];
  @override
  Future<void> crear(String tipo, String numero) async {
    creadas++;
  }

  @override
  Future<void> liberar(String tipo, String numero) async {
    liberaciones++;
    if (fallaLiberacion) throw const ApiException('Error de liberación');
  }
}

void main() {
  test('carga proformas y tipos del repositorio', () async {
    final cubit = ProformasCubit(FakeRepository());
    await cubit.cargar();
    expect(cubit.state.items.single.numero, '1');
    expect(cubit.state.tipos.single.codigo, 'COT');
    expect(cubit.state.loading, false);
    await cubit.close();
  });

  test('muestra el error del repositorio', () async {
    final repo = FakeRepository()..fallaLista = true;
    final cubit = ProformasCubit(repo);
    await cubit.cargar();
    expect(cubit.state.error, 'Error al listar');
    await cubit.close();
  });

  test('si falla la liberación permite reintentar sin crear otra proforma',
      () async {
    final repo = FakeRepository()..fallaLiberacion = true;
    final cubit = ProformasCubit(repo);
    await cubit.crear('COT', '2');
    expect(cubit.state.pendienteNumero, '2');
    expect(cubit.state.error, contains('fue creada'));
    repo.fallaLiberacion = false;
    await cubit.liberar();
    expect(repo.creadas, 1);
    expect(repo.liberaciones, 2);
    expect(cubit.state.pendienteNumero, isNull);
    await cubit.close();
  });

  test('si falla la recarga después de liberar no vuelve a liberar', () async {
    final repo = FakeRepository()..fallaLista = true;
    final cubit = ProformasCubit(repo);
    await cubit.crear('COT', '2');
    expect(cubit.state.pendienteNumero, isNull);
    expect(cubit.state.error, contains('creada y liberada'));
    expect(repo.liberaciones, 1);
    await cubit.close();
  });
}
