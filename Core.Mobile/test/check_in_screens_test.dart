import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/features/check_in/check_in_providers.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:material_ui/material_ui.dart';

/// The check-in tab and its result screens (19, 20), with sample data.
Future<void> openCheckIn(
  WidgetTester tester, {
  String language = 'en',
  double textScale = 1,
}) async {
  final container = ProviderContainer(
    overrides: [
      checkInRepositoryProvider.overrideWithValue(
        SampleCheckInRepository(latency: Duration.zero),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(
      container: container,
      child: MediaQuery(
        data: MediaQueryData(textScaler: TextScaler.linear(textScale)),
        child: const GymhiveApp(),
      ),
    ),
  );
  await tester.pumpAndSettle();
  await tester.tap(find.byType(NavigationDestination).at(2));
  await tester.pumpAndSettle();
}

/// The page itself, not a scrolling state inside the scan area.
final pageScroll = find
    .descendant(of: find.byType(ListView), matching: find.byType(Scrollable))
    .first;

Future<void> tapText(WidgetTester tester, String text) async {
  // A ListView builds its rows lazily: scroll until the text exists.
  await tester.scrollUntilVisible(find.text(text), 200, scrollable: pageScroll);
  await tester.ensureVisible(find.text(text));
  await tester.pumpAndSettle();
  await tester.tap(find.text(text));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('a sample scan at the gym shows the success screen', (
    tester,
  ) async {
    await openCheckIn(tester);
    expect(
      find.text('Sample data. This screen is not connected to the server yet.'),
      findsOneWidget,
    );

    await tapText(tester, 'At the gym');
    expect(find.text('Checked in'), findsOneWidget);
    expect(find.text('Points breakdown'), findsOneWidget);
    expect(find.text('+50 pts'), findsWidgets);
    await tester.scrollUntilVisible(
      find.text('Badge unlocked'),
      200,
      scrollable: find.byType(Scrollable).last,
    );
    expect(find.text('Badge unlocked'), findsOneWidget);

    await tapText(tester, 'Done');
    expect(find.text('Try a sample scan'), findsOneWidget);
    expect(find.textContaining('You already checked in today'), findsOneWidget);

    await tapText(tester, 'At the gym');
    expect(find.text('Already checked in today'), findsOneWidget);
    expect(find.text('CHECK-IN'), findsOneWidget);
    expect(find.text('CHECK-IN REFUSED'), findsNothing);
    expect(find.text('Scan again'), findsNothing);
  });

  testWidgets('Arabic shows the check-in time with Western digits', (
    tester,
  ) async {
    await openCheckIn(tester, language: 'ar');
    await tapText(tester, 'في النادي');
    await tester.tap(find.byTooltip('إغلاق'));
    await tester.pumpAndSettle();
    final message = find.textContaining('لقد سجّلت حضورك اليوم عند');
    expect(message, findsOneWidget);
    final text = tester.widget<Text>(message).data!;
    expect(text, contains(RegExp('[0-9]')));
    expect(text, isNot(contains(RegExp('[٠-٩]'))));
  });

  final refusals = {
    'Far from the gym': ('You are outside the gym', 'Scan again'),
    'Wrong QR code': ("This QR code doesn't work", 'Scan again'),
    'No location': ('Location access is off', null),
  };
  for (final MapEntry(key: scan, value: (title, action)) in refusals.entries) {
    testWidgets('"$scan" shows the reason and the next step', (tester) async {
      await openCheckIn(tester);
      await tapText(tester, scan);
      expect(find.text(title), findsOneWidget);
      expect(find.text('Refused · no points added'), findsOneWidget);
      expect(find.text('Back to home'), findsOneWidget);
      if (action == null) {
        expect(find.text('Scan again'), findsNothing);
        expect(find.text('Open location settings'), findsOneWidget);
      } else {
        await tapText(tester, action);
        expect(find.text('Try a sample scan'), findsOneWidget);
      }
    });
  }

  for (final language in ['en', 'ar']) {
    testWidgets('result screens fit with large text ($language)', (
      tester,
    ) async {
      await openCheckIn(tester, language: language, textScale: 2);
      expect(tester.takeException(), isNull);
      await tapText(tester, language == 'en' ? 'At the gym' : 'في النادي');
      expect(tester.takeException(), isNull);
    });
  }
}
