import 'package:flutter_bloc/flutter_bloc.dart';
import '../../data/proformas_repository.dart';

class AltaLineaState {
  const AltaLineaState(
      {this.busy = false,
      this.preparacion,
      this.precio,
      this.resultado,
      this.error,
      this.confirmarCosto = false,
      this.guardadaConError = false});
  final bool busy;
  final Map<String, dynamic>? preparacion;
  final Map<String, dynamic>? precio;
  final Map<String, dynamic>? resultado;
  final String? error;
  final bool confirmarCosto;
  final bool guardadaConError;
}

class AltaLineaCubit extends Cubit<AltaLineaState> {
  AltaLineaCubit(this.repo, this.tipo, this.numero, this.contexto)
      : super(const AltaLineaState());
  final ProformasRepository repo;
  final String tipo;
  final String numero;
  final Map<String, dynamic> contexto;
  int _consulta = 0;
  String mensaje(Object e) =>
      e is ApiException ? e.message : 'No se pudo completar la solicitud.';

  void cambiarProducto() {
    if (state.busy || state.guardadaConError) return;
    _consulta++;
    emit(const AltaLineaState());
  }

  Future<bool> preparar(String producto) async {
    if (state.busy || state.guardadaConError) return false;
    final consulta = ++_consulta;
    emit(const AltaLineaState(busy: true));
    try {
      final datos = await repo.prepararLinea(
          tipo, numero, {'producto': producto, 'contexto': contexto});
      if (!isClosed && consulta == _consulta) {
        emit(AltaLineaState(preparacion: datos));
      }
      return true;
    } catch (e) {
      if (!isClosed && consulta == _consulta) {
        emit(AltaLineaState(error: mensaje(e)));
      }
      return false;
    }
  }

  Future<void> consultarPrecio(
      String producto, String medida, double cantidad) async {
    if (state.busy || state.preparacion == null) return;
    final prep = state.preparacion;
    emit(AltaLineaState(busy: true, preparacion: prep));
    try {
      final precio = await repo.precioAlta(tipo, numero, {
        'producto': producto,
        'medida': medida,
        'cantidad': cantidad,
        'contexto': contexto
      });
      if (!isClosed) emit(AltaLineaState(preparacion: prep, precio: precio));
    } catch (e) {
      if (!isClosed) emit(AltaLineaState(preparacion: prep, error: mensaje(e)));
    }
  }

  Future<void> agregar(Map<String, dynamic> datos) async {
    if (state.busy || state.guardadaConError || state.preparacion == null) {
      return;
    }
    final prep = state.preparacion;
    final precio = state.precio;
    emit(AltaLineaState(busy: true, preparacion: prep, precio: precio));
    try {
      final resultado = await repo.agregarLinea(tipo, numero,
          {...datos, 'contexto': contexto, 'item': prep!['item']});
      if (!isClosed) {
        emit(AltaLineaState(
            preparacion: prep, precio: precio, resultado: resultado));
      }
    } catch (e) {
      if (!isClosed) {
        emit(AltaLineaState(
            preparacion: prep,
            precio: precio,
            error: mensaje(e),
            confirmarCosto: e is ApiException && e.confirmacionCosto,
            guardadaConError: e is ApiException && e.lineaGuardada));
      }
    }
  }
}
