import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/gym_directory_providers.dart';
import 'package:gymhive/features/gym_directory/gym_directory_repository.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/directory_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _option = {'code': 'Beirut', 'nameEn': 'Beirut', 'nameAr': 'بيروت'};

const _options = {
  'cities': [_option],
  'amenities': [
    {'code': 'Pool', 'nameEn': 'Pool', 'nameAr': 'مسبح'},
  ],
};

Map<String, Object?> _row(String id, String name) => {
  'gymId': id,
  'name': name,
  'logoUrl': null,
  'city': 'Beirut',
  'area': 'Hamra',
};

Map<String, Object?> _page(
  int page,
  int totalPages,
  List<Map<String, Object?>> items,
) => {
  'items': items,
  'page': page,
  'pageSize': 20,
  'totalCount': items.length,
  'totalPages': totalPages,
};

final _gym = {
  ..._row('g1', 'Real Gym'),
  'description': 'About',
  'address': '1 Street',
  'latitude': 33,
  'longitude': 35.5,
  'openingHours': [
    for (final (day, from) in const [
      ('Monday', '01:00'),
      ('Tuesday', '02:00'),
      ('Wednesday', '03:00'),
      ('Thursday', '04:00'),
      ('Friday', '05:00'),
      ('Saturday', '06:00'),
      ('Sunday', '07:00'),
      ('Someday', '08:00'),
    ])
      {'dayOfWeek': day, 'opensAt': from, 'closesAt': '22:00'},
  ],
  'amenities': ['Pool'],
  'phone': null,
};

/// A container whose anonymous Dio is the real one over [adapter].
ProviderContainer _container(FakeHttpAdapter adapter) {
  final container = ProviderContainer(
    overrides: [
      anonymousDioProvider.overrideWith((ref) {
        final dio = createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => 'en',
          adapter: adapter,
        );
        ref.onDispose(dio.close);
        return dio;
      }),
      // Reading the signed-in client would be a bug: it can renew or end a
      // session.
      dioProvider.overrideWith(
        (ref) => throw StateError('The directory is anonymous.'),
      ),
    ],
  );
  addTearDown(container.dispose);
  return container;
}

GymDirectoryRepository _repository(FakeHttpAdapter adapter) =>
    _container(adapter).read(gymDirectoryRepositoryProvider);

FakeHttpAdapter _answers(Object? payload) =>
    FakeHttpAdapter((_) => jsonBody(200, ok(payload)));

