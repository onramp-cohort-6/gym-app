import 'package:gymhive/features/shop/reserve_controller.dart';
import 'package:gymhive/features/shop/sections/shop_photo.dart';
import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The product, the two ways to pay and the confirm button. It keeps the
/// chosen way to pay: the counter first, so points are never spent unasked.
class ReserveForm extends StatefulWidget {
  const ReserveForm({
    required this.item,
    required this.quantity,
    required this.wallet,
    required this.state,
    required this.onConfirm,
    super.key,
  });

  final ShopItemDetails item;
  final int quantity;

  /// Null until it is loaded. Points cannot be chosen before that.
  final ShopWallet? wallet;
  final ReserveState state;
  final ValueChanged<PayWith> onConfirm;

  @override
  State<ReserveForm> createState() => _ReserveFormState();
}

class _ReserveFormState extends State<ReserveForm> {
  PayWith _chosen = PayWith.counter;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final item = widget.item;
    final quantity = widget.quantity;
    final wallet = widget.wallet;
    final pointsPrice = item.pointsPrice;
    final pointsTotal = pointsPrice == null ? null : pointsPrice * quantity;
    final canUsePoints =
        pointsTotal != null && wallet != null && pointsTotal <= wallet.balance;
    final payWith = canUsePoints ? _chosen : PayWith.counter;

    final problem = _problem(context);
    final isSending = widget.state is ReserveSending;
    final canConfirm = item.canReserve && quantity <= item.maxQuantity;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        _ProductRow(item: item, quantity: quantity),
        Semantics(
          header: true,
          child: Text(
            l10n.shopPayTitle,
            style: Theme.of(context).textTheme.titleSmall,
          ),
        ),
        AppCard(
          padding: const EdgeInsetsDirectional.symmetric(
            vertical: AppSpacing.sm,
          ),
          child: RadioGroup<PayWith>(
            groupValue: payWith,
            onChanged: (value) {
              if (value != null && !isSending) setState(() => _chosen = value);
            },
            child: Column(
              children: [
                _PayOption(
                  value: PayWith.counter,
                  title: l10n.shopPayCounter,
                  lines: [
                    l10n.shopPayCounterHint(
                      shopMoney(
                        context,
                        item.price * quantity,
                        wallet?.currency,
                      ),
                    ),
                  ],
                ),
                _PayOption(
                  value: PayWith.points,
                  title: l10n.shopPayPoints,
                  isEnabled: canUsePoints,
                  lines: [
                    if (pointsTotal == null)
                      l10n.shopPointsNotAccepted
                    else
                      l10n.shopPayPointsHint(shopPoints(context, pointsTotal)),
                    if (wallet != null)
                      l10n.shopYourBalance(shopPoints(context, wallet.balance)),
                    if (canUsePoints)
                      l10n.shopBalanceAfter(
                        shopPoints(context, wallet.balance - pointsTotal),
                      ),
                  ],
                ),
              ],
            ),
          ),
        ),
        if (pointsTotal != null && wallet != null && !canUsePoints)
          AppBanner(message: l10n.shopNotEnoughPoints),
        AppCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            spacing: AppSpacing.xs,
            children: [
              Text(
                l10n.shopHeldTitle,
                style: Theme.of(context).textTheme.titleSmall,
              ),
              Text(l10n.shopHeldMessage(item.reservationValidHours)),
              Text(
                l10n.shopCollectHint,
                style: Theme.of(context).textTheme.bodySmall
                    ?.copyWith(color: AppColors.onSurfaceVariant),
              ),
            ],
          ),
        ),
        if (problem != null)
          AppBanner(message: problem, status: AppStatus.error),
        AppButton(
          label: l10n.shopConfirm,
          isLoading: isSending,
          onPressed: canConfirm ? () => widget.onConfirm(payWith) : null,
        ),
      ],
    );
  }

  /// What stops the reservation: what the product allows right now, else what
  /// the server answered.
  String? _problem(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final item = widget.item;
    if (!item.canReserve) return l10n.shopOutOfStockMessage;
    final tooMany = l10n.shopTooMany(shopNumber(context, item.maxQuantity));
    if (widget.quantity > item.maxQuantity) return tooMany;
    return switch (widget.state) {
      ReserveReady(connectionFailed: true) => l10n.shopReserveFailed,
      ReserveReady(:final refusal?) => switch (refusal) {
        ShopError.itemNotFound => l10n.shopItemGoneMessage,
        ShopError.outOfStock => l10n.shopOutOfStockMessage,
        ShopError.quantityAboveMax => tooMany,
        ShopError.insufficientPoints => l10n.shopNotEnoughPoints,
        ShopError.pointsNotAccepted => l10n.shopPointsNotAccepted,
        // The rest belong to cancelling.
        _ => l10n.errorMessage,
      },
      _ => null,
    };
  }
}

class _ProductRow extends StatelessWidget {
  const _ProductRow({required this.item, required this.quantity});

  final ShopItemDetails item;
  final int quantity;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      child: Row(
        spacing: AppSpacing.md,
        children: [
          ClipRRect(
            borderRadius: AppRadii.md,
            child: SizedBox.square(
              dimension: AppSizes.touchTarget,
              child: ShopPhoto(url: item.photoUrl),
            ),
          ),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(item.name, style: textTheme.titleMedium),
                Text(
                  AppLocalizations.of(context)
                      .shopQuantityValue(shopNumber(context, quantity)),
                  style: textTheme.bodySmall?.copyWith(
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

class _PayOption extends StatelessWidget {
  const _PayOption({
    required this.value,
    required this.title,
    required this.lines,
    this.isEnabled = true,
  });

  final PayWith value;
  final String title;
  final List<String> lines;
  final bool isEnabled;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return RadioListTile<PayWith>(
      value: value,
      enabled: isEnabled,
      activeColor: AppColors.accent,
      title: Text(title, style: textTheme.titleMedium),
      subtitle: Text(
        lines.join('\n'),
        style: textTheme.bodySmall?.tabular.copyWith(
          color: AppColors.onSurfaceVariant,
        ),
      ),
    );
  }
}
