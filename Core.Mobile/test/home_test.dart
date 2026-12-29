import 'dart:async';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/home/home_models.dart';
import 'package:gymhive/features/home/sections/feed_list.dart';
import 'package:gymhive/features/home/sections/post_image.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _post(
  String id, {
  String type = 'Post',
  String? caption,
  bool hasImage = false,
  int? width,
  int? height,
}) => {
  'id': id,
  'type': type,
  'author': {'userId': 'u1', 'displayName': 'Omar Khalil', 'avatarUrl': null},
  'caption': caption ?? 'Post $id',
  'mediaAssetId': null,
  'mediaUrl': hasImage ? 'https://cdn.example.com/$id.jpg' : null,
  'thumbnailUrl': hasImage ? 'https://cdn.example.com/$id-t.jpg' : null,
  'mediaWidth': width,
  'mediaHeight': height,
  'status': 'Published',
  'createdAt': '21122026 08:00:00',
  'expiresAt': null,
  'likeCount': 1234,
  'commentCount': 1,
  'viewCount': 0,
  'likedByMe': false,
};

ResponseBody _page(List<Object?> items, {String? next}) =>
    jsonBody(200, ok({'items': items, 'nextCursor': next}));

ResponseBody _offline(RequestOptions request) => throw DioException(
  requestOptions: request,
  type: DioExceptionType.connectionError,
);

/// Lets a test hold back the answer to one request.
class _HeldAdapter extends FakeHttpAdapter {
  _HeldAdapter(super.respond);

  Completer<void>? hold;

  List<RequestOptions> get feedRequests =>
      requests.where((r) => r.path == '/api/v1/feed').toList();

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final answer = await super.fetch(options, requestStream, cancelFuture);
    await hold?.future;
    return answer;
  }
}

Future<(ProviderContainer, _HeldAdapter)> _open(
  WidgetTester tester,
  ResponseBody Function(RequestOptions request) respond, {
  ResponseBody Function()? stories,
  String language = 'en',
  Size size = const Size(400, 800),
  bool isHeld = false,
}) async {
  tester.view.physicalSize = size;
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = _HeldAdapter(
    (request) => request.path == '/api/v1/stories'
        ? stories?.call() ?? _storyGroups([])
        : respond(request),
  );
  if (isHeld) adapter.hold = Completer();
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
  // A spinner or a skeleton never settles.
  await (isHeld ? tester.pump() : tester.pumpAndSettle());
  return (container, adapter);
}

String? _cursor(RequestOptions request) =>
    request.queryParameters['cursor'] as String?;

ResponseBody _storyGroups(List<Object?> groups) =>
    jsonBody(200, ok({'items': groups}));

/// One author with stories; true in [seen] marks a story as seen.
Map<String, Object?> _author(String name, List<bool> seen) => {
  'author': {'userId': name, 'displayName': '$name Khalil', 'avatarUrl': null},
  'hasUnseen': seen.contains(false),
  'stories': [
    for (final (i, isSeen) in seen.indexed)
      {
        'id': '$name-$i',
        'mediaUrl': null,
        'caption': null,
        'createdAt': '21122026 08:00:00',
        'expiresAt': '22122026 08:00:00',
        'seen': isSeen,
      },
  ],
};

final _list = find
    .descendant(of: find.byType(FeedList), matching: find.byType(Scrollable))
    .first;

Future<void> _scrollTo(WidgetTester tester, String text) =>
    tester.scrollUntilVisible(find.text(text), 300, scrollable: _list);

List<Object?> _posts(int from, int to) => [
  for (var i = from; i <= to; i++) _post('$i'),
];

