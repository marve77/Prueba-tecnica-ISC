import 'package:flutter_bloc/flutter_bloc.dart';
import '../../data/proformas_repository.dart';

class ProformasState {
  const ProformasState(
      {this.loading = false,
      this.creating = false,
      this.items = const [],
      this.tipos = const [],
      this.error,
      this.notice,
      this.pendienteTipo,
      this.pendienteNumero});
  final bool loading;
  final bool creating;
  final List<Proforma> items;
  final List<TipoProforma> tipos;
  final String? error;
  final String? notice;
  final String? pendienteTipo;
  final String? pendienteNumero;

  ProformasState copyWith(
          {bool? loading,
          bool? creating,
          List<Proforma>? items,
          List<TipoProforma>? tipos,
          String? error,
          String? notice,
          String? pendienteTipo,
          String? pendienteNumero,
          bool clearPending = false}) =>
      ProformasState(
        loading: loading ?? this.loading,
        creating: creating ?? this.creating,
        items: items ?? this.items,
        tipos: tipos ?? this.tipos,
        error: error,
        notice: notice,
        pendienteTipo:
            clearPending ? null : pendienteTipo ?? this.pendienteTipo,
        pendienteNumero:
            clearPending ? null : pendienteNumero ?? this.pendienteNumero,
      );
}

class ProformasCubit extends Cubit<ProformasState> {
  ProformasCubit(this.repository) : super(const ProformasState());
  final ProformasRepository repository;

  String _message(Object error) => error is ApiException
      ? error.message
      : 'Ocurrió un error al procesar los datos.';

  Future<void> cargar() async {
    emit(state.copyWith(loading: true));
    try {
      final results =
          await Future.wait([repository.listar(), repository.tipos()]);
      emit(state.copyWith(
          loading: false,
          items: results[0] as List<Proforma>,
          tipos: results[1] as List<TipoProforma>));
    } catch (error) {
      emit(state.copyWith(loading: false, error: _message(error)));
    }
  }

  Future<void> crear(String tipo, String numero) async {
    emit(state.copyWith(creating: true));
    try {
      await repository.crear(tipo, numero);
    } catch (error) {
      emit(state.copyWith(
          creating: false,
          error:
              '${_message(error)} Si la conexión se interrumpió, actualiza la lista antes de volver a intentar.'));
      return;
    }
    emit(state.copyWith(pendienteTipo: tipo, pendienteNumero: numero));
    await liberar();
  }

  Future<void> liberar() async {
    final tipo = state.pendienteTipo;
    final numero = state.pendienteNumero;
    if (tipo == null || numero == null) return;
    emit(state.copyWith(creating: true));
    try {
      await repository.liberar(tipo, numero);
    } catch (error) {
      emit(state.copyWith(
          creating: false,
          error:
              'La proforma $tipo $numero fue creada, pero no se pudo liberar: ${_message(error)}'));
      return;
    }
    emit(state.copyWith(creating: false, clearPending: true));
    try {
      final results =
          await Future.wait([repository.listar(), repository.tipos()]);
      emit(state.copyWith(
          items: results[0] as List<Proforma>,
          tipos: results[1] as List<TipoProforma>,
          notice:
              'Proforma $tipo $numero creada. Selecciónala en la lista para editar su cabecera.'));
    } catch (error) {
      emit(state.copyWith(
          error:
              'La proforma $tipo $numero fue creada y liberada, pero no se pudo actualizar la lista: ${_message(error)}'));
    }
  }
}
