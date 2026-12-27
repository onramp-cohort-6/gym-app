import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _mine = 'me';
const _other = 'u1';

Map<String, Object?> _story(String id) => {
  'id': id,
  'mediaUrl': null,
  'caption': id == 'long' ? 'A long caption. ' * 40 : 'Caption $id',
  'createdAt': '24122026 08:00:00',
  'expiresAt': '25122099 08:00:00',
  'seen': false,
};

Map<String, Object?> _group(String userId, List<String> ids) => {
  'author': {
    'userId': userId,
    'displayName': 'User $userId',
    'avatarUrl': null,
  },
  'hasUnseen': true,
  'stories': [for (final id in ids) _story(id)],
};

ResponseBody _respond(RequestOptions request) {
  final path = request.path;
  if (path == '/api/v1/stories') {
    return jsonBody(
      200,
      ok({
        'items': [
          _group(_other, ['s1', 's2']),
          _group(_mine, ['m1']),
          _group('u2', ['long']),
        ],
      }),
    );
  }
  if (path == '/api/v1/me/profile') {
    return jsonBody(
      200,
      ok({
        'userId': _mine,
        'firstName': 'Sam',
        'lastName': 'Haddad',
        'displayName': 'Sam Haddad',
        'avatarUrl': null,
        'username': null,
        'memberNumber': null,
        'bio': null,
        'goals': null,
        'experienceLevel': null,
        'preferredTimes': <Object>[],
        'dateOfBirth': null,
        'gender': null,
        'levelName': 'Rookie',
        'lookingForPartner': false,
        'showOnLeaderboard': true,
        'pushEnabled': true,
        'inAppEnabled': true,
      }),
    );
  }
  if (path == '/api/v1/feed') {
    return jsonBody(200, ok({'items': <Object>[], 'nextCursor': null}));
  }
  return jsonBody(200, ok(null));
}

/// Pumps without waiting for every animation, so the story timer stays put.
Future<void> _settle(WidgetTester tester) async {
  for (var i = 0; i < 5; i++) {
    await tester.pump(const Duration(milliseconds: 100));
  }
}

Future<FakeHttpAdapter> _open(
  WidgetTester tester,
  String storyId, {
  String language = 'en',
  Size size = const Size(400, 800),
}) async {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(_respond);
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
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await _settle(tester);
  container.read(routerProvider).push(AppRoutes.story(storyId)).ignore();
  await _settle(tester);
  return adapter;
}

Iterable<String> _views(FakeHttpAdapter adapter) =>
    adapter.requests.where((r) => r.path.endsWith('/views')).map((r) => r.path);

void main() {
  testWidgets('moves through the stories, records views and closes', (
    tester,
  ) async {
    final adapter = await _open(tester, 's1');
    expect(find.text('Caption s1'), findsOneWidget);

    await tester.pump(const Duration(seconds: 5));
    await _settle(tester);
    expect(find.text('Caption s2'), findsOneWidget);
    expect(_views(adapter), [
      '/api/v1/stories/s1/views',
      '/api/v1/stories/s2/views',
    ]);

    await tester.pump(const Duration(seconds: 5));
    await _settle(tester);
    expect(find.text('Caption s2'), findsNothing);
  });

  testWidgets('the previous and next zones step through', (tester) async {
    await _open(tester, 's1');
    await tester.tap(find.bySemanticsLabel('Next story'));
    await _settle(tester);
    expect(find.text('Caption s2'), findsOneWidget);
    await tester.tap(find.bySemanticsLabel('Previous story'));
    await _settle(tester);
    expect(find.text('Caption s1'), findsOneWidget);
  });

  testWidgets('another member\'s story can be reported, and waits', (
    tester,
  ) async {
    await _open(tester, 's1');
    await tester.tap(find.byTooltip('Report this story'));
    await _settle(tester);
    expect(find.text('REPORT'), findsOneWidget);
    // The report page holds the story.
    await tester.pump(const Duration(seconds: 6));
    await tester.pageBack();
    await _settle(tester);
    expect(find.text('Caption s1'), findsOneWidget);
  });

  testWidgets('the owner records no view and has nothing to report', (
    tester,
  ) async {
    final adapter = await _open(tester, 'm1');
    expect(find.text('Caption m1'), findsOneWidget);
    expect(_views(adapter), isEmpty);
    expect(find.byTooltip('Report this story'), findsNothing);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('a long story fits a small phone with large text ($language)', (
      tester,
    ) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.5;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await _open(
        tester,
        'long',
        language: language,
        size: const Size(320, 640),
      );
      expect(find.textContaining('A long caption.'), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  }

  testWidgets('a story that is gone says so, in Arabic too', (tester) async {
    await _open(tester, 'old', language: 'ar');
    expect(find.text('لم تعد هذه القصة متاحة'), findsOneWidget);
  });
}
