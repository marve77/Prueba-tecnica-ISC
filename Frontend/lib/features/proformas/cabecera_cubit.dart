import 'package:flutter_bloc/flutter_bloc.dart';
import '../../data/proformas_repository.dart';

class CabeceraState {
  const CabeceraState(
      {this.loading = false,
      this.busy = false,
      this.data,
      this.error,
      this.notice});
  final bool loading;
  final bool busy;
  final Map<String, dynamic>? data;
  final String? error;
  final String? notice;
  CabeceraState copy(
          {bool? loading,
          bool? busy,
          Map<String, dynamic>? data,
          String? error,
          String? notice}) =>
      CabeceraState(
          loading: loading ?? this.loading,
          busy: busy ?? this.busy,
          data: data ?? this.data,
          error: error,
          notice: notice);
}

class CabeceraCubit extends Cubit<CabeceraState> {
  CabeceraCubit(this.repo, this.tipo, this.numero)
      : super(const CabeceraState());
  final ProformasRepository repo;
  final String tipo;
  final String numero;
  String mensaje(Object e) =>
      e is ApiException ? e.message : 'No se pudo completar la solicitud.';

  Future<void> abrir() async {
    emit(state.copy(loading: true));
    try {
      emit(state.copy(loading: false, data: await repo.abrir(tipo, numero)));
    } catch (e) {
      emit(state.copy(loading: false, error: mensaje(e)));
    }
  }

  Future<Map<String, dynamic>?> buscarCliente(String codigo) async {
    emit(state.copy(busy: true));
    try {
      final cliente = await repo.cliente(codigo);
      emit(state.copy(busy: false));
      return cliente;
    } catch (e) {
      emit(state.copy(busy: false, error: mensaje(e)));
      return null;
    }
  }

  Future<void> guardar(Map<String, dynamic> datos) async {
    emit(state.copy(busy: true));
    try {
      await repo.actualizar(tipo, numero, datos);
      emit(state.copy(busy: false, notice: 'Cabecera actualizada.'));
    } catch (e) {
      emit(state.copy(busy: false, error: mensaje(e)));
    }
  }

  Future<bool> salir() async {
    if (state.data?['modo'] != 'modificar') return true;
    emit(state.copy(busy: true));
    try {
      await repo.liberar(tipo, numero);
      emit(state.copy(busy: false));
      return true;
    } catch (e) {
      emit(state.copy(
          busy: false,
          error: 'No se pudo liberar el documento: ${mensaje(e)}'));
      return false;
    }
  }
}
