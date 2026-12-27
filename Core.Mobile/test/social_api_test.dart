import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

import 'support/fake_api.dart';

void main() {
  test('feed sends the cursor and returns a cursor page', () async {
    final (container, adapter) = fakeApiContainer(
      (_) => {
        'items': [
          {
            'id': 'p1',
            'type': 'Reel',
            'author': {
              'userId': 'u1',
              'displayName': 'Omar',
              'avatarUrl': null,
            },
            'caption': null,
            'mediaAssetId': 'm1',
            'mediaUrl': 'https://cdn.example.com/1.mp4',
            'thumbnailUrl': 'https://cdn.example.com/1.jpg',
            'mediaWidth': 1080,
            'mediaHeight': 1920,
            'status': 'Published',
            'createdAt': '21122026 08:00:00',
            'expiresAt': null,
            'likeCount': 3,
            'commentCount': 1,
            'viewCount': 9,
            'likedByMe': false,
          },
        ],
        'nextCursor': 'next',
      },
    );

    final page = await container
        .read(socialApiProvider)
        .feed(cursor: 'c1', take: 10);

    final request = adapter.requests.single;
    expect((request.method, request.path), ('GET', '/api/v1/feed'));
    expect(request.queryParameters, {'cursor': 'c1', 'take': 10});
    expect(page.nextCursor, 'next');
    final post = page.items.single;
    expect(post.type, PostType.reel);
    expect((post.mediaWidth, post.mediaHeight), (1080, 1920));
    expect(post.createdAtUtc, DateTime.utc(2026, 12, 21, 8));
  });

  test('reels sends the cursor and returns a cursor page', () async {
    final (container, adapter) = fakeApiContainer(
      (_) => {'items': <Object?>[], 'nextCursor': 'next'},
    );

    final page = await container
        .read(socialApiProvider)
        .reels(cursor: 'c1', take: 5);

    final request = adapter.requests.single;
    expect((request.method, request.path), ('GET', '/api/v1/reels'));
    expect(request.queryParameters, {'cursor': 'c1', 'take': 5});
    expect(page.nextCursor, 'next');
  });

  test('stories returns the authors in the order sent', () async {
    Map<String, Object?> group(String id, {required bool unseen}) => {
      'author': {'userId': id, 'displayName': id, 'avatarUrl': null},
      'hasUnseen': unseen,
      'stories': [
        {
          'id': 's-$id',
          'mediaUrl': null,
          'caption': null,
          'createdAt': '21122026 08:00:00',
          'expiresAt': '22122026 08:00:00',
          'seen': !unseen,
        },
      ],
    };
    final (container, adapter) = fakeApiContainer(
      (_) => {
        'items': [group('b', unseen: true), group('a', unseen: false)],
      },
    );

    final groups = await container.read(socialApiProvider).stories();

    expect(adapter.requests.single.path, '/api/v1/stories');
    expect(groups.map((g) => (g.author.userId, g.hasUnseen)), [
      ('b', true),
      ('a', false),
    ]);
  });
}
