import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/main.dart';

void main() {
  testWidgets('the app starts', (tester) async {
    await tester.pumpWidget(const GymhiveApp());
    expect(find.text('GYMHIVE'), findsOneWidget);
  });
}
