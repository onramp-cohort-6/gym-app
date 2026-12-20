import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/features/shop/shop_sample_data.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

/// A member with too few points for anything.
class _NoPoints extends SampleShopRepository {
  _NoPoints() : super(latency: Duration.zero);

  @override
  Future<ShopWallet> getWallet() async =>
      const ShopWallet(balance: 10, currency: 'USD');
}

/// Screen 39: one product and how many to reserve.
void main() {
  ShopItemDetails details({int? available, int max = 3, bool inStock = true}) =>
      ShopItemDetails(
        id: '1',
        categoryId: '1',
        name: 'Shake',
        photoUrl: null,
        price: 4,
        pointsPrice: null,
        isInStock: inStock,
        description: null,
        availableQuantity: available,
        maxPerReservation: max,
        reservationValidHours: 24,
        memberMayCancel: true,
      );

  test('the quantity limit is the product limit or the stock', () {
    expect(details().maxQuantity, 3);
    expect(details(available: 2).maxQuantity, 2);
    expect(details(available: 10).maxQuantity, 3);
    expect(details(available: 0, inStock: false).canReserve, isFalse);
  });

  test('error codes map, and an unknown one is kept as other', () {
    expect(ShopError.fromCode('Shop.ItemNotFound'), ShopError.itemNotFound);
    expect(ShopError.fromCode('Shop.New'), ShopError.other);
  });

  Future<ProviderContainer> openProduct(
    WidgetTester tester,
    String id, {
    String language = 'en',
    double textScale = 1,
    SampleShopRepository? repository,
  }) async {
    final container = ProviderContainer(
      overrides: [
        shopRepositoryProvider.overrideWithValue(
          repository ?? SampleShopRepository(latency: Duration.zero),
        ),
      ],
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
    container.read(routerProvider).go(AppRoutes.shopItem(id));
    await tester.pumpAndSettle();
    return container;
  }

  Future<void> tap(WidgetTester tester, Finder finder) async {
    await tester.scrollUntilVisible(
      finder,
      100,
      scrollable: find.byType(Scrollable).last,
    );
    await tester.tap(finder);
    await tester.pumpAndSettle();
  }

  testWidgets('shows both prices, the category and the rules', (tester) async {
    await openProduct(tester, SampleShopRepository.itemId(7));
    expect(find.text(r'$15.00 at the counter'), findsOneWidget);
    expect(find.text('or 300 pts'), findsOneWidget);
    expect(find.text('Merchandise'), findsOneWidget);
    expect(find.text('18 available'), findsOneWidget);
    await tester.drag(find.byType(Scrollable).last, const Offset(0, -800));
    await tester.pumpAndSettle();
    expect(find.text('72 hours after you reserve.'), findsOneWidget);
  });

  testWidgets('the quantity stops at the limit and goes to reserve', (
    tester,
  ) async {
    final container = await openProduct(tester, SampleShopRepository.itemId(7));
    final more = find.byTooltip('One more');
    await tap(tester, more);
    await tester.tap(more, warnIfMissed: false);
    await tester.pumpAndSettle();
    expect(find.text('2'), findsOneWidget);

    await tap(tester, find.text('Reserve'));
    expect(
      container.read(routerProvider).state.uri.toString(),
      AppRoutes.reserveShopItem(SampleShopRepository.itemId(7), quantity: 2),
    );
  });

  testWidgets('an out-of-stock product cannot be reserved', (tester) async {
    await openProduct(tester, SampleShopRepository.itemId(6));
    expect(find.byTooltip('One more'), findsNothing);
    final button = find.byType(AppButton);
    await tester.scrollUntilVisible(
      button,
      100,
      scrollable: find.byType(Scrollable).last,
    );
    expect(tester.widget<AppButton>(button).onPressed, isNull);
    expect(find.text('Reserve'), findsNothing);
  });

  testWidgets('says when the points are not enough', (tester) async {
    await openProduct(
      tester,
      SampleShopRepository.itemId(7),
      repository: _NoPoints(),
    );
    await tester.drag(find.byType(Scrollable).last, const Offset(0, -300));
    await tester.pumpAndSettle();
    expect(find.textContaining("don't have enough points"), findsOneWidget);
  });

  testWidgets('an unknown product leads back to the shop', (tester) async {
    await openProduct(tester, 'unknown');
    expect(find.text('Product not found'), findsOneWidget);
    await tester.tap(find.text('Back to the shop'));
    await tester.pumpAndSettle();
    expect(find.text('GYM SHOP'), findsOneWidget);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits with large text ($language)', (tester) async {
      await openProduct(
        tester,
        SampleShopRepository.itemId(8),
        language: language,
        textScale: 2,
      );
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -4000));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
    });
  }
}
