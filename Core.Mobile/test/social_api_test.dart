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
}
