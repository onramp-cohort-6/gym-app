import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/feature_switches.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/create_post/create_post_photo.dart';
import 'package:gymhive/features/create_post/create_post_providers.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/media_api.dart';
import 'package:image/image.dart' as img;
import 'package:material_ui/material_ui.dart';

import 'feature_switches_test.dart' show policy;
import 'support/fake_http.dart';

/// A photo whose left (or top) half is red and the other half blue.
Uint8List photoOf(int width, int height) {
  final photo = img.Image(width: width, height: height);
  for (final pixel in photo) {
    final isFirst = width >= height
        ? pixel.x < width / 2
        : pixel.y < height / 2;
    isFirst ? pixel.setRgb(255, 0, 0) : pixel.setRgb(0, 0, 255);
  }
  return img.encodePng(photo);
}

/// Holds back the answer to [heldPath] until [hold] completes.
class _HeldAdapter extends FakeHttpAdapter {
  _HeldAdapter(super.respond);

  String? heldPath;
  final hold = Completer<void>();

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    final answer = await super.fetch(options, requestStream, cancelFuture);
    if (options.uri.path == heldPath) await hold.future;
    return answer;
  }
}

/// The API and the storage behind the app. The API answers by path; [fail]
/// makes one path answer an error until it is cleared.
class FakeServer {
  FakeServer({this.mediaStatuses = const ['Ready']});

  /// What `GET /media/{id}` answers, in order; the last one repeats.
  final List<String> mediaStatuses;
  final fail = <String, (int, String)>{};
  int storageStatus = 200;

  /// While set, the photo picker does not return.
  Completer<void>? holdPicker;

  /// The features the gym has off, as `GET /me/policy` answers.
  Set<String> off = {};
  int _asked = 0;
  int _uploads = 0;

  late final api = _HeldAdapter((request) {
    final path = request.path.toLowerCase();
    final error = fail[path];
    if (error != null) {
      return jsonBody(error.$1, {'status': false, 'code': error.$2});
    }
    if (path == '/api/v1/me/policy') return jsonBody(200, ok(policy(off: off)));
    if (path == '/api/v1/media/uploads') {
      return jsonBody(
        200,
        ok({
          'id': 'm${++_uploads}',
          'uploadUrl': 'https://storage.test/media/m$_uploads.jpg?sig=1',
          'headers': {'Content-Type': 'image/jpeg'},
          'expiresAt': '24122026 10:15:00',
        }),
      );
    }
    if (path.startsWith('/api/v1/media/')) {
      final status = path.endsWith('/uploaded')
          ? 'Uploaded'
          : mediaStatuses[_asked < mediaStatuses.length - 1
                ? _asked++
                : mediaStatuses.length - 1];
      return jsonBody(
        200,
        ok({
          'id': 'm$_uploads',
          'kind': 'Image',
          'status': status,
          'failureReason': null,
          'readyAt': null,
        }),
      );
    }
    if (path == '/api/v1/posts') return jsonBody(200, ok(_post));
    // Whatever else the open app reads is not under test.
    return jsonBody(501, {'status': false, 'code': 'Stub.Disabled'});
  });

  late final storage = _HeldAdapter(
    (_) => ResponseBody.fromString('', storageStatus),
  );

  List<RequestOptions> sent(String path) => [
    for (final r in api.requests)
      if (r.path.toLowerCase() == path) r,
  ];

  static const _post = {
    'id': 'p1',
    'type': 'Post',
    'author': {'userId': 'u1', 'displayName': 'Layla', 'avatarUrl': null},
    'caption': null,
    'mediaAssetId': 'm1',
    'mediaUrl': null,
    'thumbnailUrl': null,
    'mediaWidth': null,
    'mediaHeight': null,
    'status': 'Pending',
    'createdAt': '24122026 10:00:00',
    'expiresAt': null,
    'likeCount': 0,
    'commentCount': 0,
    'viewCount': 0,
    'likedByMe': false,
  };
}

ProviderContainer containerFor(
  FakeServer server, {
  Uint8List? photo,
  Duration? video,
}) {
  final storage = Dio()..httpClientAdapter = server.storage;
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider()..set('member-token'),
          language: () => 'en',
          adapter: server.api,
        ),
      ),
      storageDioProvider.overrideWithValue(storage),
      photoPickerProvider.overrideWithValue(() async {
        await server.holdPicker?.future;
        return photo;
      }),
      videoLengthPickerProvider.overrideWithValue(() async => video),
      mediaPollProvider.overrideWithValue((
        every: const Duration(milliseconds: 1),
        times: 5,
      )),
    ],
  );
  addTearDown(container.dispose);
  return container;
}

