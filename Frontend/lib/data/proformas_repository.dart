import 'dart:convert';
import 'dart:math';

import 'package:http/http.dart' as http;

class TipoProforma {
  const TipoProforma(
      {required this.codigo,
      required this.descripcion,
      required this.correlativo,
      required this.primero});
  final String codigo;
  final String descripcion;
  final num? correlativo;
  final bool primero;

  factory TipoProforma.fromJson(Map<String, dynamic> json) => TipoProforma(
        codigo: json['codigo'] as String,
        descripcion: json['descripcion'] as String? ?? '',
        correlativo: json['correlativo'] as num?,
        primero: json['primero'] as bool,
      );
}

class Proforma {
  const Proforma(
      {required this.tipo,
      required this.numero,
      this.fecha,
      this.cliente,
      this.total,
      this.estatus});
  final String tipo;
  final String numero;
  final DateTime? fecha;
  final String? cliente;
  final num? total;
  final String? estatus;

  factory Proforma.fromJson(Map<String, dynamic> json) => Proforma(
        tipo: json['tipo'] as String,
        numero: json['numero'] as String,
        fecha: json['fecha'] == null
            ? null
            : DateTime.tryParse(json['fecha'] as String),
        cliente: json['cliente'] as String?,
        total: json['total'] as num?,
        estatus: json['estatus'] as String?,
      );
}

class Sesion {
  const Sesion(
      {required this.empresa,
      required this.usuario,
      required this.anio,
      required this.mes,
      this.idSesion});
  final String empresa;
  final String usuario;
  final int anio;
  final int mes;
  final String? idSesion;
  Map<String, String> get headers => {
        'X-Empresa': empresa,
        'X-Usuario': usuario,
        'X-Anio': '$anio',
        'X-Mes': '$mes',
        if (idSesion != null) 'X-Sesion': idSesion!,
      };
}

String nuevaSesion() {
  final random = Random.secure();
  final bytes = List<int>.generate(16, (_) => random.nextInt(256));
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  final hex = bytes.map((b) => b.toRadixString(16).padLeft(2, '0')).join();
  return '${hex.substring(0, 8)}-${hex.substring(8, 12)}-${hex.substring(12, 16)}-${hex.substring(16, 20)}-${hex.substring(20)}';
}

class ApiException implements Exception {
  const ApiException(this.message,
      {this.confirmacionFecha = false,
      this.confirmacionCosto = false,
      this.lineaGuardada = false,
      this.statusCode});
  final String message;
  final bool confirmacionFecha;
  final bool confirmacionCosto;
  final bool lineaGuardada;
  final int? statusCode;
}

abstract interface class ProformasRepository {
  Future<List<Proforma>> listar();
  Future<List<TipoProforma>> tipos();
  Future<void> crear(String tipo, String numero);
  Future<void> liberar(String tipo, String numero);
  Future<Map<String, dynamic>> abrir(String tipo, String numero);
  Future<Map<String, dynamic>> cliente(String codigo);
  Future<Map<String, dynamic>> seleccionarCliente(
      String tipo, String numero, String codigo);
  Future<List<dynamic>> recalcularCondicion(
      String tipo, String numero, String condicion, bool clienteSeleccionado);
  Future<bool> existeVendedor(int vendedor);
  Future<String?> nombreVendedor(int vendedor);
  Future<bool> existeBodega(String bodega);
  Future<void> actualizar(
      String tipo, String numero, Map<String, dynamic> datos);
  Future<Map<String, dynamic>> estadoLineas(String tipo, String numero);
  Future<Map<String, dynamic>> prepararLinea(
      String tipo, String numero, Map<String, dynamic> datos);
  Future<Map<String, dynamic>> precioAlta(
      String tipo, String numero, Map<String, dynamic> datos);
  Future<Map<String, dynamic>> agregarLinea(
      String tipo, String numero, Map<String, dynamic> datos);
  Future<Map<String, dynamic>> prepararModificacion(
      String tipo, String numero, int item, Map<String, dynamic> datos);
  Future<Map<String, dynamic>> calcularModificacion(
      String tipo, String numero, int item, Map<String, dynamic> datos);
  Future<Map<String, dynamic>> modificarLinea(
      String tipo, String numero, int item, Map<String, dynamic> datos);
}

