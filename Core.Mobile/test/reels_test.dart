import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/post_detail/post_detail_page.dart';
import 'package:gymhive/features/reels/reels_player.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'feature_switches_test.dart' show policy;
import 'post_detail_test.dart' show profile;
import 'support/fake_http.dart';

Map<String, Object?> _reel(String id, {String author = 'u2'}) => {
  'id': id,
  'type': 'Reel',
  'author': {'userId': author, 'displayName': 'Coach $id', 'avatarUrl': null},
  'caption': 'Caption $id',
  'mediaAssetId': null,
  'mediaUrl': 'https://cdn.test/$id.mp4',
  'thumbnailUrl': null,
  'mediaWidth': 1080,
  'mediaHeight': 1920,
  'status': 'Published',
  'createdAt': '21122026 08:00:00',
  'expiresAt': null,
  'likeCount': 7,
  'commentCount': 2,
  'viewCount': 4321,
  'likedByMe': false,
};

/// Reels p1 (tapped), p2 and p3 (two pages, p1 repeated in the first).
class _Server {
  Set<String> off = {};

  /// Paths that answer this error until cleared.
  final fail = <String, (int, String)>{};

  late final adapter = FakeHttpAdapter(_respond);

  ResponseBody _respond(RequestOptions r) {
    final path = r.path;
    final error = fail[path];
    if (error != null) {
      return jsonBody(error.$1, {'status': false, 'code': error.$2});
    }
    if (path == '/api/v1/me/policy') return jsonBody(200, ok(policy(off: off)));
    if (path == '/api/v1/me/profile') {
      return jsonBody(200, ok(profile()));
    }
    if (path == '/api/v1/reels') {
      final first = r.queryParameters['cursor'] == null;
      return jsonBody(
        200,
        ok({
          'items': first
              ? [_reel('p1'), _reel('p2')]
              : [_reel('p3', author: 'u1')],
          'nextCursor': first ? 'next' : null,
        }),
      );
    }
    final post = RegExp(r'^/api/v1/posts/(\w+)$').firstMatch(path);
    if (post != null) return jsonBody(200, ok(_reel(post.group(1)!)));
    return jsonBody(501, {'status': false, 'code': 'Stub.Disabled'});
  }
}

class _FakePlayer implements ReelPlayer {
  _FakePlayer(this.id, {required this.isBroken});

  final String id;
  final bool isBroken;
  var isPlaying = false;
  var isDisposed = false;

  @override
  Future<void> initialize() async {
    if (isBroken) throw Exception('cannot load');
  }

  @override
  Future<void> play() async => isPlaying = true;

  @override
  Future<void> pause() async => isPlaying = false;

  @override
  Widget get view => SizedBox.expand(key: ValueKey('video-$id'));

  @override
  void dispose() => isDisposed = true;
}