/// A container with a photo already chosen.
Future<ProviderContainer> withPhoto(FakeServer server) async {
  final container = containerFor(server, photo: photoOf(80, 40));
  container.listen(createPostProvider, (_, _) {});
  await container.read(createPostProvider.notifier).pickPhoto();
  return container;
}

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  group('the photo', () {
    test('is read no larger than the crop needs', () async {
      final photo = await decodePhoto(photoOf(4000, 3000));
      expect((photo.width, photo.height), (1920, 1440));
      photo.dispose();
    });

    for (final ratio in PhotoRatio.values) {
      test('becomes a ${ratio.width}x${ratio.height} JPEG', () async {
        final photo = await decodePhoto(photoOf(80, 40));
        final file = await cropPhoto(photo, ratio, Alignment.centerLeft);
        photo.dispose();
        final jpeg = img.decodeJpg(file.bytes)!;
        expect((jpeg.width, jpeg.height), (ratio.width, ratio.height));
        expect((file.width, file.height), (ratio.width, ratio.height));
        // The left end was kept, so the crop is red.
        final pixel = jpeg.getPixel(ratio.width ~/ 4, ratio.height ~/ 2);
        expect(pixel.r, greaterThan(200));
        expect(pixel.b, lessThan(60));
      });
    }

    test('dragging moves only the hidden direction and stops at the end', () {
      const photo = Size(200, 100);
      const box = Size(100, 100);
      expect(
        dragPhoto(Alignment.center, const Offset(25, 40), photo, box),
        const Alignment(-0.5, 0),
      );
      expect(
        dragPhoto(Alignment.center, const Offset(-900, 0), photo, box),
        Alignment.centerRight,
      );
    });
  });

  group('publishing', () {
    test('uploads to storage, marks it, posts, and waits for Ready', () async {
      final server = FakeServer(mediaStatuses: ['Processing', 'Ready']);
      final container = await withPhoto(server);
      final stages = <CreatePostStage>[];
      container.listen(createPostProvider, (_, next) {
        if (stages.lastOrNull != next.stage) stages.add(next.stage);
      });
      await container.read(createPostProvider.notifier).publish('  Hi  ');

      expect(stages, [
        CreatePostStage.uploading,
        CreatePostStage.processing,
        CreatePostStage.published,
      ]);
      final put = server.storage.requests.single;
      final declared = jsonDecode(
        server.sent('/api/v1/media/uploads').single.data as String,
      ) as Map;
      expect(put.method, 'PUT');
      expect(put.uri.toString(), 'https://storage.test/media/m1.jpg?sig=1');
      expect(put.headers['Content-Type'] ?? put.contentType, 'image/jpeg');
      expect((put.data as Uint8List).length, declared['sizeBytes']);
      expect(declared, containsPair('kind', 'Image'));
      expect(declared, containsPair('mimeType', 'image/jpeg'));
      expect(declared, containsPair('width', 1080));
      expect(declared, containsPair('height', 1440));
      expect(server.sent('/api/v1/media/m1/uploaded'), hasLength(1));
      final post = jsonDecode(
        server.sent('/api/v1/posts').single.data as String,
      );
      expect(post, {'type': 'Post', 'caption': 'Hi', 'mediaAssetId': 'm1'});
    });

    test('the member token goes to the API and never to storage', () async {
      final server = FakeServer();
      final container = await withPhoto(server);
      await container.read(createPostProvider.notifier).publish('');
      expect(
        server.sent('/api/v1/posts').single.headers['Authorization'],
        'Bearer member-token',
      );
      final headers = server.storage.requests.single.headers;
      expect(
        headers.keys.map((k) => k.toLowerCase()),
        isNot(contains('authorization')),
      );
    });

    test('is not published while the photo is not Ready', () async {
      final container = await withPhoto(
        FakeServer(mediaStatuses: ['Uploaded']),
      );
      await container.read(createPostProvider.notifier).publish('');
      expect(
        container.read(createPostProvider).stage,
        CreatePostStage.processing,
      );
    });

    test('a refused upload makes no post; trying again uploads anew', () async {
      final server = FakeServer()..storageStatus = 403;
      final container = await withPhoto(server);
      final notifier = container.read(createPostProvider.notifier);
      await notifier.publish('');
      expect(container.read(createPostProvider).stage, CreatePostStage.failed);
      expect(server.sent('/api/v1/posts'), isEmpty);

      server.storageStatus = 200;
      await notifier.publish('');
      expect(
        container.read(createPostProvider).stage,
        CreatePostStage.published,
      );
      expect(server.sent('/api/v1/media/uploads'), hasLength(2));
    });

    test('a failed post is retried with the same photo', () async {
      final server = FakeServer()..fail['/api/v1/posts'] = (500, 'X');
      final container = await withPhoto(server);
      final notifier = container.read(createPostProvider.notifier);
      await notifier.publish('');
      expect(container.read(createPostProvider).stage, CreatePostStage.failed);

      server.fail.clear();
      await notifier.publish('');
      expect(server.storage.requests, hasLength(1));
      expect(
        jsonDecode(server.sent('/api/v1/posts').last.data as String),
        containsPair('mediaAssetId', 'm1'),
      );
    });

    test('a photo the server cannot process is a failure', () async {
      final container = await withPhoto(FakeServer(mediaStatuses: ['Failed']));
      await container.read(createPostProvider.notifier).publish('');
      expect(container.read(createPostProvider).stage, CreatePostStage.failed);
    });

    test('a gym switch drops the photo and makes no post', () async {
      final server = FakeServer();
      final container = await withPhoto(server);
      final done = container.read(createPostProvider.notifier).publish('');
      container.read(activeGymIdProvider.notifier).set('g2');
      await done;
      expect(container.read(createPostProvider).photo, isNull);
      expect(server.sent('/api/v1/posts'), isEmpty);
    });
  });

  group('the pages', () {
    Future<ProviderContainer> open(
      WidgetTester tester,
      FakeServer server, {
      Uint8List? photo,
      Duration? video,
      String language = 'en',
    }) async {
      tester.view.physicalSize = const Size(400, 1400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      final container = containerFor(server, photo: photo, video: video);
      container.read(localeProvider.notifier).select(Locale(language));
      await tester.pumpWidget(
        UncontrolledProviderScope(
          container: container,
          child: const GymhiveApp(),
        ),
      );
      await tester.pumpAndSettle();
      container.read(routerProvider).push(AppRoutes.createContent);
      await tester.pumpAndSettle();
      return container;
    }

    /// Images are decoded and drawn outside the test's fake clock.
    Future<void> settleImages(WidgetTester tester, bool Function() done) async {
      for (var i = 0; i < 200 && !done(); i++) {
        await tester.runAsync(
          () => Future<void>.delayed(const Duration(milliseconds: 20)),
        );
        await tester.pump(const Duration(milliseconds: 20));
      }
      expect(done(), isTrue);
      await tester.pumpAndSettle();
    }

    Future<void> choose(WidgetTester tester, ProviderContainer c) async {
      await tester.tap(find.text('Choose a photo'));
      await settleImages(
        tester,
        () => c.read(createPostProvider).photo != null,
      );
    }

    testWidgets('Publish stays off until a photo is chosen', (tester) async {
      final c = await open(tester, FakeServer(), photo: photoOf(80, 40));
      bool isOn() =>
          tester
              .widget<FilledButton>(
                find.widgetWithText(FilledButton, 'Publish'),
              )
              .onPressed !=
          null;
      expect(isOn(), isFalse);
      await choose(tester, c);
      expect(isOn(), isTrue);
      await tester.tap(find.byTooltip('Remove photo'));
      await tester.pumpAndSettle();
      expect(isOn(), isFalse);
    });

    testWidgets('Publish is off while a replacement photo is read', (
      tester,
    ) async {
      final server = FakeServer();
      final c = await open(tester, server, photo: photoOf(80, 40));
      await choose(tester, c);

      server.holdPicker = Completer();
      await tester.tap(find.text('Choose another photo'));
      await tester.pump();
      final publish = find.widgetWithText(FilledButton, 'Publish');
      expect(tester.widget<FilledButton>(publish).onPressed, isNull);

      server.holdPicker!.complete();
      await settleImages(tester, () => !c.read(createPostProvider).isPicking);
      expect(tester.widget<FilledButton>(publish).onPressed, isNotNull);
    });

    testWidgets('back during the upload cancels it', (tester) async {
      final server = FakeServer();
      server.storage.heldPath = '/media/m1.jpg';
      final c = await open(tester, server, photo: photoOf(80, 40));
      await choose(tester, c);
      await tester.tap(find.text('Publish'));
      await settleImages(tester, () => server.storage.requests.isNotEmpty);

      await tester.binding.handlePopRoute();
      await tester.pumpAndSettle();
      expect(c.read(routerProvider).state.uri.path, AppRoutes.createContent);

      server.storage.hold.complete();
      await tester.pumpAndSettle();
      expect(server.sent('/api/v1/posts'), isEmpty);
    });

    testWidgets('back does nothing while the post is being sent', (
      tester,
    ) async {
      final server = FakeServer();
      server.api.heldPath = '/api/v1/posts';
      final c = await open(tester, server, photo: photoOf(80, 40));
      await choose(tester, c);
      await tester.tap(find.text('Publish'));
      await settleImages(tester, () => c.read(createPostProvider).isPosting);

      await tester.binding.handlePopRoute();
      await tester.pumpAndSettle();
      expect(c.read(routerProvider).state.uri.path, AppRoutes.mediaUpload);

      server.api.hold.complete();
      await settleImages(
        tester,
        () => c.read(createPostProvider).stage == CreatePostStage.published,
      );
      expect(server.sent('/api/v1/posts'), hasLength(1));
    });

    testWidgets('a photo is published and Done goes Home', (tester) async {
      final server = FakeServer();
      final c = await open(tester, server, photo: photoOf(80, 40));
      await choose(tester, c);
      await tester.tap(find.text('Square'));
      await tester.drag(find.byType(RawImage).first, const Offset(60, 0));
      await tester.pumpAndSettle();
      expect(c.read(createPostProvider).alignment.x, lessThan(0));
      await tester.enterText(find.byType(TextField), 'Leg day');
      await tester.tap(find.text('Publish'));
      await settleImages(
        tester,
        () => c.read(createPostProvider).stage == CreatePostStage.published,
      );
      expect(find.text('Your gym can see your post now.'), findsOneWidget);
      expect(
        jsonDecode(server.sent('/api/v1/posts').single.data as String),
        containsPair('caption', 'Leg day'),
      );
      await tester.tap(find.text('Done'));
      await tester.pumpAndSettle();
      expect(c.read(routerProvider).state.uri.path, AppRoutes.home);
    });

    testWidgets('without storage it says so; back keeps the photo', (
      tester,
    ) async {
      final server = FakeServer()
        ..fail['/api/v1/media/uploads'] = (409, 'Media.StorageNotConfigured');
      final c = await open(tester, server, photo: photoOf(80, 40));
      await choose(tester, c);
      await tester.tap(find.text('Publish'));
      await settleImages(
        tester,
        () => c.read(createPostProvider).stage == CreatePostStage.failed,
      );
      expect(find.text('Your post was not published'), findsOneWidget);
      expect(find.text('This feature is not available yet.'), findsOneWidget);
      await tester.binding.handlePopRoute();
      await tester.pumpAndSettle();
      expect(find.text('Choose another photo'), findsOneWidget);
      expect(c.read(createPostProvider).stage, CreatePostStage.editing);
    });

    testWidgets('a file that is not a photo shows a message', (tester) async {
      final c = await open(
        tester,
        FakeServer(),
        photo: Uint8List.fromList([1, 2, 3]),
      );
      await tester.tap(find.text('Choose a photo'));
      await settleImages(tester, () => c.read(createPostProvider).isUnreadable);
      expect(find.textContaining('could not be opened'), findsOneWidget);
    });

    testWidgets('with the social feed off the page does not open', (
      tester,
    ) async {
      final server = FakeServer()..off = {FeatureKeys.social};
      final c = await open(tester, server);
      expect(c.read(routerProvider).state.uri.path, AppRoutes.home);
      expect(find.text('Share a workout win or club update...'), findsNothing);
    });

    testWidgets('an open page closes when the social feed is off', (
      tester,
    ) async {
      final server = FakeServer();
      final c = await open(tester, server);
      expect(c.read(routerProvider).state.uri.path, AppRoutes.createContent);

      server.off = {FeatureKeys.social};
      c.read(activeGymIdProvider.notifier).set('g2');
      await tester.pumpAndSettle();
      expect(c.read(routerProvider).state.uri.path, AppRoutes.home);
    });

    for (final (seconds, message) in [
      (61, 'This video is longer than 60 seconds. Choose a shorter one.'),
      (60, 'Video posts are coming soon.'),
    ]) {
      testWidgets('a $seconds s video sends nothing', (tester) async {
        final server = FakeServer();
        await open(tester, server, video: Duration(seconds: seconds));
        final before = server.api.requests.length;
        await tester.tap(find.text('Choose a video'));
        await tester.pumpAndSettle();
        expect(find.text(message), findsOneWidget);
        expect(server.api.requests, hasLength(before));
        expect(server.storage.requests, isEmpty);
      });
    }

    testWidgets('the form is in Arabic', (tester) async {
      await open(tester, FakeServer(), language: 'ar');
      expect(find.text('اختر صورة'), findsOneWidget);
      expect(find.text('نشر'), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  });
}
