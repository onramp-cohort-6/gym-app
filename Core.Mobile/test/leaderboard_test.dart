import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:material_ui/material_ui.dart';

import 'package:dio/dio.dart';

import 'support/fake_http.dart';

import 'support/fake_profile_repository.dart';

Map<String, Object?> _entry(int rank, String name, int points) => {
  'rank': rank,
  'userId': 'u-$name',
  'displayName': name,
  'avatarUrl': null,
  'levelName': 'Regular',
  'points': points,
};

Map<String, Object?> _board({
  List<Object?>? entries,
  Object? rank = 14,
  bool isHidden = false,
  bool monthly = true,
}) => {
  'periodStart': monthly ? '01122026' : null,
  'periodEnd': monthly ? '31122026' : null,
  'entries':
      entries ??
      [_entry(1, 'Jad', 2480), _entry(1, 'Lina', 2480), _entry(3, 'Omar', 900)],
  'me': {'rank': rank, 'points': 1240, 'isHidden': isHidden},
};

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions) respond, {
  String language = 'en',
}) async {
  final adapter = FakeHttpAdapter(respond);
  final container = ProviderContainer(
    overrides: [
      profileRepositoryProvider.overrideWithValue(
        FakeProfileRepository(latency: Duration.zero),
      ),
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => language,
          adapter: adapter,
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.leaderboard);
  await tester.pumpAndSettle();
  return adapter;
}

void main() {
  testWidgets('tied members share a rank and the own rank shows', (
    tester,
  ) async {
    await _open(tester, (_) => jsonBody(200, ok(_board())));

    expect(find.text('Period: December 2026'), findsOneWidget);
    expect(find.text('1'), findsNWidgets(2));
    expect(find.text('2'), findsNothing);
    expect(find.text('Your rank: 14'), findsOneWidget);
    expect(find.text('1,240 pts'), findsOneWidget);
    expect(find.text('2,480 pts'), findsNWidgets(2));
  });

  testWidgets('All time asks for that period and hides the month', (
    tester,
  ) async {
    final adapter = await _open(
      tester,
      (request) => jsonBody(
        200,
        ok(_board(monthly: request.queryParameters['period'] == 'Month')),
      ),
    );

    await tester.tap(find.text('All time'));
    await tester.pumpAndSettle();

    expect(adapter.requests.last.queryParameters, {'period': 'All'});
    expect(find.textContaining('Period:'), findsNothing);
  });

  testWidgets('saving on Privacy returns here and reloads the board', (
    tester,
  ) async {
    var hidden = false;
    final adapter = await _open(
      tester,
      (_) => jsonBody(200, ok(_board(isHidden: hidden))),
    );

    await tester.tap(find.byTooltip('Privacy settings'));
    await tester.pumpAndSettle();
    hidden = true;
    await tester.ensureVisible(find.text('Save preferences'));
    await tester.tap(find.text('Save preferences'));
    await tester.pumpAndSettle();
    // Lets the fake profile repository's delayed reply finish.
    await tester.pump(const Duration(seconds: 1));
    await tester.pumpAndSettle();

    expect(
      adapter.requests.where((request) => request.path.contains('leaderboard')),
      hasLength(2),
    );
    expect(find.text('You are hidden from the leaderboard'), findsOneWidget);
    expect(find.textContaining('Your rank'), findsNothing);
  });

  testWidgets('Back from Privacy returns to the leaderboard', (tester) async {
    await _open(tester, (_) => jsonBody(200, ok(_board())));

    await tester.tap(find.byTooltip('Privacy settings'));
    await tester.pumpAndSettle();
    await tester.pageBack();
    await tester.pumpAndSettle();

    expect(find.text('This month'), findsOneWidget);
    expect(find.text('Save preferences'), findsNothing);
  });

  testWidgets('a save from Settings reloads the board behind Explore', (
    tester,
  ) async {
    var hidden = false;
    await _open(tester, (_) => jsonBody(200, ok(_board(isHidden: hidden))));
    final router = ProviderScope.containerOf(
      tester.element(find.byType(GymhiveApp)),
    ).read(routerProvider);

    router.go(AppRoutes.privacy);
    await tester.pumpAndSettle();
    hidden = true;
    await tester.ensureVisible(find.text('Save preferences'));
    await tester.tap(find.text('Save preferences'));
    await tester.pumpAndSettle();
    // Lets the fake profile repository's delayed reply finish.
    await tester.pump(const Duration(seconds: 1));
    await tester.pumpAndSettle();
    router.go(AppRoutes.leaderboard);
    await tester.pumpAndSettle();

    expect(find.text('You are hidden from the leaderboard'), findsOneWidget);
    expect(find.textContaining('Your rank'), findsNothing);
  });

  testWidgets('a hidden member is shown no rank and no points', (tester) async {
    await _open(tester, (_) => jsonBody(200, ok(_board(isHidden: true))));

    expect(find.text('You are hidden from the leaderboard'), findsOneWidget);
    expect(find.textContaining('Your rank'), findsNothing);
    expect(find.text('1,240 pts'), findsNothing);
  });

  testWidgets('an unranked member and an empty board say so', (tester) async {
    await _open(
      tester,
      (_) => jsonBody(200, ok(_board(entries: [], rank: null))),
    );

    expect(find.text('You are not ranked yet'), findsOneWidget);
    expect(find.text('No rankings yet'), findsOneWidget);
  });

  testWidgets('a failed request shows an error with retry', (tester) async {
    var fail = true;
    await _open(
      tester,
      (_) => fail ? emptyBody(500) : jsonBody(200, ok(_board())),
    );
    expect(find.text('Your rank: 14'), findsNothing);

    fail = false;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();

    expect(find.text('Your rank: 14'), findsOneWidget);
  });

  testWidgets('Arabic uses Western digits', (tester) async {
    await _open(tester, (_) => jsonBody(200, ok(_board())), language: 'ar');

    expect(find.text('مرتبتك: 14'), findsOneWidget);
    expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
    expect(find.textContaining('2026'), findsOneWidget);
  });

  testWidgets('Arabic picks the plural form of points', (tester) async {
    await _open(
      tester,
      (_) => jsonBody(
        200,
        ok(
          _board(
            entries: [
              _entry(1, 'Jad', 11),
              _entry(2, 'Lina', 3),
              _entry(3, 'Omar', 2),
              _entry(4, 'Sara', 1),
            ],
          ),
        ),
      ),
      language: 'ar',
    );

    expect(find.text('11 نقطة'), findsOneWidget);
    expect(find.text('3 نقاط'), findsOneWidget);
    expect(find.text('نقطتان'), findsOneWidget);
    expect(find.text('نقطة واحدة'), findsOneWidget);
  });

  for (final language in ['en', 'ar']) {
    for (final hidden in [false, true]) {
      testWidgets('fits a small phone with large text in $language, '
          'hidden: $hidden', (tester) async {
        tester.view.devicePixelRatio = 1;
        tester.view.physicalSize = const Size(320, 640);
        tester.platformDispatcher.textScaleFactorTestValue = 1.5;
        addTearDown(tester.view.reset);
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);

        await _open(
          tester,
          (_) => jsonBody(
            200,
            ok(
              _board(
                isHidden: hidden,
                entries: [_entry(10, 'Abdulrahman Al Mansouri', 123456)],
              ),
            ),
          ),
          language: language,
        );

        expect(tester.takeException(), isNull);
      });
    }
  }
}