void main() {
  late _Server server;
  late List<_FakePlayer> players;
  late Set<String> broken;

  setUp(() {
    server = _Server();
    players = [];
    broken = {};
  });

  List<String> playing() => [
    for (final p in players)
      if (p.isPlaying && !p.isDisposed) p.id,
  ];

  Future<ProviderContainer> open(WidgetTester tester) async {
    tester.view.physicalSize = const Size(400, 800);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final container = ProviderContainer(
      overrides: [
        dioProvider.overrideWithValue(
          createApiDio(
            baseUrl: 'http://api.test',
            tokens: InMemoryTokenProvider()..set('member-token'),
            language: () => 'en',
            adapter: server.adapter,
          ),
        ),
        reelPlayerProvider.overrideWithValue((url) {
          final id = url.pathSegments.last.split('.').first;
          final player = _FakePlayer(id, isBroken: broken.contains(id));
          players.add(player);
          return player;
        }),
      ],
    );
    addTearDown(container.dispose);
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).push(AppRoutes.reel('p1'));
    await tester.pumpAndSettle();
    return container;
  }

  Future<void> swipeUp(WidgetTester tester) async {
    await tester.fling(find.byType(PageView), const Offset(0, -500), 2000);
    await tester.pumpAndSettle();
  }

  testWidgets('starts on the tapped reel, plays only it and pages on', (
    tester,
  ) async {
    await open(tester);
    expect(find.text('Caption p1'), findsOneWidget);
    expect(playing(), ['p1']);
    expect(find.text('7'), findsOneWidget);
    expect(find.textContaining(RegExp('4321|4.3K|Share|Follow')), findsNothing);
    await swipeUp(tester);
    expect(find.text('Caption p2'), findsOneWidget);
    expect(playing(), ['p2']);
    expect(find.byTooltip('Report reel'), findsOneWidget);
    await swipeUp(tester);
    expect(find.text('Caption p3'), findsOneWidget);
    expect(playing(), ['p3']);
    expect(players.first.isDisposed, isTrue);
    expect(find.byTooltip('Report reel'), findsNothing);
    await swipeUp(tester);
    expect(find.text('Caption p3'), findsOneWidget);
    final paths = server.adapter.requests.map((r) => r.path);
    expect(paths.where((p) => p == '/api/v1/reels'), hasLength(2));
  });

  testWidgets('a tap pauses; background and a covering page pause too', (
    tester,
  ) async {
    final c = await open(tester);
    await tester.tapAt(const Offset(200, 300));
    await tester.pumpAndSettle();
    expect(playing(), isEmpty);
    await tester.tapAt(const Offset(200, 300));
    await tester.pumpAndSettle();
    expect(playing(), ['p1']);

    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.inactive);
    await tester.pumpAndSettle();
    expect(playing(), isEmpty);
    tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
    await tester.pumpAndSettle();
    expect(playing(), ['p1']);

    // The comments cover the viewer; back returns to the same reel.
    await tester.tap(find.bySemanticsLabel('2 comments'));
    await tester.pumpAndSettle();
    expect(find.byType(PostDetailPage), findsOneWidget);
    expect(playing(), isEmpty);
    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    expect(playing(), ['p1']);

    await tester.tap(find.byTooltip('Report reel'));
    await tester.pumpAndSettle();
    expect(c.read(routerProvider).state.uri.path, AppRoutes.report);
    expect(playing(), isEmpty);

    // The social switch turning off leaves the viewer.
    server.off = {FeatureKeys.social};
    c.read(activeGymIdProvider.notifier).set('g2');
    await tester.pumpAndSettle();
    expect(c.read(routerProvider).state.uri.path, AppRoutes.home);
  });

  testWidgets('a reel, a video and a next page that fail can be retried', (
    tester,
  ) async {
    Future<void> tryAgain() async {
      await tester.tap(find.text('Try again'));
      await tester.pumpAndSettle();
    }

    server.fail['/api/v1/posts/p1'] = (500, 'X');
    server.fail['/api/v1/reels'] = (500, 'X');
    broken.add('p1');
    await open(tester);
    server.fail.remove('/api/v1/posts/p1');
    await tryAgain();
    expect(find.text('This video could not be played.'), findsOneWidget);
    broken.clear();
    await tryAgain();
    expect(playing(), ['p1']);
    await swipeUp(tester);
    expect(find.text('Could not load more reels.'), findsOneWidget);
    server.fail.clear();
    await tryAgain();
    expect(find.text('Caption p2'), findsOneWidget);
  });

  for (final (status, code, title) in [
    (404, 'Post.NotFound', 'Reel not available'),
    (501, 'Stub.Disabled', 'Coming soon'),
  ]) {
    testWidgets('$code shows "$title" and loads no video', (tester) async {
      server.fail['/api/v1/posts/p1'] = (status, code);
      await open(tester);
      expect(find.text(title), findsOneWidget);
      expect(players, isEmpty);
    });
  }
}