class HttpProformasRepository implements ProformasRepository {
  HttpProformasRepository(this.client, this.baseUrl, this.sesion);
  final http.Client client;
  final String baseUrl;
  final Sesion sesion;

  Uri _uri(String path) =>
      Uri.parse('${baseUrl.replaceAll(RegExp(r'/$'), '')}$path');

  Future<http.Response> _check(Future<http.Response> request) async {
    late http.Response response;
    try {
      response = await request.timeout(const Duration(seconds: 20));
    } on Exception {
      throw const ApiException(
          'No se pudo conectar con la API. Comprueba que el backend esté activo.');
    }
    if (response.statusCode < 200 || response.statusCode >= 300) {
      String? detail;
      String? title;
      try {
        final body = jsonDecode(response.body);
        if (body is Map<String, dynamic>) {
          detail = body['detail'] as String?;
          title = body['title'] as String?;
        }
      } on FormatException {
        // El servidor no devolvió un problema en formato JSON.
      }
      throw ApiException(
          detail ??
              'No se pudo completar la solicitud (${response.statusCode}).',
          confirmacionFecha: title == 'Confirmación de fecha',
          confirmacionCosto: title == 'Confirmación de costo',
          lineaGuardada: title == 'Línea guardada; recálculo pendiente' ||
              title == 'Modificación parcial de línea',
          statusCode: response.statusCode);
    }
    return response;
  }

