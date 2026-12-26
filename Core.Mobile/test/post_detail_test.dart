import 'dart:async';
import 'dart:convert';

import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feed_revision_provider.dart';
import 'package:gymhive/app/like_button.dart';
import 'package:gymhive/app/likes_provider.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/features/post_detail/post_detail_providers.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _post({
  String status = 'Published',
  String author = 'u1',
}) => {
  'id': 'p1',
  'type': 'Post',
  'author': {'userId': author, 'displayName': 'Omar Khalil', 'avatarUrl': null},
  'caption': 'Deadlift day',
  'mediaAssetId': null,
  'mediaUrl': null,
  'thumbnailUrl': null,
  'mediaWidth': null,
  'mediaHeight': null,
  'status': status,
  'createdAt': '21122026 08:00:00',
  'expiresAt': null,
  'likeCount': 4,
  'commentCount': 2,
  'viewCount': 0,
  'likedByMe': false,
};

Map<String, Object?> _comment(
  String id,
  String body, {
  String? parent,
  int replies = 0,
  String author = 'u2',
  String status = 'Published',
}) => {
  'id': id,
  'postId': 'p1',
  'parentCommentId': parent,
  'author': {'userId': author, 'displayName': 'Author $id', 'avatarUrl': null},
  'body': body,
  'status': status,
  'createdAt': '21122026 09:00:00',
  'likeCount': 3,
  'replyCount': replies,
  'likedByMe': false,
};

Map<String, Object?> _profile() => {
  'userId': 'u1',
  'firstName': 'Omar',
  'lastName': 'Khalil',
  'displayName': 'Omar Khalil',
  'avatarUrl': null,
  'username': null,
  'memberNumber': null,
  'bio': null,
  'goals': null,
  'experienceLevel': null,
  'preferredTimes': <Object?>[],
  'dateOfBirth': null,
  'gender': null,
  'levelName': 'Rookie',
  'lookingForPartner': false,
  'showOnLeaderboard': true,
  'pushEnabled': true,
  'inAppEnabled': true,
};

ResponseBody _page(List<Object?> items, {String? next}) =>
    jsonBody(200, ok({'items': items, 'nextCursor': next}));

/// The JSON body of a request.
Map<String, Object?> _sent(RequestOptions r) {
  final data = r.data;
  return (data is String ? jsonDecode(data) : data) as Map<String, Object?>;
}

/// Plays the server for one post.
class _Server {
  var post = _post();
  var comments = <Map<String, Object?>>[
    _comment('c1', 'Great lift', replies: 1),
    _comment('c2', 'Nice', author: 'u1'),
  ];
  final replies = <Map<String, Object?>>[
    _comment('r1', 'Thanks!', parent: 'c1'),
  ];

  /// Ids the member liked (post `p1` or comment ids); reads reflect them.
  final likedIds = <String>{};

  /// Top-level comments per page; null sends them all at once.
  int? pageSize;
  bool postMissing = false;

  /// Holds back the answer to a DELETE until it completes.
  Completer<void>? holdDelete;

  Map<String, Object?> _withLike(Map<String, Object?> item) {
    if (!likedIds.contains(item['id'])) return item;
    return {
      ...item,
      'likedByMe': true,
      'likeCount': (item['likeCount']! as int) + 1,
    };
  }

