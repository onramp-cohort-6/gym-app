import 'package:gymhive/features/shop/sections/shop_photo.dart';
import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One product in the shop grid. All of it opens the product.
class ShopItemCard extends StatelessWidget {
  const ShopItemCard({
    required this.item,
    required this.currency,
    required this.onTap,
    super.key,
  });

  final ShopItem item;
  final String? currency;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final pointsPrice = item.pointsPrice;
    return AppCard(
      padding: EdgeInsetsDirectional.zero,
      onTap: onTap,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          AspectRatio(
            aspectRatio: 4 / 3,
            child: ShopPhoto(url: item.photoUrl),
          ),
          Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.md),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.xs,
              children: [
                ShopStockBadge(isInStock: item.isInStock),
                Text(item.name, style: textTheme.titleMedium),
                Text(
                  shopMoney(context, item.price, currency),
                  style: textTheme.titleSmall?.tabular,
                ),
                Text(
                  pointsPrice == null
                      ? l10n.shopCounterOnly
                      : l10n.shopOrPoints(shopPoints(context, pointsPrice)),
                  style: textTheme.bodySmall?.tabular.copyWith(
                    color: AppColors.onSurfaceVariant,
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

/// In stock or out of stock. [available] adds the count when the gym tracks it.
class ShopStockBadge extends StatelessWidget {
  const ShopStockBadge({required this.isInStock, this.available, super.key});

  final bool isInStock;
  final int? available;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final count = available;
    return AppStatusBadge(
      label: !isInStock
          ? l10n.shopOutOfStock
          : count == null
          ? l10n.shopInStock
          : l10n.shopAvailable(shopNumber(context, count)),
      status: isInStock ? AppStatus.success : AppStatus.error,
    );
  }
}
