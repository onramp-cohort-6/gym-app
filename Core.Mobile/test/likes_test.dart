import 'dart:async';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/like_button.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/theme/app_theme.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

/// Answers each like call with the state the server would have after it, and
/// can hold the answers back or fail them.
class _LikeServer extends FakeHttpAdapter {
  _LikeServer({this.count = 5, this.fail = false})
    : super((_) => throw UnimplementedError());

  int count;
  bool liked = false;
  bool fail;

  /// Answers wait for the matching completer, one per call, in order.
  final holds = <Completer<void>>[];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);
    if (holds.isNotEmpty) await holds.removeAt(0).future;
    if (fail) return jsonBody(500, {'status': false, 'code': 'X'});
    final wants = options.method == 'PUT';
    if (wants != liked) {
      liked = wants;
      count += wants ? 1 : -1;
    }
    return jsonBody(200, ok({'id': 'p1', 'liked': liked, 'likeCount': count}));
  }
}

ProviderContainer _container(_LikeServer server) {
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => 'en',
          adapter: server,
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  return container;
}

List<String> _calls(_LikeServer server) => [
  for (final r in server.requests) '${r.method} ${r.path}',
];

void main() {
  test(
    'the like routes set and clear the like on posts and comments',
    () async {
      final server = _LikeServer();
      final api = _container(server).read(socialApiProvider);

      final liked = await api.setPostLike('p1', liked: true);
      await api.setPostLike('p1', liked: false);
      await api.setCommentLike('c1', liked: true);
      await api.setCommentLike('c1', liked: false);

      expect((liked.liked, liked.likeCount), (true, 6));
      expect(_calls(server), [
        'PUT /api/v1/posts/p1/like',
        'DELETE /api/v1/posts/p1/like',
        'PUT /api/v1/comments/c1/like',
        'DELETE /api/v1/comments/c1/like',
      ]);
    },
  );

  test(
    'a tap shows the like at once and the server count replaces it',
    () async {
      final server = _LikeServer()..holds.add(Completer());
      final container = _container(server);
      final likes = container.read(likesProvider.notifier);

      final done = likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);
      var view = LikesNotifier.view(
        container.read(likesProvider),
        LikeKind.post,
        'p1',
        liked: false,
        count: 5,
      );
      expect((view.liked, view.count), (true, 6));

      server.count = 9; // others liked meanwhile
      server.holds.single.complete();
      expect(await done, isNull);
      view = LikesNotifier.view(
        container.read(likesProvider),
        LikeKind.post,
        'p1',
        liked: false,
        count: 5,
      );
      expect((view.liked, view.count), (true, 10));
    },
  );

  test('a double tap sends one call at a time and counts once', () async {
    final hold = Completer<void>();
    final server = _LikeServer()..holds.add(hold);
    final container = _container(server);
    final likes = container.read(likesProvider.notifier);

    final first = likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);
    final second = likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);
    expect(await second, isNull);
    await pumpEventQueue();
    // Only the first call is on its way; the second tap waits.
    expect(_calls(server), ['PUT /api/v1/posts/p1/like']);

    hold.complete();
    expect(await first, isNull);

    expect(_calls(server), [
      'PUT /api/v1/posts/p1/like',
      'DELETE /api/v1/posts/p1/like',
    ]);
    final view = LikesNotifier.view(
      container.read(likesProvider),
      LikeKind.post,
      'p1',
      liked: false,
      count: 5,
    );
    expect((view.liked, view.count), (false, 5));
    expect(server.count, 5);
  });

  test('a failed call puts the like back and returns the failure', () async {
    final server = _LikeServer(fail: true);
    final container = _container(server);

    final failure = await container
        .read(likesProvider.notifier)
        .toggle(LikeKind.comment, 'c1', liked: true, count: 2);

    expect(failure, isA<ApiException>());
    final view = LikesNotifier.view(
      container.read(likesProvider),
      LikeKind.comment,
      'c1',
      liked: true,
      count: 2,
    );
    expect((view.liked, view.count), (true, 2));
  });

  test('a read with other values replaces the saved like', () async {
    final server = _LikeServer();
    final container = _container(server);
    final likes = container.read(likesProvider.notifier);
    await likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);

    likes.record(LikeKind.post, [(id: 'p1', liked: false, count: 8)]);

    final view = LikesNotifier.view(
      container.read(likesProvider),
      LikeKind.post,
      'p1',
      liked: false,
      count: 8,
    );
    expect((view.liked, view.count), (false, 8));
  });

  test('a like made where the count differs shows on the other card', () async {
    final server = _LikeServer(count: 6);
    final container = _container(server);
    final likes = container.read(likesProvider.notifier);
    // The detail read 6 likes, the feed card still holds the old 4.
    likes.record(LikeKind.post, [(id: 'p1', liked: false, count: 6)]);
    await likes.toggle(LikeKind.post, 'p1', liked: false, count: 6);

    final card = LikesNotifier.view(
      container.read(likesProvider),
      LikeKind.post,
      'p1',
      liked: false,
      count: 4,
    );
    expect((card.liked, card.count), (true, 7));
  });

  test(
    'a comment read again shows the server state, not the saved like',
    () async {
      final server = _LikeServer(count: 3);
      final container = _container(server);
      final likes = container.read(likesProvider.notifier);
      await likes.toggle(LikeKind.comment, 'c1', liked: false, count: 3);
      final liked = LikesNotifier.view(
        container.read(likesProvider),
        LikeKind.comment,
        'c1',
        liked: false,
        count: 3,
      );
      expect((liked.liked, liked.count), (true, 4));

      // Unliked on another device; reopening the post reads 3, not liked.
      likes.record(LikeKind.comment, [(id: 'c1', liked: false, count: 3)]);

      final shown = LikesNotifier.view(
        container.read(likesProvider),
        LikeKind.comment,
        'c1',
        liked: false,
        count: 3,
      );
      expect((shown.liked, shown.count), (false, 3));
    },
  );

  LikeView view(
    ProviderContainer c, {
    required bool liked,
    required int count,
  }) => LikesNotifier.view(
    c.read(likesProvider),
    LikeKind.post,
    'p1',
    liked: liked,
    count: count,
  );

  test(
    'a post read again shows the server state, not the saved like',
    () async {
      final server = _LikeServer();
      final container = _container(server);
      final likes = container.read(likesProvider.notifier);
      await likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);
      expect((view(container, liked: false, count: 5).liked), isTrue);

      // Unliked on another device; the refresh brings the old values again.
      likes.record(LikeKind.post, [(id: 'p1', liked: false, count: 5)]);

      final shown = view(container, liked: false, count: 5);
      expect((shown.liked, shown.count), (false, 5));
    },
  );

  test('a read keeps a like that is still being sent', () async {
    final hold = Completer<void>();
    final server = _LikeServer()..holds.add(hold);
    final container = _container(server);
    final likes = container.read(likesProvider.notifier);
    final sending = likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);

    likes.record(LikeKind.post, [(id: 'p1', liked: false, count: 5)]);
    expect(view(container, liked: false, count: 5).liked, isTrue);

    hold.complete();
    await sending;
  });

  test('a tap after a refresh in mid-call waits for the call', () async {
    final hold = Completer<void>();
    final server = _LikeServer()..holds.add(hold);
    final container = _container(server);
    final likes = container.read(likesProvider.notifier);
    final first = likes.toggle(LikeKind.post, 'p1', liked: false, count: 5);
    await pumpEventQueue();

    // A refresh brought other values while the call is on its way.
    final second = likes.toggle(LikeKind.post, 'p1', liked: false, count: 7);
    expect(await second, isNull);
    await pumpEventQueue();
    expect(_calls(server), ['PUT /api/v1/posts/p1/like']);

    hold.complete();
    await first;
    expect(_calls(server).length, lessThanOrEqualTo(2));
    expect(_calls(server).first, 'PUT /api/v1/posts/p1/like');
  });

  test('a gym switch drops the saved likes, also in mid-call', () async {
    final hold = Completer<void>();
    final server = _LikeServer()..holds.add(hold);
    final container = _container(server);
    final sending = container
        .read(likesProvider.notifier)
        .toggle(LikeKind.post, 'p1', liked: false, count: 5);
    await pumpEventQueue();

    container.read(activeGymIdProvider.notifier).set('g2');
    expect(container.read(likesProvider), isEmpty);

    hold.complete();
    expect(await sending, isNull);
    expect(container.read(likesProvider), isEmpty);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('the heart fills and counts on tap, in $language', (
      tester,
    ) async {
      final server = _LikeServer(count: 41);
      final container = _container(server);
      final locale = Locale(language);
      await tester.pumpWidget(
        UncontrolledProviderScope(
          container: container,
          child: MaterialApp(
            theme: buildAppTheme(locale),
            locale: locale,
            supportedLocales: AppLocalizations.supportedLocales,
            localizationsDelegates: const [
              AppLocalizations.delegate,
              ...GlobalMaterialLocalizations.delegates,
            ],
            home: const Scaffold(
              body: Center(
                child: LikeButton(
                  kind: LikeKind.post,
                  id: 'p1',
                  liked: false,
                  count: 41,
                ),
              ),
            ),
          ),
        ),
      );
      expect(find.text('41'), findsOneWidget);

      await tester.tap(find.byType(LikeButton));
      await tester.pump();
      // Western digits, one more like, before the server has answered.
      expect(find.text('42'), findsOneWidget);
      await tester.pumpAndSettle();

      expect(server.requests.single.method, 'PUT');
      expect(find.text('42'), findsOneWidget);
      expect(
        tester.getSize(find.byType(LikeButton)).height,
        greaterThanOrEqualTo(48),
      );
    });
  }
}