  @override
  Future<List<Proforma>> listar() async {
    final response = await _check(
        client.get(_uri('/api/proformas/'), headers: sesion.headers));
    return (jsonDecode(response.body) as List)
        .map((e) => Proforma.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  @override
  Future<List<TipoProforma>> tipos() async {
    final response = await _check(
        client.get(_uri('/api/proformas/tipos'), headers: sesion.headers));
    return (jsonDecode(response.body) as List)
        .map((e) => TipoProforma.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  @override
  Future<void> crear(String tipo, String numero) async {
    await _check(client.post(_uri('/api/proformas/'),
        headers: {...sesion.headers, 'Content-Type': 'application/json'},
        body: jsonEncode({
          'tipo': tipo,
          'numero': numero,
          'fechaHoraCliente': DateTime.now().toIso8601String()
        })));
  }

  @override
  Future<void> liberar(String tipo, String numero) async {
    await _check(client.post(
        _uri(
            '/api/proformas/${Uri.encodeComponent(tipo)}/${Uri.encodeComponent(numero)}/liberar'),
        headers: sesion.headers));
  }

  @override
  Future<Map<String, dynamic>> abrir(String tipo, String numero) async {
    final response = await _check(client.post(
        _uri(
            '/api/proformas/${Uri.encodeComponent(tipo)}/${Uri.encodeComponent(numero)}/abrir'),
        headers: sesion.headers));
    return jsonDecode(response.body) as Map<String, dynamic>;
  }

  @override
  Future<Map<String, dynamic>> cliente(String codigo) async {
    final response = await _check(client.get(
        _uri('/api/proformas/clientes/${Uri.encodeComponent(codigo)}'),
        headers: sesion.headers));
    return jsonDecode(response.body) as Map<String, dynamic>;
  }

  @override
  Future<Map<String, dynamic>> seleccionarCliente(
      String tipo, String numero, String codigo) async {
    final response = await _check(client.put(
        _uri(
            '/api/proformas/${Uri.encodeComponent(tipo)}/${Uri.encodeComponent(numero)}/cliente'),
        headers: {...sesion.headers, 'Content-Type': 'application/json'},
        body: jsonEncode({'cliente': codigo})));
    return jsonDecode(response.body) as Map<String, dynamic>;
  }

  @override
  Future<List<dynamic>> recalcularCondicion(String tipo, String numero,
      String condicion, bool clienteSeleccionado) async {
    final response = await _check(client.post(
      _uri(
          '/api/proformas/${Uri.encodeComponent(tipo)}/${Uri.encodeComponent(numero)}/recalcular-condicion'),
      headers: {...sesion.headers, 'Content-Type': 'application/json'},
      body: jsonEncode(
          {'condicion': condicion, 'clienteSeleccionado': clienteSeleccionado}),
    ));
    return jsonDecode(response.body) as List<dynamic>;
  }

  @override
  Future<bool> existeVendedor(int vendedor) async {
    final response = await _check(client.get(
        _uri('/api/proformas/vendedores/$vendedor'),
        headers: sesion.headers));
    return (jsonDecode(response.body) as Map<String, dynamic>)['existe'] ==
        true;
  }

  @override
  Future<String?> nombreVendedor(int vendedor) async {
    final response = await _check(client.get(
        _uri('/api/proformas/vendedores/$vendedor/nombre'),
        headers: sesion.headers));
    return (jsonDecode(response.body) as Map<String, dynamic>)['nombre']
        as String?;
  }

  @override
  Future<bool> existeBodega(String bodega) async {
    final response = await _check(client.get(
        _uri('/api/proformas/bodegas/${Uri.encodeComponent(bodega)}'),
        headers: sesion.headers));
    return (jsonDecode(response.body) as Map<String, dynamic>)['existe'] ==
        true;
  }

  @override
  Future<void> actualizar(
      String tipo, String numero, Map<String, dynamic> datos) async {
    await _check(client.put(
        _uri(
            '/api/proformas/${Uri.encodeComponent(tipo)}/${Uri.encodeComponent(numero)}/cabecera'),
        headers: {...sesion.headers, 'Content-Type': 'application/json'},
        body: jsonEncode(datos)));
  }

  String _lineas(String tipo, String numero) =>
      '/api/proformas/${Uri.encodeComponent(tipo)}/${Uri.encodeComponent(numero)}/lineas';
  Future<Map<String, dynamic>> _postLinea(
      String path, Map<String, dynamic> datos) async {
    final response = await _check(client.post(_uri(path),
        headers: {...sesion.headers, 'Content-Type': 'application/json'},
        body: jsonEncode(datos)));
    return jsonDecode(response.body) as Map<String, dynamic>;
  }

  @override
  Future<Map<String, dynamic>> estadoLineas(String tipo, String numero) async {
    final response = await _check(
        client.get(_uri(_lineas(tipo, numero)), headers: sesion.headers));
    return jsonDecode(response.body) as Map<String, dynamic>;
  }

  @override
  Future<Map<String, dynamic>> prepararLinea(
          String tipo, String numero, Map<String, dynamic> datos) =>
      _postLinea('${_lineas(tipo, numero)}/preparar', datos);
  @override
  Future<Map<String, dynamic>> precioAlta(
          String tipo, String numero, Map<String, dynamic> datos) =>
      _postLinea('${_lineas(tipo, numero)}/precio', datos);
  @override
  Future<Map<String, dynamic>> agregarLinea(
          String tipo, String numero, Map<String, dynamic> datos) =>
      _postLinea(_lineas(tipo, numero), datos);

  @override
  Future<Map<String, dynamic>> prepararModificacion(
          String tipo, String numero, int item, Map<String, dynamic> datos) =>
      _postLinea('${_lineas(tipo, numero)}/$item/preparar-modificacion', datos);
  @override
  Future<Map<String, dynamic>> calcularModificacion(
          String tipo, String numero, int item, Map<String, dynamic> datos) =>
      _postLinea('${_lineas(tipo, numero)}/$item/calcular-modificacion', datos);
  @override
  Future<Map<String, dynamic>> modificarLinea(
      String tipo, String numero, int item, Map<String, dynamic> datos) async {
    final response = await _check(client.put(
        _uri('${_lineas(tipo, numero)}/$item'),
        headers: {...sesion.headers, 'Content-Type': 'application/json'},
        body: jsonEncode(datos)));
    return jsonDecode(response.body) as Map<String, dynamic>;
  }
}
