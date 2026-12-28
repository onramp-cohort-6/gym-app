import 'package:dio/dio.dart' show RequestOptions;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/service_catalog_repository.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/infrastructure/api/bookings_api.dart'
    show GymDate, GymTime, bookingsApiProvider;
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _row(
  String id, {
  String kind = 'Class',
  num? price = 18.5,
  Object? next = const {
    'id': 'x-1',
    'startsAt': '22122026 15:00:00',
    'localDate': '22122026',
    'localStartTime': '17:00',
    'spotsLeft': 2,
  },
}) => {
  'id': id,
  'name': 'Service $id',
  'kind': kind,
  'description': 'About $id',
  'durationMinutes': 45,
  'price': price,
  'requiresApproval': true,
  'coaches': [
    {
      'userId': 'c-1',
      'displayName': 'Maya',
      'avatarUrl': null,
      'title': 'Head',
    },
  ],
  'nextSession': next,
  'isActive': true,
};

(RealServiceCatalogRepository, FakeHttpAdapter) _real(
  Object? Function(RequestOptions request) payload, {
  String? currency = 'USD',
}) {
  final adapter = FakeHttpAdapter((r) => jsonBody(200, ok(payload(r))));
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
  return (
    RealServiceCatalogRepository(
      container.read(bookingsApiProvider),
      () async => currency,
    ),
    adapter,
  );
}

class _Stub implements ServiceCatalogRepository {
  _Stub(this.pages);

  final Future<ServicePage> Function(ServiceKind? kind, String? cursor) pages;
  final calls = <(ServiceKind?, String?)>[];

  @override
  Future<ServicePage> services({ServiceKind? kind, String? cursor}) {
    calls.add((kind, cursor));
    return pages(kind, cursor);
  }

  @override
  Future<Service> service(String id) => throw UnimplementedError();
}

Service _service(String name, {ServiceKind kind = ServiceKind.groupClass}) =>
    Service(
      id: name,
      name: name,
      kind: kind,
      durationMinutes: 45,
      requiresApproval: false,
      price: 12,
    );

Future<void> _open(
  WidgetTester tester,
  ServiceCatalogRepository repository, {
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [serviceCatalogRepositoryProvider.overrideWithValue(repository)],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.explore);
  await tester.pumpAndSettle();
  container.read(routerProvider).push(AppRoutes.services);
  await tester.pumpAndSettle();
}

void main() {
  group('the real service catalog repository', () {
    test('asks for a kind and a cursor and maps the list', () async {
      final (repository, adapter) = _real(
        (_) => {
          'items': [_row('a'), _row('b', price: null, next: null)],
          'nextCursor': 'c-2',
        },
      );
      final page = await repository.services(
        kind: ServiceKind.personal,
        cursor: 'c-1',
      );
      expect(adapter.requests.single.path, '/api/v1/services');
      expect(adapter.requests.single.queryParameters, {
        'kind': 'Personal',
        'cursor': 'c-1',
      });
      expect(page.nextCursor, 'c-2');
      final first = page.items.first;
      expect(first.price, 18.5);
      expect(first.currency, 'USD');
      expect(first.coaches.single.name, 'Maya');
      expect(first.nextSession?.spotsLeft, 2);
      expect(first.nextSession?.startsAt, DateTime.utc(2026, 12, 22, 15));
      expect(first.nextSession?.date, const GymDate(2026, 12, 22));
      expect(first.nextSession?.time, const GymTime(17, 0));
      expect(page.items.last.price, isNull);
      expect(page.items.last.nextSession, isNull);
    });

    test('reads one service with its space', () async {
      final (repository, adapter) = _real(
        (_) => {
          ..._row('a', kind: 'Personal'),
          'defaultCapacity': 1,
          'spaceName': 'Studio A',
          'requiresCoach': true,
        },
      );
      final service = await repository.service('a');
      expect(adapter.requests.single.path, '/api/v1/services/a');
      expect(service.kind, ServiceKind.personal);
      expect(service.spaceName, 'Studio A');
    });

    test('without a currency the price is still read', () async {
      final (repository, _) = _real(
        (_) => {
          'items': [_row('a')],
          'nextCursor': null,
        },
        currency: null,
      );
      final page = await repository.services();
      expect(page.items.single.currency, isNull);
      expect(page.items.single.price, 18.5);
    });
  });

  group('the services list', () {
    testWidgets('shows more when there is a next page', (tester) async {
      final repository = _Stub(
        (kind, cursor) async => cursor == null
            ? ServicePage(items: [_service('Spin')], nextCursor: 'n-1')
            : ServicePage(items: [_service('Yoga')]),
      );
      await _open(tester, repository);
      expect(find.text('Spin'), findsOneWidget);
      expect(find.text('Yoga'), findsNothing);
      await tester.ensureVisible(find.text('Show more'));
      await tester.tap(find.text('Show more'));
      await tester.pumpAndSettle();
      expect(find.text('Yoga'), findsOneWidget);
      expect(repository.calls, [(null, null), (null, 'n-1')]);
    });

    testWidgets('a kind filter asks the server for that kind', (tester) async {
      final repository = _Stub(
        (kind, cursor) async => ServicePage(items: [_service('Spin')]),
      );
      await _open(tester, repository);
      await tester.tap(find.text('1-on-1 training').first);
      await tester.pumpAndSettle();
      expect(repository.calls.last.$1, ServiceKind.personal);
    });

    testWidgets('a price without a gym currency shows as a number', (
      tester,
    ) async {
      final repository = _Stub(
        (kind, cursor) async => ServicePage(items: [_service('Spin')]),
      );
      await _open(tester, repository);
      expect(find.text('12'), findsOneWidget);
    });

    testWidgets('the next session shows the gym time, not the phone time', (
      tester,
    ) async {
      final repository = _Stub(
        (kind, cursor) async => ServicePage(
          items: [
            Service(
              id: 's',
              name: 'Spin',
              kind: ServiceKind.groupClass,
              durationMinutes: 45,
              requiresApproval: true,
              nextSession: NextSession(
                id: 'x',
                startsAt: DateTime.utc(2026, 12, 22, 3, 12),
                spotsLeft: 9,
                date: const GymDate(2026, 12, 22),
                time: const GymTime(17, 45),
              ),
            ),
          ],
        ),
      );
      await _open(tester, repository);
      expect(find.textContaining('5:45'), findsOneWidget);
    });

    testWidgets('empty, then a failed load that retries', (tester) async {
      var calls = 0;
      final repository = _Stub((kind, cursor) async {
        if (calls++ == 0) throw StateError('offline');
        return const ServicePage(items: []);
      });
      await _open(tester, repository);
      expect(find.text('No services here yet'), findsNothing);
      await tester.tap(find.byType(FilledButton).first);
      await tester.pumpAndSettle();
      expect(find.text('No services here yet'), findsOneWidget);
    });
  });
}
