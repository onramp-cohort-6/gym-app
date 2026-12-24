import 'package:gymhive/features/shop/sections/shop_item_card.dart';
import 'package:gymhive/features/shop/sections/shop_photo.dart';
import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The content of screen 39. It keeps the chosen quantity.
class ProductView extends StatefulWidget {
  const ProductView({
    required this.item,
    required this.categoryName,
    required this.wallet,
    required this.usesSampleData,
    required this.onReserve,
    super.key,
  });

  final ShopItemDetails item;
  final String? categoryName;

  /// Null until it is loaded.
  final ShopWallet? wallet;
  final bool usesSampleData;
  final ValueChanged<int> onReserve;

  @override
  State<ProductView> createState() => _ProductViewState();
}

class _ProductViewState extends State<ProductView> {
  int _chosen = 1;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final item = widget.item;
    final wallet = widget.wallet;
    final pointsPrice = item.pointsPrice;
    // The stock may have dropped since the quantity was chosen.
    final quantity = item.canReserve ? _chosen.clamp(1, item.maxQuantity) : 1;

    return ListView(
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
            if (widget.usesSampleData)
              AppBanner(message: l10n.sampleDataMessage),
            ClipRRect(
              borderRadius: AppRadii.lg,
              child: AspectRatio(
                aspectRatio: 16 / 9,
                child: ShopPhoto(url: item.photoUrl),
              ),
            ),
            Wrap(
              spacing: AppSpacing.sm,
              runSpacing: AppSpacing.sm,
              children: [
                if (widget.categoryName case final name?)
                  AppStatusBadge(label: name),
                ShopStockBadge(
                  isInStock: item.isInStock,
                  available: item.availableQuantity,
                ),
              ],
            ),
            Text(item.name, style: textTheme.headlineLarge),
            Text(
              l10n.shopAtCounter(
                shopMoney(context, item.price, wallet?.currency),
              ),
              style: textTheme.headlineSmall?.tabular,
            ),
            Text(
              pointsPrice == null
                  ? l10n.shopCounterOnly
                  : l10n.shopOrPoints(shopPoints(context, pointsPrice)),
              style: textTheme.titleMedium?.tabular.copyWith(
                color: AppColors.onSurfaceVariant,
              ),
            ),
            if (item.description case final description?)
              Text(description, style: textTheme.bodyLarge),
            if (item.canReserve)
              _QuantityCard(
                quantity: quantity,
                max: item.maxQuantity,
                onChanged: (value) => setState(() => _chosen = value),
              )
            else
              AppBanner(
                message: l10n.shopOutOfStockMessage,
                status: AppStatus.warning,
              ),
            if (item.canReserve &&
                pointsPrice != null &&
                wallet != null &&
                pointsPrice * quantity > wallet.balance)
              AppBanner(message: l10n.shopNotEnoughPoints),
            _RulesCard(item: item),
            AppButton(
              label: item.canReserve ? l10n.shopReserve : l10n.shopOutOfStock,
              onPressed: item.canReserve
                  ? () => widget.onReserve(quantity)
                  : null,
            ),
          ],
        ),
      ],
    );
  }
}

class _QuantityCard extends StatelessWidget {
  const _QuantityCard({
    required this.quantity,
    required this.max,
    required this.onChanged,
  });

  final int quantity;
  final int max;
  final ValueChanged<int> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      child: Row(
        spacing: AppSpacing.sm,
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(l10n.shopQuantity, style: textTheme.titleMedium),
                Text(
                  l10n.shopQuantityMax(shopNumber(context, max)),
                  style: textTheme.bodySmall?.copyWith(
                    color: AppColors.onSurfaceVariant,
                  ),
                ),
              ],
            ),
          ),
          AppIconButton(
            icon: Symbols.remove,
            label: l10n.shopQuantityLess,
            isFilled: true,
            onPressed: quantity > 1 ? () => onChanged(quantity - 1) : null,
          ),
          Semantics(
            liveRegion: true,
            child: Text(
              shopNumber(context, quantity),
              style: textTheme.headlineSmall?.tabular,
            ),
          ),
          AppIconButton(
            icon: Symbols.add,
            label: l10n.shopQuantityMore,
            isFilled: true,
            onPressed: quantity < max ? () => onChanged(quantity + 1) : null,
          ),
        ],
      ),
    );
  }
}

/// How long it is held, where to collect it and whether it can be cancelled.
class _RulesCard extends StatelessWidget {
  const _RulesCard({required this.item});

  final ShopItemDetails item;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final rules = [
      (
        Symbols.schedule,
        l10n.shopHeldTitle,
        l10n.shopHeldMessage(item.reservationValidHours),
      ),
      (Symbols.storefront, l10n.shopCollectTitle, l10n.shopCollectMessage),
      (
        Symbols.undo,
        l10n.shopCancelTitle,
        item.memberMayCancel
            ? l10n.shopCancelAllowed
            : l10n.shopCancelNotAllowed,
      ),
    ];
    return AppCard(
      child: Column(
        spacing: AppSpacing.lg,
        children: [
          for (final (icon, title, message) in rules)
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.md,
              children: [
                Icon(icon, color: AppColors.accent),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(title, style: textTheme.titleSmall),
                      Text(
                        message,
                        style: textTheme.bodySmall?.copyWith(
                          color: AppColors.onSurfaceVariant,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
        ],
      ),
    );
  }
}
