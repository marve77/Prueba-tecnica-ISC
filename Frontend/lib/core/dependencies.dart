import 'package:get_it/get_it.dart';
import 'package:http/http.dart' as http;
import '../data/proformas_repository.dart';
import 'config.dart' as config;

final dependencies = GetIt.instance;

void configurarDependencias() {
  dependencies.registerLazySingleton<http.Client>(() => http.Client());
  dependencies
      .registerLazySingleton<ProformasRepository>(() => HttpProformasRepository(
            dependencies<http.Client>(),
            config.apiBaseUrl,
            Sesion(
                empresa: config.empresa,
                usuario: config.usuario,
                anio: config.anio,
                mes: config.mes,
                idSesion: nuevaSesion()),
          ));
}
