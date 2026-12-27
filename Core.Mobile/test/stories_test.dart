import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/stories/stories_providers.dart';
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

ResponseBody _respond(RequestOptions request, {required bool isPartner}) {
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
  if (path == '/api/v1/me/partnerships') {
    return jsonBody(
      200,
      ok({
        'items': [
          if (isPartner)
            for (final userId in [_other, 'u2'])
              {
                'id': 'pt-$userId',
                'partner': {
                  'userId': userId,
                  'displayName': 'User $userId',
                  'avatarUrl': null,
                },
                'status': 'Active',
                'startedAt': '01122026 08:00:00',
                'endedAt': null,
                'conversationId': 'c-$userId',
              },
        ],
      }),
    );
  }
  if (path == '/api/v1/stories/m1/viewers') {
    return jsonBody(
      200,
      ok({
        'items': [
          {
            'member': {
              'userId': 'u2',
              'displayName': 'Lina Haddad',
              'avatarUrl': null,
            },
            'viewedAt': '24122026 09:00:00',
          },
        ],
        'nextCursor': null,
      }),
    );
  }
  if (path == '/api/v1/conversations/c-u1/messages') {
    return jsonBody(
      200,
      ok({
        'id': 'msg1',
        'senderUserId': _mine,
        'senderName': 'Sam Haddad',
        'senderAvatarUrl': null,
        'body': 'Nice lift',
        'status': 'Sent',
        'sentAt': '24122026 09:00:00',
        'replyToStory': null,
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
  bool isPartner = true,
  bool storyReplies = false,
  String language = 'en',
  Size size = const Size(400, 800),
}) async {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(
    (request) => _respond(request, isPartner: isPartner),
  );
  final container = ProviderContainer(
    overrides: [
      if (storyReplies) storyRepliesEnabledProvider.overrideWithValue(true),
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
    expect(find.text('Viewers'), findsNothing);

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

  testWidgets('a reply goes to the partner chat and names the story', (
    tester,
  ) async {
    final adapter = await _open(tester, 's1', storyReplies: true);
    await tester.enterText(find.byType(TextField), 'Nice lift');
    await _settle(tester);
    // Writing holds the story.
    await tester.pump(const Duration(seconds: 6));
    expect(find.text('Caption s1'), findsOneWidget);

    await tester.tap(find.byTooltip('Send reply'));
    await _settle(tester);
    final sent = adapter.requests.singleWhere(
      (r) => r.path == '/api/v1/conversations/c-u1/messages',
    );
    expect(sent.data.toString(), contains('s1'));
    expect(find.text('Reply sent'), findsOneWidget);
  });

  testWidgets('with replies off there is no reply bar and no lookup', (
    tester,
  ) async {
    final adapter = await _open(tester, 's1');
    expect(find.text('Caption s1'), findsOneWidget);
    expect(find.byType(TextField), findsNothing);
    expect(
      adapter.requests.where((r) => r.path == '/api/v1/me/partnerships'),
      isEmpty,
    );
  });

  testWidgets('no reply without a partnership', (tester) async {
    await _open(tester, 's1', isPartner: false, storyReplies: true);
    expect(find.text('Caption s1'), findsOneWidget);
    expect(find.byType(TextField), findsNothing);
  });

  testWidgets('the owner sees who viewed, and the story waits', (tester) async {
    await _open(tester, 'm1', storyReplies: true);
    expect(find.byType(TextField), findsNothing);
    await tester.tap(find.text('Viewers'));
    await _settle(tester);
    expect(find.text('Lina Haddad'), findsOneWidget);
    // The sheet holds the story.
    await tester.pump(const Duration(seconds: 6));
    expect(find.text('Lina Haddad'), findsOneWidget);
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
        storyReplies: true,
        language: language,
        size: const Size(320, 640),
      );
      expect(find.textContaining('A long caption.'), findsOneWidget);
      expect(tester.takeException(), isNull);

      // The reply bar stays above the keyboard.
      await tester.showKeyboard(find.byType(TextField));
      tester.view.viewInsets = const FakeViewPadding(bottom: 300);
      addTearDown(tester.view.resetViewInsets);
      await _settle(tester);
      // The times and caption make room for the reply bar.
      expect(find.textContaining('A long caption.'), findsNothing);
      expect(tester.takeException(), isNull);
    });
  }

  testWidgets('a story that is gone says so, in Arabic too', (tester) async {
    await _open(tester, 'old', language: 'ar');
    expect(find.text('لم تعد هذه القصة متاحة'), findsOneWidget);
  });
}
