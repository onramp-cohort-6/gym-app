import 'dart:async';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _path = '/api/v1/challenges';

Map<String, Object?> _row(String id, {String? status, bool joined = false}) => {
  'id': id,
  'title': 'Challenge $id',
  'coverUrl': null,
  'startsAt': '01122026 00:00:00',
  'endsAt': '20122026 12:00:00',
  'status': status ?? 'Active',
  'participantCount': 37,
  'joined': joined,
};

/// Plays the server: remembers whether the member joined.
class _Server {
  bool joined = false;
  String status = 'Active';

  /// The only member in the standings, instead of the usual ones.
  String? onlyMember;
  bool standingsFail = false;

  /// Answers the next join or leave with this error code.
  String? refuseWith;

  ResponseBody respond(RequestOptions request) {
    if (!request.path.startsWith(_path)) return jsonBody(500, null);
    if (request.path == _path) {
      return request.queryParameters['status'] == 'Ended'
          ? _ok({
              'items': [_row('old', status: 'Ended', joined: true)],
            })
          : _ok({
              'items': [_row('a', joined: true), _row('b')],
            });
    }
    if (request.path.endsWith('/participation')) {
      if (refuseWith case final code?) {
        status = 'Ended';
        return jsonBody(409, {'status': false, 'code': code});
      }
      joined = request.method == 'PUT';
      return _ok({
        'challengeId': 'c1',
        'joined': joined,
        'joinedAt': joined ? '21122026 10:00:00' : null,
      });
    }
    if (request.path.endsWith('/standings')) {
      if (standingsFail) return jsonBody(500, null);
      final isFirst = request.queryParameters['cursor'] == null;
      return _ok({
        'items': onlyMember != null
            ? [_standing(1, onlyMember!, 16)]
            : isFirst
            ? [_standing(1, 'Nour', 16), _standing(1, 'Omar', 16)]
            : [_standing(3, 'Sara', 1)],
        'nextCursor': isFirst && onlyMember == null ? 's2' : null,
      });
    }
    return _ok({
      ..._row('c1', status: status, joined: joined),
      'description': 'Check in 20 times.',
      'coverMediaAssetId': null,
      'metric': 'CheckIns',
      'rewards': [
        for (final (rank, points) in [(1, 150), (2, 100), (3, 50)])
          {'rank': rank, 'bonusPoints': points},
      ],
      'myScore': joined ? 11 : null,
      'myRank': joined ? 4 : null,
    });
  }

  static ResponseBody _ok(Object? payload) => jsonBody(200, ok(payload));

  static Map<String, Object?> _standing(int rank, String name, int count) => {
    'rank': rank,
    'member': {'userId': name, 'displayName': name, 'avatarUrl': null},
    'checkIns': count,
  };
}

/// Holds back every challenge answer until [hold] completes.
class _HeldAdapter extends FakeHttpAdapter {
  _HeldAdapter(super.respond);

  final hold = Completer<void>();

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final answer = await super.fetch(options, requestStream, cancelFuture);
    if (options.path.startsWith(_path)) await hold.future;
    return answer;
  }
}

Future<(ProviderContainer, FakeHttpAdapter)> _open(
  WidgetTester tester,
  String route,
  ResponseBody Function(RequestOptions request) respond, {
  String language = 'en',
  Size size = const Size(400, 1800),
  FeatureSwitches switches = const FeatureSwitches(),
  bool isHeld = false,
}) async {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = isHeld ? _HeldAdapter(respond) : FakeHttpAdapter(respond);
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => language,
          adapter: adapter,
        ),
      ),
      featureSwitchesProvider.overrideWithValue(switches),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  container.read(routerProvider).go(route);
  // A spinner never settles: pump past the page transition instead.
  if (isHeld) {
    await tester.pump();
    await tester.pump(const Duration(seconds: 1));
  } else {
    await tester.pumpAndSettle();
  }
  return (container, adapter);
}

List<String> _changes(FakeHttpAdapter adapter) => [
  for (final r in adapter.requests)
    if (r.path.endsWith('/participation')) r.method,
];

