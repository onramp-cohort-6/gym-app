import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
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

  testWidgets('the Dev session buttons set the session and navigate', (
    tester,
  ) async {
    final container = ProviderContainer();
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(const Locale('en'));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    final router = container.read(routerProvider);
    router.go(AppRoutes.gallery);
    await tester.pump();
    await tester.pump(const Duration(seconds: 1));

    for (final (label, signedIn, status, path) in [
      ('Signed out', false, MembershipStatus.none, AppRoutes.welcome),
      ('No gym', true, MembershipStatus.none, AppRoutes.joinGym),
      (
        'Pending approval',
        true,
        MembershipStatus.pending,
        AppRoutes.joinGymPending,
      ),
      ('Active member', true, MembershipStatus.active, AppRoutes.home),
    ]) {
      router.go(AppRoutes.gallery);
      await tester.pump();
      await tester.pump(const Duration(seconds: 1));
      // The redirect only lets the session reach the gallery.
      await tester.ensureVisible(find.text(label));
      await tester.tap(find.text(label));
      await tester.pump();
      await tester.pump(const Duration(seconds: 1));
      final session = container.read(sessionProvider);
      expect(session.signedIn, signedIn, reason: label);
      expect(session.membershipStatus, status, reason: label);
      expect(router.state.uri.path, path, reason: label);
    }
  });
}
