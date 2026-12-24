import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/reservations_providers.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/features/shop/shop_sample_data.dart';
import 'package:material_ui/material_ui.dart';

/// History in two pages.
class _TwoPages extends SampleShopRepository {
  _TwoPages() : super(latency: Duration.zero);

  @override
  Future<ShopReservationsPage> getReservations(
    ReservationView view, {
    String? cursor,
  }) async {
    final all = (await super.getReservations(view)).items;
    return cursor == null
        ? ShopReservationsPage(items: [all.first], nextCursor: 'next')
        : ShopReservationsPage(items: all.sublist(1), nextCursor: null);
  }
}

class _CountingShop extends SampleShopRepository {
  _CountingShop(this.reads) : super(latency: Duration.zero);

  final List<int> reads;

  @override
  Future<ShopReservationsPage> getReservations(
    ReservationView view, {
    String? cursor,
  }) {
    reads.add(reads.length);
    return super.getReservations(view, cursor: cursor);
  }
}

/// Screen 41: reservations to collect, past ones and cancelling.
void main() {
  SampleShopRepository sample() => SampleShopRepository(latency: Duration.zero);

  Future<CreatedReservation> reserve(
    SampleShopRepository shop,
    int n,
    PayWith payWith,
  ) => shop.reserve(
    itemId: SampleShopRepository.itemId(n),
    quantity: 1,
    payWith: payWith,
    idempotencyKey: '$n',
  );

  Matcher refuses(ShopError error) =>
      throwsA(isA<ShopException>().having((e) => e.error, 'error', error));

  test('cancelling returns the points and the stock, once', () async {
    final shop = sample();
    await reserve(shop, 7, PayWith.points);
    expect((await shop.getWallet()).balance, 1640);
    expect(await shop.cancelReservation('sample-44'), 300);
    expect((await shop.getWallet()).balance, 1940);
    final item = await shop.getItem(SampleShopRepository.itemId(7));
    expect(item.availableQuantity, 18);
    expect(
      shop.cancelReservation('sample-44'),
      refuses(ShopError.reservationNotOpen),
    );
  });

  test('a product that does not allow it cannot be cancelled', () async {
    final shop = sample();
    await reserve(shop, 8, PayWith.counter);
    expect(
      shop.cancelReservation('sample-44'),
      refuses(ShopError.cancelNotAllowed),
    );
  });

  test('loadMore adds the next page', () async {
    final container = ProviderContainer(
      overrides: [shopRepositoryProvider.overrideWithValue(_TwoPages())],
    );
    addTearDown(container.dispose);
    final provider = shopReservationsProvider(ReservationView.history);
    container.listen(provider, (_, _) {});
    expect((await container.read(provider.future)).items, hasLength(1));
    await container.read(provider.notifier).loadMore();
    final all = container.read(provider).value!;
    expect(all.items, hasLength(3));
    expect(all.nextCursor, isNull);
  });

  Future<void> openReservations(
    WidgetTester tester, {
    String language = 'en',
    double textScale = 1,
    (int, PayWith)? reserved,
  }) async {
    final shop = sample();
    if (reserved case (final n, final payWith)) {
      await tester.runAsync(() => reserve(shop, n, payWith));
    }
    final container = ProviderContainer(
      overrides: [shopRepositoryProvider.overrideWithValue(shop)],
    );
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(Locale(language));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: MediaQuery(
          data: MediaQueryData(textScaler: TextScaler.linear(textScale)),
          child: const GymhiveApp(),
        ),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.reservations);
    await tester.pumpAndSettle();
  }

  /// A shop that counts how many times the reservations were read.
  Future<(ProviderContainer, List<int>)> countingShop() async {
    final reads = <int>[];
    final shop = _CountingShop(reads);
    final container = ProviderContainer(
      overrides: [shopRepositoryProvider.overrideWithValue(shop)],
    );
    addTearDown(container.dispose);
    return (container, reads);
  }

  test('a gym switch loads the reservations of the new gym', () async {
    final (container, reads) = await countingShop();
    final provider = shopReservationsProvider(ReservationView.active);
    container.read(activeGymIdProvider.notifier).set('gym-a');
    container.listen(provider, (_, _) {});
    await container.read(provider.future);
    expect(reads, hasLength(1));

    container.read(activeGymIdProvider.notifier).set('gym-b');
    await container.read(provider.future);
    expect(reads, hasLength(2));
  });

  test('closing the page drops the list, so it is read again', () async {
    final (container, reads) = await countingShop();
    final provider = shopReservationsProvider(ReservationView.active);
    final subscription = container.listen(provider, (_, _) {});
    await container.read(provider.future);
    subscription.close();
    await Future<void>.delayed(Duration.zero);

    container.listen(provider, (_, _) {});
    await container.read(provider.future);
    expect(reads, hasLength(2));
  });

  testWidgets('shows what to collect, and the past ones in History', (
    tester,
  ) async {
    await openReservations(tester);
    expect(find.text('Iron Cedar T-shirt'), findsOneWidget);
    expect(find.text('R-0043 · Quantity: 1'), findsOneWidget);
    expect(find.text('69 hours left'), findsOneWidget);
    expect(find.text(r'$15.00 to pay at the counter'), findsOneWidget);

    await tester.tap(find.text('History'));
    await tester.pumpAndSettle();
    await tester.drag(find.byType(Scrollable).last, const Offset(0, -600));
    await tester.pumpAndSettle();
    for (final status in ['Collected', 'Expired', 'Cancelled']) {
      expect(find.text(status), findsOneWidget);
    }
    expect(find.text('75 pts returned'), findsOneWidget);
    expect(find.text('Cancel reservation'), findsNothing);
  });

  testWidgets('asks first, then cancels and returns the points', (
    tester,
  ) async {
    await openReservations(tester, reserved: (1, PayWith.points));
    await tester.tap(find.text('Cancel reservation').first);
    await tester.pumpAndSettle();
    expect(find.text('75 pts will return to your balance.'), findsOneWidget);
    await tester.tap(find.text('Keep it'));
    await tester.pumpAndSettle();
    expect(find.text('Chocolate protein shake'), findsOneWidget);

    await tester.tap(find.text('Cancel reservation').first);
    await tester.pumpAndSettle();
    await tester.tap(find.text('Cancel reservation').last);
    await tester.pumpAndSettle();
    expect(find.textContaining('75 pts returned'), findsOneWidget);
    expect(find.text('Chocolate protein shake'), findsNothing);
  });

  testWidgets('no cancel button when the product does not allow it', (
    tester,
  ) async {
    await openReservations(tester, reserved: (8, PayWith.counter));
    await tester.drag(find.byType(Scrollable).last, const Offset(0, -600));
    await tester.pumpAndSettle();
    // Only the T-shirt has one.
    expect(find.text('Shaker bottle'), findsOneWidget);
    expect(find.text('Cancel reservation'), findsOneWidget);
    expect(find.textContaining("can't cancel this one"), findsOneWidget);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits with large text ($language)', (tester) async {
      await openReservations(tester, language: language, textScale: 2);
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -4000));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
    });
  }
}
