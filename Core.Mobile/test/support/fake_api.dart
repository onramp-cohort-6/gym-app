import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';

import 'fake_http.dart';

/// A provider container whose Dio answers every request with the envelope around [payload] for its path.
(ProviderContainer, FakeHttpAdapter) fakeApiContainer(
  Object? Function(String path) payload,
) {
  final adapter = FakeHttpAdapter(
    (request) => jsonBody(200, ok(payload(request.path))),
  );
  final container = ProviderContainer(
    overrides: [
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
  return (container, adapter);
}