  ResponseBody respond(RequestOptions r) {
    final path = r.path;
    if (path == '/api/v1/feed' || path == '/api/v1/stories') {
      return path.endsWith('feed')
          ? _page([])
          : jsonBody(200, ok({'items': []}));
    }
    if (path == '/api/v1/me/profile') return jsonBody(200, ok(_profile()));
    if (path == '/api/v1/posts/p1' && r.method == 'GET') {
      return postMissing
          ? jsonBody(404, {'status': false, 'code': 'Post.NotFound'})
          : jsonBody(200, ok(_withLike(post)));
    }
    if (path == '/api/v1/posts/p1/comments') {
      if (r.method == 'POST') {
        final sent = _sent(r);
        final body = sent['body'] as String;
        final parent = sent['parentCommentId'] as String?;
        final added = _comment('new', body, parent: parent, author: 'u1');
        (parent == null ? comments : replies).add(added);
        return jsonBody(200, ok(added));
      }
      final size = pageSize;
      if (size == null) return _page([for (final c in comments) _withLike(c)]);
      final start = int.tryParse('${r.queryParameters['cursor'] ?? 0}')!;
      final end = start + size;
      return _page(
        comments.sublist(start, end > comments.length ? comments.length : end),
        next: end < comments.length ? '$end' : null,
      );
    }
    final repliesOf = RegExp(r'^/api/v1/comments/(\w+)/replies$')
        .firstMatch(path);
    if (repliesOf != null) {
      return _page([
        for (final c in replies)
          if (c['parentCommentId'] == repliesOf.group(1)) c,
      ]);
    }
    final like = RegExp(r'^/api/v1/(posts|comments)/(\w+)/like$')
        .firstMatch(path);
    if (like != null) {
      final liked = r.method == 'PUT';
      if (liked) {
        likedIds.add(like.group(2)!);
      } else {
        likedIds.remove(like.group(2));
      }
      return jsonBody(
        200,
        ok({
          'id': like.group(2),
          'liked': liked,
          'likeCount':
              (like.group(1) == 'posts' ? post['likeCount']! as int : 3) +
              (liked ? 1 : 0),
        }),
      );
    }
    if (path == '/api/v1/posts/p1' && r.method == 'DELETE') {
      return jsonBody(200, ok(null));
    }
    if (path.startsWith('/api/v1/comments/') && r.method == 'DELETE') {
      comments.removeWhere((c) => path.endsWith(c['id'] as String));
      return jsonBody(200, ok(null));
    }
    return jsonBody(404, {'status': false, 'code': 'Unknown'});
  }
}

/// Lets a test hold back the answer to a DELETE.
class _HoldingAdapter extends FakeHttpAdapter {
  _HoldingAdapter(this.server) : super(server.respond);

  final _Server server;

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final answer = await super.fetch(options, requestStream, cancelFuture);
    if (options.method == 'DELETE') await server.holdDelete?.future;
    return answer;
  }
}

Future<(ProviderContainer, FakeHttpAdapter)> _open(
  WidgetTester tester,
  _Server server, {
  String language = 'en',
}) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = _HoldingAdapter(server);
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
  container.read(routerProvider).go(AppRoutes.post('p1'));
  await tester.pumpAndSettle();
  return (container, adapter);
}

