import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Builds every kit widget on a small phone. An overflow fails the test.
void main() {
  for (final language in ['en', 'ar']) {
    testWidgets('the gallery fits with large text ($language)', (tester) async {
      tester.view.devicePixelRatio = 1;
      tester.view.physicalSize = const Size(320, 640);
      addTearDown(tester.view.reset);

      final container = ProviderContainer();
      addTearDown(container.dispose);
      container.read(localeProvider.notifier).select(Locale(language));
      await tester.pumpWidget(
        UncontrolledProviderScope(
          container: container,
          child: const GymhiveApp(),
        ),
      );
      container.read(routerProvider).go(AppRoutes.gallery);
      // The gallery has endless spinners, so pumpAndSettle would not return.
      await tester.pump();
      await tester.pump(const Duration(seconds: 1));
      expect(find.byIcon(Symbols.format_size), findsOneWidget);

      await tester.tap(find.byIcon(Symbols.format_size));
      await tester.pump();
      expect(tester.takeException(), isNull);
    });
  }
}
