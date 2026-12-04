import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import '../features/proformas/proformas_page.dart';

final _router = GoRouter(routes: [
  GoRoute(path: '/', builder: (context, state) => const ProformasPage()),
]);

class ProformasApp extends StatelessWidget {
  const ProformasApp({super.key});

  @override
  Widget build(BuildContext context) => MaterialApp.router(
        title: 'Proformas',
        theme: ThemeData(colorSchemeSeed: Colors.blue, useMaterial3: true),
        routerConfig: _router,
      );
}
