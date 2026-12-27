// The day headers of the points history around the 2027 clock changes
// (March 28 and October 31).
//
// The spring cases fail on the old code, which counted elapsed hours, only
// with a zone that moves its clocks, such as TZ=Asia/Beirut. CI runs in UTC,
// where they pass either way. The autumn case passes on the old code too: it
// guards against a regression.
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/sections/points_history_list.dart';
import 'package:gymhive/kit/theme/app_theme.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One row at local noon of each day, newest first.
Future<void> pumpHistory(
  WidgetTester tester, {
  required DateTime now,
  required List<DateTime> days,
}) {
  return tester.pumpWidget(
    MaterialApp(
      theme: buildAppTheme(const Locale('en')),
      supportedLocales: AppLocalizations.supportedLocales,
      localizationsDelegates: const [
        AppLocalizations.delegate,
        ...GlobalMaterialLocalizations.delegates,
      ],
      home: Scaffold(
        body: PointsHistoryList(
          header: const [],
          items: [
            for (final day in days)
              PointsTransaction(
                id: day.toIso8601String(),
                occurredAt: DateTime(day.year, day.month, day.day, 12).toUtc(),
                points: 10,
                reason: PointsReason.rule,
                title: 'Gym check-in',
                detail: null,
              ),
          ],
          hasMore: false,
          onLoadMore: () {},
          now: now,
        ),
      ),
    ),
  );
}

void main() {
  testWidgets('the day after the spring change', (tester) async {
    await pumpHistory(
      tester,
      now: DateTime(2027, 3, 29, 12),
      days: [DateTime(2027, 3, 28), DateTime(2027, 3, 27)],
    );

    expect(find.text('Yesterday'), findsOneWidget);
    expect(find.text('Today'), findsNothing);
    expect(find.text('Sat, Mar 27'), findsOneWidget);
  });

  testWidgets('two days after the spring change', (tester) async {
    await pumpHistory(
      tester,
      now: DateTime(2027, 3, 30, 12),
      days: [DateTime(2027, 3, 28)],
    );

    expect(find.text('Sun, Mar 28'), findsOneWidget);
    expect(find.text('Yesterday'), findsNothing);
  });

  testWidgets('the day after the autumn change', (tester) async {
    await pumpHistory(
      tester,
      now: DateTime(2027, 11, 1, 12),
      days: [DateTime(2027, 10, 31), DateTime(2027, 10, 30)],
    );

    expect(find.text('Yesterday'), findsOneWidget);
    expect(find.text('Today'), findsNothing);
    expect(find.text('Sat, Oct 30'), findsOneWidget);
  });
}
