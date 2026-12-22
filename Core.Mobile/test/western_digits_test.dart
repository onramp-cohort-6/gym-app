import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

final _arabicDigits = RegExp('[٠-٩۰-۹]');

/// Unlike formatting_test.dart, this runs the app, whose localizations load
/// their own Arabic date symbols.
void main() {
  testWidgets('the running app shows 0-9 in Arabic dates and pickers', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(400, 1400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final container = ProviderContainer();
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(const Locale('ar'));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.chats);
    await tester.pumpAndSettle();

    final at = DateTime(2026, 12, 21, 23, 44);
    expect(DateFormat.jm('ar').format(at), contains('11:44'));
    expect(DateFormat.yMMMd('ar').format(at), contains('2026'));
    expect(find.textContaining(_arabicDigits), findsNothing);

    final context = tester.element(find.byType(Scaffold).last);
    showDatePicker(
      context: context,
      initialDate: at,
      firstDate: DateTime(2026),
      lastDate: DateTime(2027),
    );
    await tester.pumpAndSettle();
    expect(find.textContaining(_arabicDigits), findsNothing);
  });
}
