import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/sections/product_view.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 39: one product, its rules and how many to reserve.
class ProductPage extends ConsumerWidget {
  const ProductPage({required this.itemId, super.key});

  final String itemId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(shopRepositoryProvider);
    final appBar = AppTopBar(title: l10n.screenProductDetail);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    return Scaffold(
      appBar: appBar,
      body: switch (ref.watch(shopItemProvider(itemId))) {
        AsyncData(:final value) => ProductView(
          item: value,
          categoryName: ref
              .watch(shopCategoriesProvider)
              .value
              ?.where((category) => category.id == value.categoryId)
              .firstOrNull
              ?.name,
          wallet: ref.watch(shopWalletProvider).value,
          usesSampleData: repository.usesSampleData,
          onReserve: (quantity) =>
              context.go(AppRoutes.reserveShopItem(itemId, quantity: quantity)),
        ),
        AsyncError(error: ShopException(error: ShopError.itemNotFound)) =>
          const ShopItemGone(),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(shopItemProvider(itemId)),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }
}

/// Shown for a product the gym no longer has.
class ShopItemGone extends StatelessWidget {
  const ShopItemGone({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AppStateView.empty(
      icon: Symbols.inventory_2,
      title: l10n.shopItemGoneTitle,
      message: l10n.shopItemGoneMessage,
      actionLabel: l10n.shopBackToShop,
      onAction: () => context.go(AppRoutes.shop),
    );
  }
}
