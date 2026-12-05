import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import '../data/proformas_repository.dart';
import '../features/proformas/proformas_page.dart';
import '../features/proformas/proformas_cubit.dart';
import '../features/proformas/cabecera_page.dart';
import 'dependencies.dart';
import 'presentation.dart';

final _router = GoRouter(routes: [
  GoRoute(
      path: '/',
      builder: (context, state) => BlocProvider(
            create: (_) =>
                ProformasCubit(dependencies<ProformasRepository>())..cargar(),
            child: const ProformasPage(),
          )),
  GoRoute(
      path: '/proformas/:tipo/:numero',
      builder: (context, state) => CabeceraPage(
          tipo: state.pathParameters['tipo']!,
          numero: state.pathParameters['numero']!)),
]);

class ProformasApp extends StatelessWidget {
  const ProformasApp({super.key});

  @override
  Widget build(BuildContext context) => MaterialApp.router(
        title: 'Proformas',
        debugShowCheckedModeBanner: false,
        theme: proformasTheme(),
        routerConfig: _router,
      );
}