void main() {
  testWidgets('the tabs show active, joined and ended challenges', (
    tester,
  ) async {
    await _open(tester, AppRoutes.challenges, _Server().respond);
    Finder tab(String label) =>
        find.descendant(of: find.byType(AppTabs), matching: find.text(label));

    expect(find.text('Challenge a'), findsOneWidget);
    expect(find.text('Challenge b'), findsOneWidget);
    expect(find.text('37 members'), findsNWidgets(2));

    await tester.tap(tab('Joined'));
    await tester.pumpAndSettle();
    expect(find.text('Challenge a'), findsOneWidget);
    expect(find.text('Challenge b'), findsNothing);

    await tester.tap(tab('Ended'));
    await tester.pumpAndSettle();
    expect(find.text('Challenge old'), findsOneWidget);
    expect(find.text('Ended Dec 20'), findsOneWidget);
  });

  testWidgets('a card opens the challenge and back returns', (tester) async {
    final (container, _) = await _open(
      tester,
      AppRoutes.challenges,
      _Server().respond,
    );
    await tester.tap(find.text('Challenge b'));
    await tester.pumpAndSettle();
    expect(
      container.read(routerProvider).state.uri.path,
      AppRoutes.challenge('b'),
    );
    await tester.pageBack();
    await tester.pumpAndSettle();
    expect(find.text('Challenge a'), findsOneWidget);
  });

  testWidgets('joining sends one request, then shows the score', (
    tester,
  ) async {
    final (_, adapter) = await _open(
      tester,
      AppRoutes.challenge('c1'),
      _Server().respond,
    );
    // Two taps before the first answer.
    await tester.tap(find.text('Join challenge'));
    await tester.tap(find.text('Join challenge'));
    await tester.pumpAndSettle();

    expect(_changes(adapter), ['PUT']);
    expect(find.text('Join challenge'), findsNothing);
    expect(find.text('11 check-ins'), findsOneWidget);
    expect(find.text('Your rank: 4'), findsOneWidget);
  });

  testWidgets('leaving asks first', (tester) async {
    final server = _Server()..joined = true;
    final (_, adapter) = await _open(
      tester,
      AppRoutes.challenge('c1'),
      server.respond,
    );
    await tester.tap(find.text('Leave challenge'));
    await tester.pumpAndSettle();
    expect(find.text('Leave this challenge?'), findsOneWidget);
    expect(_changes(adapter), isEmpty);

    await tester.tap(find.text('Leave challenge').last);
    await tester.pumpAndSettle();
    expect(_changes(adapter), ['DELETE']);
    expect(find.text('Join challenge'), findsOneWidget);
  });

  testWidgets('a challenge that ended meanwhile says so and has no button', (
    tester,
  ) async {
    final server = _Server()..refuseWith = 'Challenge.NotActive';
    await _open(tester, AppRoutes.challenge('c1'), server.respond);
    await tester.tap(find.text('Join challenge'));
    await tester.pumpAndSettle();

    expect(find.text('This challenge is not active.'), findsOneWidget);
    expect(find.text('Join challenge'), findsNothing);
    expect(find.text('Ended'), findsOneWidget);
  });

  testWidgets('standings show ranks and check-in counts, page by page', (
    tester,
  ) async {
    await _open(tester, AppRoutes.challenge('c1'), _Server().respond);
    expect(find.text('16 check-ins'), findsNWidgets(2));
    // The values end where their rows end.
    expect(
      tester.getTopRight(find.text('37')).dx,
      tester.getTopRight(find.text('150 points')).dx,
    );
    // The server's rank: two members share the first place.
    expect(find.text('1'), findsNWidgets(2));

    await tester.tap(find.text('Load more'));
    await tester.pumpAndSettle();
    expect(find.text('Nour'), findsOneWidget);
    expect(find.text('Sara'), findsOneWidget);
    expect(find.text('1 check-in'), findsOneWidget);
    expect(find.text('Load more'), findsNothing);
  });

  testWidgets('failed standings leave the challenge on screen', (tester) async {
    final server = _Server()..standingsFail = true;
    await _open(tester, AppRoutes.challenge('c1'), server.respond);
    expect(find.text('Challenge c1'), findsOneWidget);
    expect(find.text('Could not load the standings.'), findsOneWidget);

    server.standingsFail = false;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(find.text('Nour'), findsOneWidget);
  });

  testWidgets('a challenge of another gym is not available', (tester) async {
    await _open(
      tester,
      AppRoutes.challenge('c1'),
      (_) => jsonBody(404, {'status': false, 'code': 'Challenge.NotFound'}),
    );
    expect(find.text('This challenge is not available'), findsOneWidget);
  });

  testWidgets('a gym switch reads the list again', (tester) async {
    final (container, adapter) = await _open(
      tester,
      AppRoutes.challenges,
      _Server().respond,
    );
    int reads() => adapter.requests.where((r) => r.path == _path).length;
    expect(reads(), 1);
    container.read(activeGymIdProvider.notifier).set('g2');
    await tester.pump();
    expect(find.text('Challenge a'), findsNothing);
    await tester.pumpAndSettle();
    expect(reads(), 2);
  });

  testWidgets('with the feature off no request is made', (tester) async {
    for (final route in [AppRoutes.challenges, AppRoutes.challenge('c1')]) {
      final (_, adapter) = await _open(
        tester,
        route,
        _Server().respond,
        switches: const FeatureSwitches(off: {FeatureKeys.challenges}),
      );
      expect(adapter.requests.where((r) => r.path.startsWith(_path)), isEmpty);
    }
  });

  for (final language in ['en', 'ar']) {
    for (final route in [AppRoutes.challenges, AppRoutes.challenge('c1')]) {
      testWidgets('$route fits a small phone with large text ($language)', (
        tester,
      ) async {
        tester.platformDispatcher.textScaleFactorTestValue = 1.5;
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
        await _open(
          tester,
          route,
          (_Server()..joined = true).respond,
          language: language,
          size: const Size(320, 640),
        );
        for (var i = 0; i < 6; i++) {
          await tester.drag(find.byType(ListView).last, const Offset(0, -400));
          await tester.pumpAndSettle();
        }
        expect(tester.takeException(), isNull);
      });
    }
  }

  for (final language in ['en', 'ar']) {
    testWidgets('a long name keeps its words in the standings ($language)', (
      tester,
    ) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.5;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      const name = 'Abdelrahman Abdelkarim';
      await _open(
        tester,
        AppRoutes.challenge('c1'),
        (_Server()..onlyMember = name).respond,
        language: language,
        size: const Size(320, 640),
      );
      final count = find.text(
        lookupAppLocalizations(Locale(language)).challengeCheckIns(16, '16'),
      );
      await tester.scrollUntilVisible(
        count,
        200,
        scrollable: find
            .descendant(
              of: find.byType(ListView).last,
              matching: find.byType(Scrollable),
            )
            .first,
      );

      expect(
        tester.getTopLeft(count).dy,
        greaterThanOrEqualTo(tester.getBottomLeft(find.text(name)).dy),
      );
    });
  }

  for (final language in ['en', 'ar']) {
    final l10n = lookupAppLocalizations(Locale(language));
    ResponseBody offline(RequestOptions request) => throw DioException(
      requestOptions: request,
      type: DioExceptionType.connectionError,
    );
    ResponseBody failed(int status) =>
        jsonBody(status, {'status': false, 'code': null});
    Finder spinner() => find.byType(CircularProgressIndicator);
    final list = AppRoutes.challenges;
    final detail = AppRoutes.challenge('c1');
    final states =
        <
          (
            String,
            String,
            ResponseBody Function(RequestOptions),
            Finder Function(),
          )
        >[
          (list, 'loading', _Server().respond, spinner),
          (
            list,
            'empty',
            (_) => jsonBody(200, ok({'items': <Object?>[]})),
            () => find.text(l10n.challengesEmptyActive),
          ),
          (list, 'offline', offline, () => find.text(l10n.offlineTitle)),
          (list, '500', (_) => failed(500), () => find.text(l10n.errorTitle)),
          (
            list,
            '403',
            (_) => failed(403),
            () => find.text(l10n.permissionTitle),
          ),
          (detail, 'loading', _Server().respond, spinner),
          (detail, 'offline', offline, () => find.text(l10n.offlineTitle)),
          (detail, '500', (_) => failed(500), () => find.text(l10n.errorTitle)),
          (
            detail,
            '404',
            (_) => failed(404),
            () => find.text(l10n.challengeNotFound),
          ),
          (
            detail,
            'ended',
            (_Server()..status = 'Ended').respond,
            () => find.text(l10n.challengesEnded),
          ),
        ];

    for (final (route, state, respond, shown) in states) {
      testWidgets('$route $state state with large text ($language)', (
        tester,
      ) async {
        tester.platformDispatcher.textScaleFactorTestValue = 1.5;
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
        final (_, adapter) = await _open(
          tester,
          route,
          respond,
          language: language,
          size: const Size(320, 640),
          isHeld: state == 'loading',
        );

        expect(tester.takeException(), isNull);
        expect(shown(), findsOneWidget);
        if (adapter is _HeldAdapter) {
          adapter.hold.complete();
          await tester.pumpAndSettle();
        }
      });
    }
  }
}
