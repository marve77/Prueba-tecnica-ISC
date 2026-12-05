import 'dart:async';
import 'package:flutter_test/flutter_test.dart';
import 'package:proformas/data/proformas_repository.dart';
import 'package:proformas/features/proformas/modificacion_linea_cubit.dart';

class ModificacionFake implements ProformasRepository {
  Map<String, dynamic>? solicitud;
  int escrituras = 0;
  Object? errorCalculo, errorGuardado;
  Completer<Map<String, dynamic>>? pendiente;
  final vista = <String, dynamic>{
    'linea': {'item': 1, 'producto': 'PROD01', 'cantidad': 1, 'total': 117},
    'permisos': {'precio': false, 'descuento': false}
  };
  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
  @override
  Future<Map<String, dynamic>> prepararModificacion(
      String t, String n, int i, Map<String, dynamic> datos) async {
    solicitud = datos;
    return vista;
  }

  @override
  Future<Map<String, dynamic>> calcularModificacion(
      String t, String n, int i, Map<String, dynamic> datos) async {
    solicitud = datos;
    if (errorCalculo != null) throw errorCalculo!;
    return {
      ...vista,
      'linea': {'cantidad': 2, 'total': 234}
    };
  }

  @override
  Future<Map<String, dynamic>> modificarLinea(
      String t, String n, int i, Map<String, dynamic> datos) async {
    escrituras++;
    solicitud = datos;
    if (pendiente != null) return pendiente!.future;
    if (errorGuardado != null) throw errorGuardado!;
    return {
      'actualizada': true,
      'lineas': [],
      'totales': {'total': 234},
      'advertencias': []
    };
  }
}

void main() {
  const cambios = [
    {'campo': 2, 'valor': 2},
    {'campo': 19, 'valor': 12}
  ];
  test('carga permisos y envía cambios en orden/contexto sin calcular importes',
      () async {
    final repo = ModificacionFake();
    final cubit =
        ModificacionLineaCubit(repo, 'COT', '3', 1, {'cliente': 'CLIE-IMP1'});
    await cubit.preparar();
    expect(cubit.state.vista!['permisos']['precio'], isFalse);
    await cubit.calcular({'cambios': cambios});
    expect(repo.escrituras, 0);
    expect(repo.solicitud!['cambios'], cambios);
    expect(repo.solicitud!['contexto'], {'cliente': 'CLIE-IMP1'});
    expect(repo.solicitud!.containsKey('total'), isFalse);
    expect(cubit.state.vista!['linea']['total'], 234);
    await cubit.guardar({'cambios': cambios});
    expect(repo.escrituras, 1);
    expect(cubit.state.resultado!['totales']['total'], 234);
    await cubit.close();
  });

  test('error de cálculo conserva vista y permite corregir sin escribir',
      () async {
    final repo = ModificacionFake()
      ..errorCalculo = const ApiException('Cantidad inválida', statusCode: 400);
    final cubit = ModificacionLineaCubit(repo, 'COT', '3', 1, {});
    await cubit.preparar();
    await cubit.calcular({'cambios': cambios});
    expect(cubit.state.error, 'Cantidad inválida');
    expect(cubit.state.vista, repo.vista);
    expect(repo.escrituras, 0);
    repo.errorCalculo = null;
    expect(await cubit.calcular({'cambios': cambios}), isTrue);
    await cubit.close();
  });

  test(
      'confirmación de costo requiere decisión explícita, sin reintento automático',
      () async {
    final repo = ModificacionFake()
      ..errorGuardado = const ApiException('Bajo costo',
          confirmacionCosto: true, statusCode: 400);
    final cubit = ModificacionLineaCubit(repo, 'COT', '3', 1, {});
    await cubit.preparar();
    await cubit.guardar({'cambios': cambios});
    expect(cubit.state.confirmarCosto, isTrue);
    expect(cubit.state.actualizarDetalle, isFalse);
    expect(repo.escrituras, 1);
    repo.errorGuardado = null;
    await cubit.guardar({'cambios': cambios, 'confirmarBajoCosto': true});
    expect(repo.escrituras, 2);
    expect(repo.solicitud!['confirmarBajoCosto'], isTrue);
    await cubit.close();
  });

  for (final error in [
    const ApiException('Guardado parcial',
        lineaGuardada: true, statusCode: 500),
    const ApiException('Conexión perdida'),
  ]) {
    test('resultado parcial o incierto bloquea reenviar: ${error.message}',
        () async {
      final repo = ModificacionFake()..errorGuardado = error;
      final cubit = ModificacionLineaCubit(repo, 'COT', '3', 1, {});
      await cubit.preparar();
      await cubit.guardar({'cambios': cambios});
      expect(cubit.state.actualizarDetalle, isTrue);
      expect(cubit.state.error, contains('Actualiza el detalle'));
      await cubit.guardar({'cambios': cambios});
      expect(repo.escrituras, 1);
      expect(await cubit.calcular({'cambios': cambios}), isFalse);
      await cubit.close();
    });
  }

  test('guardar en curso impide doble envío', () async {
    final repo = ModificacionFake()
      ..pendiente = Completer<Map<String, dynamic>>();
    final cubit = ModificacionLineaCubit(repo, 'COT', '3', 1, {});
    await cubit.preparar();
    final guardado = cubit.guardar({'cambios': cambios});
    expect(cubit.state.busy, isTrue);
    await cubit.guardar({'cambios': cambios});
    expect(repo.escrituras, 1);
    repo.pendiente!.complete({'actualizada': true});
    await guardado;
    expect(cubit.state.busy, isFalse);
    await cubit.close();
  });
}
