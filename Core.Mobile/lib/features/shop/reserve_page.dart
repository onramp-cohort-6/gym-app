import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/product_page.dart';
import 'package:gymhive/features/shop/reserve_controller.dart';
import 'package:gymhive/features/shop/sections/reserve_done_view.dart';
import 'package:gymhive/features/shop/sections/reserve_form.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 40: choose how to pay and confirm, then the reservation number.
class ReservePage extends ConsumerWidget {
  const ReservePage({required this.itemId, required this.quantity, super.key});

  final String itemId;
  final int quantity;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(shopRepositoryProvider);
    final appBar = AppTopBar(title: l10n.screenReserveProduct);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    final wallet = ref.watch(shopWalletProvider).value;
    final state = ref.watch(reserveControllerProvider(itemId));
    // The result stays while the product reloads behind it.
    final content = switch ((state, ref.watch(shopItemProvider(itemId)))) {
      (ReserveDone(:final reservation), _) => ReserveDoneView(
        reservation: reservation,
        currency: wallet?.currency,
        onViewReservations: () => context.go(AppRoutes.reservations),
        onBackToShop: () => context.go(AppRoutes.shop),
      ),
      (_, AsyncValue(:final value?)) => ReserveForm(
        item: value,
        quantity: quantity < 1 ? 1 : quantity,
        wallet: wallet,
        state: state,
        onConfirm: (payWith) => ref
            .read(reserveControllerProvider(itemId).notifier)
            .reserve(quantity: quantity < 1 ? 1 : quantity, payWith: payWith),
      ),
      _ => null,
    };
    return Scaffold(
      appBar: appBar,
      body: content != null
          ? ListView(
              padding: EdgeInsetsDirectional.fromSTEB(
                AppSpacing.page,
                AppSpacing.sm,
                AppSpacing.page,
                AppSpacing.page + MediaQuery.paddingOf(context).bottom,
              ),
              children: [
                if (repository.usesSampleData) ...[
                  AppBanner(message: l10n.sampleDataMessage),
                  const SizedBox(height: AppSpacing.md),
                ],
                content,
              ],
            )
          : switch (ref.watch(shopItemProvider(itemId))) {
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
