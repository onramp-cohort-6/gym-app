import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/infrastructure/api/shop_api.dart'
    show newIdempotencyKey;
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/features/shop/shop_sample_data.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

/// Reserves, but loses the first answer, like a dropped connection.
class _LostAnswer extends SampleShopRepository {
  _LostAnswer() : super(latency: Duration.zero);

  final keys = <String>[];

  @override
  Future<CreatedReservation> reserve({
    required String itemId,
    required int quantity,
    required PayWith payWith,
    required String idempotencyKey,
  }) async {
    final answer = await super.reserve(
      itemId: itemId,
      quantity: quantity,
      payWith: payWith,
      idempotencyKey: idempotencyKey,
    );
    keys.add(idempotencyKey);
    if (keys.length == 1) throw StateError('connection lost');
    return answer;
  }
}

/// Screen 40: how to pay, the refusals and the confirmation.
void main() {
  SampleShopRepository sample() => SampleShopRepository(latency: Duration.zero);
  final item = SampleShopRepository.itemId;

  group('the sample server', () {
    Future<CreatedReservation> reserve(
      SampleShopRepository shop,
      int n, {
      int quantity = 1,
      PayWith payWith = PayWith.counter,
      String? key,
    }) => shop.reserve(
      itemId: item(n),
      quantity: quantity,
      payWith: payWith,
      idempotencyKey: key ?? newIdempotencyKey(),
    );

    Matcher refuses(ShopError error) =>
        throwsA(isA<ShopException>().having((e) => e.error, 'error', error));

    test('takes points and stock once for the same key', () async {
      final shop = sample();
      for (var i = 0; i < 2; i++) {
        final made = await reserve(
          shop,
          7,
          quantity: 2,
          payWith: PayWith.points,
          key: 'same',
        );
        expect(made.number, 'R-0044');
        expect(made.pointsSpent, 600);
        expect(made.amountDue, 0);
      }
      expect((await shop.getWallet()).balance, 1340);
      expect((await shop.getItem(item(7))).availableQuantity, 16);
    });

    test('refuses like the contract', () async {
      final shop = sample();
      expect(reserve(shop, 6), refuses(ShopError.outOfStock));
      expect(
        reserve(shop, 7, quantity: 3),
        refuses(ShopError.quantityAboveMax),
      );
      expect(
        reserve(shop, 4, payWith: PayWith.points),
        refuses(ShopError.pointsNotAccepted),
      );
      for (var i = 0; i < 3; i++) {
        await reserve(shop, 7, quantity: 2, payWith: PayWith.points);
      }
      expect(
        reserve(shop, 7, payWith: PayWith.points),
        refuses(ShopError.insufficientPoints),
      );
    });
  });

  Future<ProviderContainer> openReserve(
    WidgetTester tester,
    int n, {
    int quantity = 1,
    String language = 'en',
    double textScale = 1,
    SampleShopRepository? repository,
  }) async {
    final container = ProviderContainer(
      overrides: [
        shopRepositoryProvider.overrideWithValue(repository ?? sample()),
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
    container
        .read(routerProvider)
        .go(AppRoutes.reserveShopItem(item(n), quantity: quantity));
    await tester.pumpAndSettle();
    return container;
  }

  Future<void> confirm(WidgetTester tester) async {
    final button = find.text('Confirm reservation');
    await tester.scrollUntilVisible(
      button,
      100,
      scrollable: find.byType(Scrollable).last,
    );
    await tester.pumpAndSettle();
    await tester.tap(button);
    await tester.pumpAndSettle();
  }

  testWidgets('pays at the counter unless points are chosen', (tester) async {
    await openReserve(tester, 7, quantity: 2);
    expect(find.textContaining('Your balance: 1,940 pts'), findsOneWidget);
    expect(find.textContaining('Balance after: 1,340 pts'), findsOneWidget);
    await confirm(tester);
    expect(find.text('Reservation R-0044'), findsOneWidget);
    expect(find.text(r'$30.00 to pay at the counter'), findsOneWidget);
  });

  testWidgets('pays with points and shows the new balance', (tester) async {
    final container = await openReserve(tester, 1);
    await tester.tap(find.text('Use points'));
    await tester.pumpAndSettle();
    await confirm(tester);
    expect(find.text('Paid with 75 pts'), findsOneWidget);
    expect(find.text('Your balance: 1,865 pts'), findsOneWidget);
    expect((await container.read(shopWalletProvider.future)).balance, 1865);
  });

  testWidgets('a quantity above the maximum is refused', (tester) async {
    await openReserve(tester, 7, quantity: 3);
    await tester.drag(find.byType(Scrollable).last, const Offset(0, -800));
    await tester.pumpAndSettle();
    expect(find.textContaining('up to 2 of this product'), findsOneWidget);
    expect(tester.widget<AppButton>(find.byType(AppButton)).onPressed, isNull);
  });

  testWidgets('points are off for a product without a points price', (
    tester,
  ) async {
    await openReserve(tester, 4);
    expect(find.textContaining("can't be paid with points"), findsOneWidget);
    await tester.tap(find.text('Use points'));
    await confirm(tester);
    expect(find.text(r'$1.50 to pay at the counter'), findsOneWidget);
  });

  testWidgets('a retry after a lost answer does not reserve twice', (
    tester,
  ) async {
    final shop = _LostAnswer();
    await openReserve(tester, 7, repository: shop);
    await confirm(tester);
    expect(find.textContaining("won't be reserved twice"), findsOneWidget);
    await confirm(tester);
    expect(find.text('Reservation R-0044'), findsOneWidget);
    expect(shop.keys.toSet(), hasLength(1));
    final left = await tester.runAsync(() => shop.getItem(item(7)));
    expect(left!.availableQuantity, 17);
  });

  for (final language in ['en', 'ar']) {
    testWidgets('fits with large text ($language)', (tester) async {
      await openReserve(tester, 1, language: language, textScale: 2);
      await tester.drag(find.byType(Scrollable).last, const Offset(0, -4000));
      await tester.pumpAndSettle();
      await tester.tap(find.byType(AppButton));
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      expect(find.textContaining('R-0044'), findsOneWidget);
    });
  }
}
