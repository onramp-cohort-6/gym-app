import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/features/shop/shop_sample_data.dart';
import 'package:material_ui/material_ui.dart';

/// Two pages of products, to prove the shop reads all of them.
class _TwoPages extends SampleShopRepository {
  _TwoPages() : super(latency: Duration.zero);

  @override
  Future<ShopItemsPage> getItems({
    required int page,
    String? categoryId,
  }) async {
    final all = (await super.getItems(page: 1)).items;
    return ShopItemsPage(items: [all[page - 1]], page: page, totalPages: 2);
  }
}

/// Screen 38: the shop and its category filter.
void main() {
  ProviderContainer containerWith(SampleShopRepository? repository) {
    final container = ProviderContainer(
      overrides: [shopRepositoryProvider.overrideWithValue(repository)],
    );
    addTearDown(container.dispose);
    return container;
  }

  SampleShopRepository sample() => SampleShopRepository(latency: Duration.zero);

  test('a gym switch reloads the shop and clears the filter', () async {
    final container = containerWith(sample());
    container.read(activeGymIdProvider.notifier).set('gym-a');
    final before = await container.read(shopItemsProvider.future);
    container.read(shopCategoryFilterProvider.notifier).select('category-a');

    container.read(activeGymIdProvider.notifier).set('gym-b');

    expect(container.read(shopCategoryFilterProvider), isNull);
    final after = await container.read(shopItemsProvider.future);
    expect(identical(after, before), isFalse);
  });

  test('switched-off categories and products are left out', () async {
    final container = containerWith(sample());
    final categories = await container.read(shopCategoriesProvider.future);
    final items = await container.read(shopItemsProvider.future);
    expect(categories.map((category) => category.name), [
      'Shakes',
      'Snacks',
      'Supplements',
      'Merchandise',
    ]);
    expect(items, hasLength(8));
    expect(items.every((item) => item.isActive), isTrue);
  });

  test('every page of products is read', () async {
    final items = await containerWith(_TwoPages())
        .read(shopItemsProvider.future);
    expect(items, hasLength(2));
  });

  Future<ProviderContainer> openShop(
    WidgetTester tester, {
    String language = 'en',
    double textScale = 1,
    bool hasData = true,
  }) async {
    final container = containerWith(hasData ? sample() : null);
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
    container.read(routerProvider).go(AppRoutes.shop);
    await tester.pumpAndSettle();
    return container;
  }

  testWidgets('shows the balance, both prices and the sample banner', (
    tester,
  ) async {
    await openShop(tester);
    expect(find.textContaining('Sample data'), findsOneWidget);
    expect(find.text('1,940 pts'), findsOneWidget);
    expect(find.text(r'$4.00'), findsOneWidget);
    expect(find.text('or 75 pts'), findsOneWidget);
  });

  testWidgets('the category filter shows only that category', (tester) async {
    await openShop(tester);
    await tester.tap(find.text('Supplements'));
    await tester.pumpAndSettle();
    expect(find.text('Whey protein 1 kg'), findsOneWidget);
    expect(find.text('Out of stock'), findsOneWidget);
    expect(find.text('Pay at the counter only'), findsNWidgets(2));
    expect(find.text('Chocolate protein shake'), findsNothing);

    await tester.tap(find.text('All'));
    await tester.pumpAndSettle();
    expect(find.text('Chocolate protein shake'), findsOneWidget);
  });

  testWidgets('a product opens, and back returns to the shop', (tester) async {
    await openShop(tester);
    await tester.ensureVisible(find.text('Chocolate protein shake'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Chocolate protein shake'));
    await tester.pumpAndSettle();
    expect(find.text('PRODUCT'), findsOneWidget);
    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    expect(find.text('GYM SHOP'), findsOneWidget);
  });

  testWidgets('without a data source it is coming soon', (tester) async {
    await openShop(tester, hasData: false);
    expect(find.text('Coming soon'), findsOneWidget);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits with large text ($language)', (tester) async {
      await openShop(tester, language: language, textScale: 2);
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -4000));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
    });
  }
}