void main() {
  testWidgets('scrolling adds the next page once, without repeated posts', (
    tester,
  ) async {
    final (_, adapter) = await _open(
      tester,
      (request) => _cursor(request) == null
          ? _page(_posts(1, 12), next: 'c2')
          // Post 12 comes again: a new post moved the pages by one.
          : _page(_posts(12, 15)),
    );
    expect(adapter.feedRequests, hasLength(1));

    await _scrollTo(tester, 'Post 15');
    await tester.drag(_list, const Offset(0, -2000));
    await tester.pumpAndSettle();

    expect(adapter.feedRequests.map(_cursor), [null, 'c2']);
    expect(find.byType(CircularProgressIndicator), findsNothing);
    // From the end back to post 12: it is there once.
    await tester.scrollUntilVisible(
      find.text('Post 11'),
      -100,
      scrollable: _list,
    );
    expect(find.text('Post 12'), findsOneWidget);
  });

  testWidgets('a first page that does not fill the screen loads the next', (
    tester,
  ) async {
    final (_, adapter) = await _open(
      tester,
      (request) => _cursor(request) == null
          ? _page([_post('1')], next: 'c2')
          : _page([_post('2')]),
    );

    expect(find.text('Post 2'), findsOneWidget);
    expect(adapter.feedRequests, hasLength(2));
  });

  testWidgets('no second page request while one runs', (tester) async {
    final (_, adapter) = await _open(
      tester,
      (request) => _cursor(request) == null
          ? _page(_posts(1, 12), next: 'c2')
          : _page(_posts(13, 14)),
    );
    adapter.hold = Completer();

    for (var i = 0; i < 6; i++) {
      await tester.drag(_list, const Offset(0, -600));
      await tester.pump(const Duration(milliseconds: 100));
    }
    expect(adapter.feedRequests, hasLength(2));
    expect(find.byType(CircularProgressIndicator), findsOneWidget);

    adapter.hold!.complete();
    await tester.pumpAndSettle();
    await _scrollTo(tester, 'Post 14');
    expect(adapter.feedRequests, hasLength(2));
  });

  testWidgets('a failed page keeps the posts until "Try again"', (
    tester,
  ) async {
    var fails = true;
    final (_, adapter) = await _open(
      tester,
      (request) => _cursor(request) == null
          ? _page(_posts(1, 6), next: 'c2')
          : fails
          ? _offline(request)
          : _page([_post('7')]),
    );
    await _scrollTo(tester, 'Could not load more posts.');
    final asked = adapter.feedRequests.length;

    await tester.drag(_list, const Offset(0, 300));
    await tester.drag(_list, const Offset(0, -600));
    await tester.pumpAndSettle();
    expect(
      adapter.feedRequests,
      hasLength(asked),
      reason: 'no retry by itself',
    );
    expect(find.text('Post 6'), findsOneWidget);

    fails = false;
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    await _scrollTo(tester, 'Post 7');
    expect(find.text('Could not load more posts.'), findsNothing);
  });

  testWidgets('a gym switch reloads and drops the old gym\'s late page', (
    tester,
  ) async {
    var gym = 'old';
    final (container, adapter) = await _open(tester, (request) {
      if (_cursor(request) != null) return _page([_post('late')]);
      return gym == 'old'
          ? _page(_posts(1, 12), next: 'c2')
          : _page([_post('new gym')]);
    });
    final hold = adapter.hold = Completer();
    await tester.drag(_list, const Offset(0, -3000));
    await tester.pump(const Duration(milliseconds: 100));
    expect(_cursor(adapter.feedRequests.last), 'c2');

    gym = 'new';
    container.read(activeGymIdProvider.notifier).set('g2');
    await tester.pump();
    expect(find.byType(AppSkeletonCard), findsWidgets);
    expect(find.textContaining('Post '), findsNothing);

    hold.complete();
    await tester.pumpAndSettle();
    expect(find.text('Post new gym'), findsOneWidget);
    expect(find.text('Post late'), findsNothing);
  });

  testWidgets('pulling down starts again from the first page', (tester) async {
    var first = 'before';
    await _open(tester, (_) => _page([_post(first)]));

    first = 'after';
    await tester.drag(find.text('Post before'), const Offset(0, 400));
    await tester.pumpAndSettle();

    expect(find.text('Post after'), findsOneWidget);
    expect(find.text('Post before'), findsNothing);
  });

  test('the image shape follows the size, within limits', () {
    expect(postAspectRatio(1080, 1080), 1);
    expect(postAspectRatio(1080, 1440), 3 / 4);
    expect(postAspectRatio(1080, 1920), 3 / 4);
    expect(postAspectRatio(3000, 1000), 1.91);
    expect(postAspectRatio(null, 1440), 1);
    expect(postAspectRatio(1080, 0), 1);
  });

  testWidgets('the image place is kept when the image fails', (tester) async {
    await _open(
      tester,
      (_) => _page([_post('1', hasImage: true, width: 1080, height: 1440)]),
    );

    final size = tester.getSize(find.byType(PostImage));
    expect(size.height, closeTo(size.width * 4 / 3, 0.5));
    expect(tester.takeException(), isNull);
  });

  testWidgets('a post without image or text leaves no gap', (tester) async {
    await _open(tester, (_) => _page([_post('1', caption: '')]));

    expect(find.byType(PostImage), findsNothing);
    expect(find.text(''), findsNothing);
    expect(find.text('1.23K'), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('1234 likes')), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('1 comment')), findsOneWidget);
  });

  testWidgets('a post and a reel open their own page', (tester) async {
    final (container, _) = await _open(
      tester,
      (_) => _page([_post('1'), _post('2', type: 'Reel', hasImage: true)]),
    );
    final router = container.read(routerProvider);

    await tester.tap(find.text('Post 1'));
    await tester.pumpAndSettle();
    expect(router.state.uri.path, AppRoutes.post('1'));
    await tester.pageBack();
    await tester.pumpAndSettle();

    await tester.tap(find.bySemanticsLabel(RegExp('Reel')).last);
    await tester.pumpAndSettle();
    expect(router.state.uri.path, AppRoutes.reel('2'));
  });

  testWidgets('says when there are no posts', (tester) async {
    await _open(tester, (_) => _page([]));
    expect(find.text('No posts yet'), findsOneWidget);
  });

  testWidgets('offline and failed feeds offer "Try again"', (tester) async {
    var respond = _offline;
    await _open(tester, (request) => respond(request));
    expect(find.text('You are offline'), findsOneWidget);

    respond = (_) => jsonBody(500, null);
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(find.text('Something went wrong'), findsOneWidget);

    respond = (_) => _page([_post('1')]);
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(find.text('Post 1'), findsOneWidget);
  });

  testWidgets('stories keep the API order and say which are new', (
    tester,
  ) async {
    await _open(
      tester,
      (_) => _page([_post('1')]),
      stories: () => _storyGroups([
        _author('Sara', [false]),
        _author('Adam', [true]),
      ]),
    );

    final sara = find.bySemanticsLabel('Sara Khalil, new story');
    final adam = find.bySemanticsLabel('Adam Khalil, story already seen');
    // Hidden until stories can be posted (#648).
    expect(find.text('Your story'), findsNothing);
    expect(tester.getCenter(sara).dx, lessThan(tester.getCenter(adam).dx));
    expect(
      tester.getCenter(sara).dy,
      lessThan(tester.getCenter(find.text('Post 1')).dy),
    );
  });

  testWidgets('a story opens at the first unseen one, else at the first', (
    tester,
  ) async {
    final (container, _) = await _open(
      tester,
      (_) => _page([]),
      stories: () => _storyGroups([
        _author('Sara', [true, false, false]),
        _author('Adam', [true, true]),
      ]),
    );
    final router = container.read(routerProvider);

    for (final (name, path) in [
      ('Sara', AppRoutes.story('Sara-1')),
      ('Adam', AppRoutes.story('Adam-0')),
      ('Share a workout win or club update...', AppRoutes.createContent),
      ('Post', AppRoutes.createContent),
    ]) {
      await tester.tap(find.text(name));
      await tester.pumpAndSettle();
      expect(router.state.uri.path, path);
      router.pop();
      await tester.pumpAndSettle();
    }
  });

  testWidgets('failed stories leave the feed; a pull reads both again', (
    tester,
  ) async {
    var fails = true;
    final (_, adapter) = await _open(
      tester,
      (_) => _page([_post('1')]),
      stories: () => fails
          ? jsonBody(500, null)
          : _storyGroups([
              _author('Sara', [false]),
            ]),
    );
    expect(find.text('Post 1'), findsOneWidget);
    expect(find.text('Post'), findsOneWidget);
    expect(find.text('Try again'), findsNothing);

    fails = false;
    await tester.drag(find.text('Post 1'), const Offset(0, 400));
    await tester.pumpAndSettle();
    expect(find.text('Sara'), findsOneWidget);
    expect(adapter.feedRequests, hasLength(2));
  });

  testWidgets('scrolling the stories does not ask for more posts', (
    tester,
  ) async {
    final (_, adapter) = await _open(
      tester,
      (_) => _page(_posts(1, 30), next: 'c2'),
      stories: () => _storyGroups([
        for (var i = 0; i < 12; i++) _author('Member$i', [false]),
      ]),
    );

    await tester.drag(find.text('Member2'), const Offset(-900, 0));
    await tester.pumpAndSettle();
    expect(find.text('Member11').hitTestable(), findsOneWidget);
    expect(adapter.feedRequests, hasLength(1));
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits a small phone with large text ($language)', (
      tester,
    ) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.5;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await _open(
        tester,
        (request) => _cursor(request) == null
            ? _page([
                _post('1', hasImage: true, width: 1080, height: 1080),
              ], next: 'c2')
            : _offline(request),
        stories: () => _storyGroups([
          _author('Abdelrahman', [false]),
        ]),
        language: language,
        size: const Size(320, 640),
      );
      await tester.drag(_list, const Offset(0, -800));
      await tester.pumpAndSettle();

      expect(tester.takeException(), isNull);
      expect(
        find.text(language == 'ar' ? 'إعادة المحاولة' : 'Try again'),
        findsOneWidget,
      );
    });
  }

  for (final language in ['en', 'ar']) {
    final l10n = lookupAppLocalizations(Locale(language));
    final states =
        <String, (ResponseBody Function(RequestOptions), Finder Function())>{
          'loading': (
            (_) => _page([]),
            () => find.byType(AppSkeletonCard).first,
          ),
          'empty': ((_) => _page([]), () => find.text(l10n.homeEmptyTitle)),
          'offline': (_offline, () => find.text(l10n.offlineTitle)),
          '500': ((_) => jsonBody(500, null), () => find.text(l10n.errorTitle)),
          '403': (
            (_) => jsonBody(403, null),
            () => find.text(l10n.permissionTitle),
          ),
        };

    for (final MapEntry(key: state, value: (respond, shown))
        in states.entries) {
      testWidgets('$state state with large text ($language)', (tester) async {
        tester.platformDispatcher.textScaleFactorTestValue = 1.5;
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
        final (_, adapter) = await _open(
          tester,
          respond,
          language: language,
          size: const Size(320, 640),
          isHeld: state == 'loading',
        );

        expect(tester.takeException(), isNull);
        expect(shown(), findsOneWidget);
        // Trying again cannot give the member access.
        if (state == '403') expect(find.text(l10n.tryAgain), findsNothing);
        adapter.hold?.complete();
        await tester.pumpAndSettle();
      });
    }
  }
}
