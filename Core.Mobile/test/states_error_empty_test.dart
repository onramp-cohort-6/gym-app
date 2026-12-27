import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/badges/badges_models.dart';
import 'package:gymhive/features/badges/badges_providers.dart';
import 'package:gymhive/features/badges/badges_repository.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_providers.dart';
import 'package:gymhive/features/points/points_repository.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/features/shop/shop_repository.dart';

const _active = SessionState(
  signedIn: true,
  membershipStatus: MembershipStatus.active,
);

/// A shop whose every call fails, or that has nothing to show.
class _Shop implements ShopRepository {
  _Shop({required this.fails});

  final bool fails;

  @override
  bool get usesSampleData => false;

  @override
  Future<List<ShopCategory>> getCategories() async => _answer(const []);

  @override
  Future<ShopItemsPage> getItems({
    required int page,
    String? categoryId,
  }) async => _answer(const ShopItemsPage(items: [], page: 1, totalPages: 1));

  @override
  Future<ShopItemDetails> getItem(String id) async => _answer(null);

  @override
  Future<CreatedReservation> reserve({
    required String itemId,
    required int quantity,
    required PayWith payWith,
    required String idempotencyKey,
  }) async => _answer(null);

  @override
  Future<ShopReservationsPage> getReservations(
    ReservationView view, {
    String? cursor,
  }) async => _answer(const ShopReservationsPage(items: [], nextCursor: null));

  @override
  Future<int> cancelReservation(String id) async => _answer(null);

  @override
  Future<ShopWallet> getWallet() async =>
      _answer(const ShopWallet(balance: 0, currency: 'USD'));

  /// Fails when asked to, or when it has no empty answer to give.
  T _answer<T>(Object? value) {
    if (fails || value is! T) throw StateError('offline');
    return value;
  }
}

class _Points implements PointsRepository {
  @override
  bool get usesSampleData => false;

  @override
  Future<MyPoints> getMyPoints() async => throw StateError('offline');

  @override
  Future<PointsTransactionsPage> getTransactions({
    String? cursor,
    PointsDirection? direction,
  }) async => throw StateError('offline');
}

class _Badges implements BadgesRepository {
  @override
  bool get usesSampleData => false;

  @override
  Future<MyBadges> getMyBadges() async => throw StateError('offline');
}

const _tryAgain = {'en': 'Try again', 'ar': 'إعادة المحاولة'};
const _shopEmpty = {
  'en': 'No products here right now',
  'ar': 'لا توجد منتجات هنا حاليًا',
};
const _noReservations = {
  'en': 'No reservations to collect',
  'ar': 'لا توجد حجوزات للاستلام',
};

void main() {
  /// Opens [route] on a small phone with large text.
  Future<ProviderContainer> open(
    WidgetTester tester,
    String route,
    String language, {
    ShopRepository? shop,
  }) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(320, 640);
    tester.platformDispatcher.textScaleFactorTestValue = 1.5;
    addTearDown(tester.view.reset);
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    final container = ProviderContainer(
      overrides: [
        shopRepositoryProvider.overrideWithValue(shop ?? _Shop(fails: true)),
        pointsRepositoryProvider.overrideWithValue(_Points()),
        badgesRepositoryProvider.overrideWithValue(_Badges()),
      ],
    );
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(Locale(language));
    container.read(sessionProvider.notifier).set(_active);
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    container.read(routerProvider).go(route);
    await tester.pump();
    expect(tester.takeException(), isNull, reason: 'loading');
    await tester.pumpAndSettle(const Duration(seconds: 2));
    expect(tester.takeException(), isNull, reason: 'settled');
    return container;
  }

  final errorScreens = {
    'shop': AppRoutes.shop,
    'product': AppRoutes.shopItem('s1'),
    'reserve': AppRoutes.reserveShopItem('s1'),
    'my reservations': AppRoutes.reservations,
    'points': AppRoutes.points,
    'points history': AppRoutes.pointsHistory,
    'badges': AppRoutes.badges,
  };

  for (final language in ['en', 'ar']) {
    for (final MapEntry(key: name, value: route) in errorScreens.entries) {
      testWidgets('$name shows an error with a retry in $language', (
        tester,
      ) async {
        await open(tester, route, language);
        final retry = find.text(_tryAgain[language]!);
        expect(retry, findsOneWidget, reason: 'a retry button');
        await tester.tap(retry);
        await tester.pumpAndSettle(const Duration(seconds: 2));
        expect(tester.takeException(), isNull, reason: 'after retry');
      });
    }

    testWidgets('shop says when there are no products in $language', (
      tester,
    ) async {
      await open(tester, AppRoutes.shop, language, shop: _Shop(fails: false));
      expect(find.text(_shopEmpty[language]!), findsOneWidget);
    });

    testWidgets('my reservations says when there are none in $language', (
      tester,
    ) async {
      await open(
        tester,
        AppRoutes.reservations,
        language,
        shop: _Shop(fails: false),
      );
      expect(find.text(_noReservations[language]!), findsOneWidget);
    });
  }
}
