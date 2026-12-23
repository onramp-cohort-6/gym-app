import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/sections/shop_item_card.dart';
import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 38: the gym shop, with a category filter.
class ShopPage extends ConsumerWidget {
  const ShopPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(shopRepositoryProvider);
    if (repository == null) {
      return Scaffold(
        appBar: AppTopBar(title: l10n.screenGymShop),
        body: const AppStateView.comingSoon(),
      );
    }

    final wallet = ref.watch(shopWalletProvider).value;
    return Scaffold(
      appBar: AppTopBar(
        title: l10n.screenGymShop,
        actions: [
          AppIconButton(
            icon: Symbols.receipt_long,
            label: l10n.screenMyReservations,
            onPressed: () => context.go(AppRoutes.reservations),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: () {
          ref
            ..invalidate(shopCategoriesProvider)
            ..invalidate(shopWalletProvider);
          return ref.refresh(shopItemsProvider.future);
        },
        child: ListView(
          padding: EdgeInsetsDirectional.fromSTEB(
            AppSpacing.page,
            AppSpacing.sm,
            AppSpacing.page,
            AppSpacing.page + MediaQuery.paddingOf(context).bottom,
          ),
          children: [
            Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.md,
              children: [
                if (repository.usesSampleData)
                  AppBanner(message: l10n.sampleDataMessage),
                if (wallet != null) _BalanceCard(balance: wallet.balance),
                _CategoryFilter(
                  categories: ref.watch(shopCategoriesProvider).value ?? [],
                  selected: ref.watch(shopCategoryFilterProvider),
                  onSelected: ref
                      .read(shopCategoryFilterProvider.notifier)
                      .select,
                ),
                switch (ref.watch(shopItemsProvider)) {
                  AsyncData(:final value) when value.isEmpty =>
                    AppStateView.empty(
                      icon: Symbols.shopping_bag,
                      title: l10n.shopEmpty,
                      isCompact: true,
                    ),
                  AsyncData(:final value) => _ItemGrid(
                    items: value,
                    currency: wallet?.currency,
                  ),
                  AsyncError() => AppStateView.error(
                    onRetry: () => ref.invalidate(shopItemsProvider),
                    isCompact: true,
                  ),
                  _ => const AppSkeletonCard(),
                },
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _BalanceCard extends StatelessWidget {
  const _BalanceCard({required this.balance});

  final int balance;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final hint = textTheme.bodySmall?.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(l10n.shopBalance, style: hint),
          Text(
            shopPoints(context, balance),
            style: textTheme.headlineMedium?.tabular,
          ),
          Text(l10n.shopHint, style: hint),
        ],
      ),
    );
  }
}

class _CategoryFilter extends StatelessWidget {
  const _CategoryFilter({
    required this.categories,
    required this.selected,
    required this.onSelected,
  });

  final List<ShopCategory> categories;
  final String? selected;
  final ValueChanged<String?> onSelected;

  @override
  Widget build(BuildContext context) {
    return Wrap(
      spacing: AppSpacing.sm,
      children: [
        AppFilterChip(
          label: AppLocalizations.of(context).shopFilterAll,
          isSelected: selected == null,
          onSelected: (_) => onSelected(null),
        ),
        for (final category in categories)
          AppFilterChip(
            label: category.name,
            isSelected: selected == category.id,
            onSelected: (_) => onSelected(category.id),
          ),
      ],
    );
  }
}

/// Two products a row, each row as tall as its taller card.
class _ItemGrid extends StatelessWidget {
  const _ItemGrid({required this.items, required this.currency});

  final List<ShopItem> items;
  final String? currency;

  @override
  Widget build(BuildContext context) {
    return Column(
      spacing: AppSpacing.md,
      children: [
        for (var i = 0; i < items.length; i += 2)
          IntrinsicHeight(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.md,
              children: [
                for (final item in items.skip(i).take(2))
                  Expanded(
                    child: ShopItemCard(
                      item: item,
                      currency: currency,
                      onTap: () => context.go(AppRoutes.shopItem(item.id)),
                    ),
                  ),
                if (i + 1 >= items.length) const Expanded(child: SizedBox()),
              ],
            ),
          ),
      ],
    );
  }
}