void main() {
  testWidgets('a reply to a comment on page 2 shows under it, page 2 stays', (
    tester,
  ) async {
    final server = _Server()
      ..pageSize = 2
      ..comments = [
        _comment('c1', 'First'),
        _comment('c2', 'Second'),
        _comment('c3', 'Third on page two', replies: 1),
      ]
      ..replies.add(_comment('r3', 'Old reply', parent: 'c3'));
    await _open(tester, server);
    expect(find.text('Third on page two'), findsOneWidget);

    await tester.tap(find.text('Reply').last);
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'Brand new reply');
    await tester.pump();
    await tester.tap(find.text('Send'));
    await tester.pumpAndSettle();

    expect(find.text('Third on page two'), findsOneWidget);
    expect(find.text('Old reply'), findsOneWidget);
    expect(find.text('Brand new reply'), findsOneWidget);
    expect(find.text('Replying to Author c3'), findsNothing);
  });

  testWidgets('going back while a post delete runs still clears the feed', (
    tester,
  ) async {
    final server = _Server()..post = _post();
    final (container, adapter) = await _open(tester, server);
    server.holdDelete = Completer();
    final before = container.read(feedRevisionProvider);

    await tester.tap(find.byTooltip('Post options'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Delete post'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Delete post').last);
    await tester.pump();

    // Leave the page before the server answers.
    container.read(routerProvider).go(AppRoutes.home);
    await tester.pumpAndSettle();
    server.holdDelete!.complete();
    await tester.pumpAndSettle();

    expect(adapter.requests.where((r) => r.method == 'DELETE'), hasLength(1));
    expect(tester.takeException(), isNull);
    expect(container.read(feedRevisionProvider), before + 1);
  });

  testWidgets('shows the post, its comments and the reply count', (
    tester,
  ) async {
    await _open(tester, _Server());

    expect(find.text('Deadlift day'), findsOneWidget);
    expect(find.text('Great lift'), findsOneWidget);
    expect(find.text('View 1 reply'), findsOneWidget);
    expect(find.text('Thanks!'), findsNothing);
  });

  testWidgets('opening replies shows them with no Reply button', (
    tester,
  ) async {
    await _open(tester, _Server());

    await tester.tap(find.text('View 1 reply'));
    await tester.pumpAndSettle();

    expect(find.text('Thanks!'), findsOneWidget);
    expect(find.text('Hide replies'), findsOneWidget);
    // Two main comments have Reply; the reply has none.
    expect(find.text('Reply'), findsNWidgets(2));
  });

  testWidgets('a reply is sent to the main comment and shown under it', (
    tester,
  ) async {
    final (_, adapter) = await _open(tester, _Server());

    await tester.tap(find.text('Reply').first);
    await tester.pumpAndSettle();
    expect(find.text('Replying to Author c1'), findsOneWidget);

    await tester.enterText(find.byType(TextField), 'See you there');
    await tester.pump();
    await tester.tap(find.text('Send'));
    await tester.pumpAndSettle();

    final post = adapter.requests.singleWhere(
      (r) => r.method == 'POST' && r.path.endsWith('/comments'),
    );
    expect(_sent(post), {'body': 'See you there', 'parentCommentId': 'c1'});
    expect(find.text('See you there'), findsOneWidget);
    expect(find.text('Replying to Author c1'), findsNothing);
  });

  testWidgets('a new comment has no parent and the box empties', (
    tester,
  ) async {
    final (_, adapter) = await _open(tester, _Server());

    await tester.enterText(find.byType(TextField), 'Beast');
    await tester.pump();
    await tester.tap(find.text('Send'));
    await tester.pumpAndSettle();

    final post = adapter.requests.singleWhere(
      (r) => r.method == 'POST' && r.path.endsWith('/comments'),
    );
    expect(_sent(post)['parentCommentId'], isNull);
    expect(find.text('Beast'), findsOneWidget);
    expect(
      tester.widget<TextField>(find.byType(TextField)).controller!.text,
      '',
    );
  });

  testWidgets('only own comments offer Delete, and it asks first', (
    tester,
  ) async {
    final (_, adapter) = await _open(tester, _Server());

    // c1 is someone else's: report only.
    await tester.tap(find.byTooltip('Comment options').first);
    await tester.pumpAndSettle();
    expect(find.text('Report comment'), findsOneWidget);
    expect(find.text('Delete comment'), findsNothing);
    await tester.tapAt(const Offset(5, 5));
    await tester.pumpAndSettle();

    // c2 is the member's own.
    await tester.tap(find.byTooltip('Comment options').at(1));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Delete comment'));
    await tester.pumpAndSettle();
    expect(adapter.requests.where((r) => r.method == 'DELETE'), isEmpty);
    await tester.tap(find.text('Delete comment').last);
    await tester.pumpAndSettle();

    expect(adapter.requests.where((r) => r.method == 'DELETE'), hasLength(1));
    expect(find.text('Nice'), findsNothing);
  });

  testWidgets('a removed comment shows a notice instead of its text', (
    tester,
  ) async {
    final server = _Server()
      ..comments = [_comment('c1', 'secret', status: 'Hidden')];
    await _open(tester, server);

    expect(find.text('secret'), findsNothing);
    expect(find.text('This comment was removed.'), findsOneWidget);
  });

  testWidgets('the post heart likes the post on the detail page', (
    tester,
  ) async {
    final (container, adapter) = await _open(tester, _Server());
    expect(find.text('4'), findsOneWidget);

    await tester.tap(find.byType(LikeButton).first);
    await tester.pumpAndSettle();

    expect(
      adapter.requests.where(
        (r) => r.method == 'PUT' && r.path == '/api/v1/posts/p1/like',
      ),
      hasLength(1),
    );
    expect(find.text('5'), findsOneWidget);
    expect(container.read(likesProvider)['post:p1']?.liked, isTrue);
  });

  testWidgets('a comment heart likes that comment', (tester) async {
    final (container, adapter) = await _open(tester, _Server());

    await tester.tap(find.byType(LikeButton).at(1));
    await tester.pumpAndSettle();

    expect(
      adapter.requests.where(
        (r) => r.method == 'PUT' && r.path == '/api/v1/comments/c1/like',
      ),
      hasLength(1),
    );
    final entry = container.read(likesProvider)['comment:c1'];
    expect(entry?.liked, isTrue);
    expect(entry?.count, 4);
  });

  testWidgets('a post read again shows what the server says', (tester) async {
    final server = _Server();
    final (container, _) = await _open(tester, server);
    await tester.tap(find.byType(LikeButton).first);
    await tester.pumpAndSettle();
    expect(find.text('5'), findsOneWidget);

    // Unliked on another device; reading the post again brings 4, not liked.
    server.likedIds.remove('p1');
    container.invalidate(postProvider('p1'));
    await tester.pump(const Duration(seconds: 1));
    await tester.pump(const Duration(seconds: 1));

    final entry = container.read(likesProvider)['post:p1'];
    expect(entry?.liked, isFalse);
    expect(entry?.count, 4);
  });

  testWidgets('a comment read again shows what the server says', (
    tester,
  ) async {
    final server = _Server();
    final (container, _) = await _open(tester, server);
    await tester.tap(find.byType(LikeButton).at(1));
    await tester.pumpAndSettle();
    expect(container.read(likesProvider)['comment:c1']?.count, 4);

    server.likedIds.remove('c1');
    container.invalidate(commentsProvider('p1'));
    await tester.pump(const Duration(seconds: 1));
    await tester.pump(const Duration(seconds: 1));

    final entry = container.read(likesProvider)['comment:c1'];
    expect(entry?.liked, isFalse);
    expect(entry?.count, 3);
  });

  testWidgets('sending a comment brings the comment likes the server has now', (
    tester,
  ) async {
    final server = _Server();
    final (container, _) = await _open(tester, server);
    expect(container.read(likesProvider)['comment:c1']?.count, 3);

    // Others liked c1 meanwhile, and c2 was unliked elsewhere.
    server.comments[0] = {...server.comments[0], 'likeCount': 9};
    await tester.tap(find.byType(LikeButton).at(2));
    await tester.pumpAndSettle();
    server.likedIds.remove('c2');

    await tester.enterText(find.byType(TextField), 'One more');
    await tester.pump();
    await tester.tap(find.text('Send'));
    await tester.pumpAndSettle();

    final c1 = container.read(likesProvider)['comment:c1'];
    expect(c1?.count, 9);
    final c2 = container.read(likesProvider)['comment:c2'];
    expect(c2?.liked, isFalse);
    expect(c2?.count, 3);
  });

  testWidgets('a like made on the post page is on the feed card after going '
      'back, even when the counts differ', (tester) async {
    final server = _Server()..post = {..._post(), 'likeCount': 6};
    final (container, _) = await _open(tester, server);
    // The feed card was read earlier with 4 likes; the page read 6.
    await tester.tap(find.byType(LikeButton).first);
    await tester.pumpAndSettle();

    final card = LikesNotifier.view(
      container.read(likesProvider),
      LikeKind.post,
      'p1',
      liked: false,
      count: 4,
    );
    expect((card.liked, card.count), (true, 7));
  });

  testWidgets('a missing post shows that it is not available', (tester) async {
    await _open(tester, _Server()..postMissing = true);

    expect(find.text('This post is not available'), findsOneWidget);
    expect(find.byType(TextField), findsNothing);
  });

  testWidgets('works in Arabic with the right-to-left layout', (tester) async {
    await _open(tester, _Server(), language: 'ar');

    expect(find.text('Deadlift day'), findsOneWidget);
    expect(find.text('عرض رد واحد'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('Deadlift day'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
