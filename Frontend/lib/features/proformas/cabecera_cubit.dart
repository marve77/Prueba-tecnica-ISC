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
  bool _condicionSeleccionada = false;
  bool clienteNoEncontrado = false;
  String mensaje(Object e) =>
      e is ApiException ? e.message : 'No se pudo completar la solicitud.';

  Future<void> abrir() async {
    emit(state.copy(loading: true));
    try {
      final datos = await repo.abrir(tipo, numero);
      emit(state.copy(loading: false, data: datos));
      await actualizarLineas();
    } catch (e) {
      emit(state.copy(loading: false, error: mensaje(e)));
    }
  }

  Future<void> actualizarLineas() async {
    try {
      final datos = await repo.estadoLineas(tipo, numero);
      emit(state.copy(data: {
        ...?state.data,
        'lineas': datos['lineas'],
        'totales': datos['totales'],
        'descuentoDocumento': datos['descuentoDocumento']
      }));
    } catch (e) {
      emit(
          state.copy(error: 'No se pudo actualizar el detalle: ${mensaje(e)}'));
    }
  }

  void aplicarAlta(Map<String, dynamic> resultado) {
    final avisos =
        (resultado['advertencias'] as List<dynamic>? ?? []).join(' ');
    emit(state.copy(
        data: {
          ...?state.data,
          'lineas': resultado['lineas'],
          'totales': resultado['totales'],
          'descuentoDocumento': resultado['descuentoDocumento']
        },
        notice:
            '${resultado['actualizada'] == true ? 'Línea modificada.' : resultado['insertada'] == true ? 'Línea agregada.' : 'Detalle actualizado.'}${avisos.isEmpty ? '' : ' $avisos'}'));
  }

  Future<Map<String, dynamic>?> buscarCliente(String codigo) async {
    clienteNoEncontrado = false;
    emit(state.copy(busy: true));
    try {
      final cliente = await repo.seleccionarCliente(tipo, numero, codigo);
      emit(state.copy(busy: false));
      return cliente;
    } catch (e) {
      clienteNoEncontrado = e is ApiException && e.statusCode == 404;
      emit(state.copy(busy: false, error: mensaje(e)));
      return null;
    }
  }

  Future<bool> guardar(Map<String, dynamic> datos) async {
    emit(state.copy(busy: true));
    try {
      await repo.actualizar(tipo, numero, {
        ...datos,
        'condicionSeleccionada': _condicionSeleccionada,
      });
      _condicionSeleccionada = false;
      emit(state.copy(busy: false, notice: 'Cabecera actualizada.'));
      return false;
    } catch (e) {
      if (e is ApiException && e.confirmacionFecha) {
        emit(state.copy(busy: false));
        return true;
      }
      emit(state.copy(busy: false, error: mensaje(e)));
      return false;
    }
  }

  Future<bool> cambiarCondicion(
      String condicion, bool clienteSeleccionado) async {
    emit(state.copy(busy: true));
    try {
      final lineas = await repo.recalcularCondicion(
          tipo, numero, condicion, clienteSeleccionado);
      _condicionSeleccionada = true;
      Map<String, dynamic>? resumen;
      String? aviso;
      try {
        resumen = await repo.estadoLineas(tipo, numero);
      } catch (e) {
        aviso =
            'La condición se seleccionó, pero no se actualizaron los totales: ${mensaje(e)}';
      }
      emit(state.copy(busy: false, error: aviso, data: {
        ...?state.data,
        'lineas': lineas,
        if (resumen != null) 'totales': resumen['totales']
      }));
      return true;
    } catch (e) {
      emit(state.copy(busy: false, error: mensaje(e)));
      return false;
    }
  }

  Future<void> revisarVendedor(String codigo) async {
    final vendedor = int.tryParse(codigo);
    if (vendedor == null) return;
    try {
      final nombre = await repo.nombreVendedor(vendedor);
      emit(state.copy(notice: nombre ?? 'Vendedor no definido.'));
    } catch (e) {
      emit(state.copy(error: mensaje(e)));
    }
  }

  Future<void> revisarBodega(String codigo) async {
    if (codigo.trim().isEmpty) return;
    try {
      final existe = await repo.existeBodega(codigo.trim());
      if (!existe)
        emit(state.copy(error: 'Código de bodega de salida no existe.'));
    } catch (e) {
      emit(state.copy(error: mensaje(e)));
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
