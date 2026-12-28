import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';

import 'fake_http.dart';

/// A container whose API files talk to [adapter] instead of the network. Disposed after the test.
ProviderContainer apiContainer(
  FakeHttpAdapter adapter, {
  List<Override> overrides = const [],
}) {
  final container = ProviderContainer(
    overrides: [
      ...overrides,
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => 'en',
          adapter: adapter,
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  return container;
}

/// Answers every request with the envelope around `payload(request)`.
FakeHttpAdapter okAdapter(
  Object? Function(String method, String path) payload,
) => FakeHttpAdapter(
  (request) => jsonBody(200, ok(payload(request.method, request.path))),
);
