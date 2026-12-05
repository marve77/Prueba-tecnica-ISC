import 'package:flutter_bloc/flutter_bloc.dart';
import '../../data/proformas_repository.dart';

class ModificacionLineaState {
  const ModificacionLineaState(
      {this.busy = false,
      this.vista,
      this.resultado,
      this.error,
      this.confirmarCosto = false,
      this.actualizarDetalle = false});
  final bool busy;
  final Map<String, dynamic>? vista;
  final Map<String, dynamic>? resultado;
  final String? error;
  final bool confirmarCosto;
  final bool actualizarDetalle;
}

class ModificacionLineaCubit extends Cubit<ModificacionLineaState> {
  ModificacionLineaCubit(
      this.repo, this.tipo, this.numero, this.item, this.contexto)
      : super(const ModificacionLineaState());
  final ProformasRepository repo;
  final String tipo;
  final String numero;
  final int item;
  final Map<String, dynamic> contexto;

  String mensaje(Object e) =>
      e is ApiException ? e.message : 'No se pudo completar la solicitud.';

  Future<void> preparar() async {
    if (state.busy) return;
    emit(const ModificacionLineaState(busy: true));
    try {
      final vista = await repo
          .prepararModificacion(tipo, numero, item, {'contexto': contexto});
      if (!isClosed) emit(ModificacionLineaState(vista: vista));
    } catch (e) {
      if (!isClosed) emit(ModificacionLineaState(error: mensaje(e)));
    }
  }

  Future<bool> calcular(Map<String, dynamic> datos) async {
    if (state.busy || state.actualizarDetalle || state.vista == null) {
      return false;
    }
    final previa = state.vista;
    emit(ModificacionLineaState(busy: true, vista: previa));
    try {
      final vista = await repo.calcularModificacion(
          tipo, numero, item, {...datos, 'contexto': contexto});
      if (!isClosed) emit(ModificacionLineaState(vista: vista));
      return true;
    } catch (e) {
      if (!isClosed) {
        emit(ModificacionLineaState(vista: previa, error: mensaje(e)));
      }
      return false;
    }
  }

  Future<void> guardar(Map<String, dynamic> datos) async {
    if (state.busy || state.actualizarDetalle || state.vista == null) return;
    final vista = state.vista;
    emit(ModificacionLineaState(busy: true, vista: vista));
    try {
      final resultado = await repo
          .modificarLinea(tipo, numero, item, {...datos, 'contexto': contexto});
      if (!isClosed) {
        emit(ModificacionLineaState(vista: vista, resultado: resultado));
      }
    } catch (e) {
      // Ante pérdida de respuesta no sabemos si el servidor alcanzó el UPDATE.
      // Nunca reintentar automáticamente una secuencia parcialmente confirmada.
      final incierto = e is! ApiException ||
          e.lineaGuardada ||
          e.statusCode == null ||
          e.statusCode! >= 500;
      if (!isClosed) {
        emit(ModificacionLineaState(
            vista: vista,
            error: incierto
                ? '${mensaje(e)} Actualiza el detalle para comprobar qué quedó guardado.'
                : mensaje(e),
            confirmarCosto: e is ApiException && e.confirmacionCosto,
            actualizarDetalle: incierto));
      }
    }
  }
}