void main() {
  test('the app reads the API, not sample data', () {
    final repository = _repository(_answers(null));
    expect(repository, isA<ApiGymDirectoryRepository>());
    expect(repository.usesSampleData, isFalse);
  });

  test('options', () async {
    final adapter = _answers(_options);
    final options = await _repository(adapter).getOptions();
    expect(options.cityName('Beirut', 'ar'), 'بيروت');
    expect(options.amenityName('Pool', 'en'), 'Pool');
    expect(adapter.requests.single.path, '/api/v1/directory/options');
  });

  test('a page sends the filters that are set, and no token', () async {
    final adapter = _answers(_page(2, 3, [_row('g1', 'Real Gym')]));
    final repository = _repository(adapter);
    final page = await repository.getGyms(
      page: 2,
      filters: const DirectoryFilters(search: ' real ', city: 'Beirut'),
    );
    expect(page.page, 2);
    expect(page.totalPages, 3);
    expect(page.items.single.name, 'Real Gym');
    expect(page.items.single.area, 'Hamra');
    expect(adapter.requests.single.queryParameters, {
      'page': 2,
      'pageSize': 20,
      'search': 'real',
      'city': 'Beirut',
    });
    expect(adapter.requests.single.headers, isNot(contains('Authorization')));

    await repository.getGyms(
      page: 1,
      filters: DirectoryFilters(area: 'a' * 150),
    );
    expect(adapter.requests.last.queryParameters['area'], 'a' * 100);
  });

  test('a profile maps every field, days counted from Monday', () async {
    final adapter = _answers(_gym);
    final gym = await _repository(adapter).getGym('g1');
    expect(adapter.requests.single.path, '/api/v1/directory/gyms/g1');
    expect(gym.latitude, 33.0);
    expect(gym.longitude, 35.5);
    expect(gym.phone, isNull);
    expect(gym.amenities, ['Pool']);
    // The day the app does not know is left out.
    expect(
      [for (final range in gym.openingHours) range.weekday],
      [1, 2, 3, 4, 5, 6, 7],
    );
    expect(gym.openingHours.first.opensAt, '01:00');
  });

  test('404 is a gym that is not listed; 401 and 429 are failures', () async {
    var status = 404;
    final adapter = FakeHttpAdapter((_) => emptyBody(status));
    final repository = _repository(adapter);
    await expectLater(
      repository.getGym('g1'),
      throwsA(isA<DirectoryGymNotFoundException>()),
    );
    for (status in [401, 429]) {
      await expectLater(
        repository.getGym('g1'),
        throwsA(isA<ApiException>().having((e) => e.status, 'status', status)),
      );
    }
    // Nothing is renewed or sent again.
    expect(adapter.requests, hasLength(3));
  });

  for (final (language, text) in [
    ('en', 'Too many requests. Wait a minute and try again.'),
    ('ar', 'طلبات كثيرة. انتظر دقيقة ثم حاول مرة أخرى.'),
  ]) {
    test('429 has its own text in $language', () async {
      final l10n = await AppLocalizations.delegate.load(Locale(language));
      const error = ApiException(kind: ApiFailureKind.response, status: 429);
      expect(apiErrorMessage(l10n, error), text);
    });
  }

  for (final signedIn in [false, true]) {
    testWidgets(
      '${signedIn ? 'signed in' : 'signed out'}: browse, load more, open a gym',
      (tester) async {
        var limited = true;
        final adapter = FakeHttpAdapter((request) {
          final path = request.path;
          if (path.endsWith('/options')) return jsonBody(200, ok(_options));
          if (path.endsWith('/g1')) return jsonBody(200, ok(_gym));
          if (request.queryParameters['page'] == 1) {
            return jsonBody(200, ok(_page(1, 2, [_row('g1', 'Real Gym')])));
          }
          if (limited) return emptyBody(429);
          return jsonBody(200, ok(_page(2, 2, [_row('g2', 'Next Gym')])));
        });
        tester.view.physicalSize = const Size(400, 1600);
        tester.view.devicePixelRatio = 1;
        addTearDown(tester.view.reset);
        // The signed-in app may make its own calls elsewhere, so only the
        // anonymous client is replaced here.
        final container = ProviderContainer(
          overrides: [
            anonymousDioProvider.overrideWithValue(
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
        container.read(localeProvider.notifier).select(const Locale('en'));
        container.read(activeGymIdProvider.notifier).set(null);
        container
            .read(sessionProvider.notifier)
            .set(
              SessionState(
                signedIn: signedIn,
                membershipStatus: MembershipStatus.none,
              ),
            );
        await tester.pumpWidget(
          UncontrolledProviderScope(
            container: container,
            child: const GymhiveApp(),
          ),
        );
        await tester.pumpAndSettle();
        container.read(routerProvider).go(AppRoutes.directory);
        await tester.pumpAndSettle();
        expect(find.text('Real Gym'), findsOneWidget);
        expect(find.byType(AppBanner), findsNothing);

        await tester.tap(find.text('Load more'));
        await tester.pumpAndSettle();
        expect(
          find.text('Too many requests. Wait a minute and try again.'),
          findsOneWidget,
        );

        limited = false;
        await tester.tap(find.text('Load more'));
        await tester.pumpAndSettle();
        expect(find.text('Next Gym'), findsOneWidget);

        await tester.tap(find.text('Real Gym'));
        await tester.pumpAndSettle();
        expect(find.text('1 Street'), findsOneWidget);
        expect(
          adapter.requests.where((r) => r.headers.containsKey('Authorization')),
          isEmpty,
        );
      },
    );
  }
}
