import 'package:flutter_test/flutter_test.dart';
import 'package:proformas/core/app.dart';

void main() {
  testWidgets('Muestra la pantalla inicial de proformas', (tester) async {
    await tester.pumpWidget(const ProformasApp());
    await tester.pumpAndSettle();
    expect(find.text('Proformas'), findsOneWidget);
    expect(find.text('Configuración inicial'), findsOneWidget);
  });
}
