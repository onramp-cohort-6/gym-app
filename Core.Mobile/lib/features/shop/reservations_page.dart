import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/shop/reservations_providers.dart';
import 'package:gymhive/features/shop/sections/reservation_card.dart';
import 'package:gymhive/features/shop/shop_format.dart';
import 'package:gymhive/features/shop/shop_models.dart';
import 'package:gymhive/features/shop/shop_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 41: reservations to collect, and the past ones.
class ReservationsPage extends ConsumerWidget {
  const ReservationsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(shopRepositoryProvider);
    final appBar = AppTopBar(title: l10n.screenMyReservations);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    final view = ref.watch(reservationViewProvider);
    final currency = ref.watch(shopWalletProvider).value?.currency;
    final provider = shopReservationsProvider(view);
    final isActive = view == ReservationView.active;
    return Scaffold(
      appBar: appBar,
      body: RefreshIndicator(
        onRefresh: () => ref.refresh(provider.future),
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
                AppTabs(
                  labels: [l10n.reservationsActive, l10n.reservationsHistory],
                  selectedIndex: view.index,
                  onSelected: (index) => ref
                      .read(reservationViewProvider.notifier)
                      .select(ReservationView.values[index]),
                ),
                ...switch (ref.watch(provider)) {
                  AsyncValue(:final value?) when value.items.isEmpty => [
                    AppStateView.empty(
                      icon: isActive ? Symbols.shopping_bag : Symbols.history,
                      title: isActive
                          ? l10n.reservationsActiveEmpty
                          : l10n.reservationsHistoryEmpty,
                      message: isActive
                          ? l10n.reservationsActiveEmptyMessage
                          : l10n.reservationsHistoryEmptyMessage,
                      actionLabel: isActive ? l10n.reservationsGoToShop : null,
                      onAction: isActive
                          ? () => context.go(AppRoutes.shop)
                          : null,
                    ),
                  ],
                  AsyncValue(:final value?) => [
                    for (final reservation in value.items)
                      ReservationCard(
                        reservation: reservation,
                        currency: currency,
                        now: DateTime.now(),
                        isCancelling:
                            ref.watch(cancelReservationProvider) ==
                            reservation.id,
                        onCancel: () => _cancel(context, ref, reservation),
                      ),
                    if (value.nextCursor != null)
                      AppButton(
                        label: l10n.reservationsShowMore,
                        variant: AppButtonVariant.secondary,
                        onPressed: ref.read(provider.notifier).loadMore,
                      ),
                  ],
                  AsyncError() => [
                    AppStateView.error(
                      onRetry: () => ref.invalidate(provider),
                      isCompact: true,
                    ),
                  ],
                  _ => const [AppSkeletonCard()],
                },
              ],
            ),
          ],
        ),
      ),
    );
  }

  static Future<void> _cancel(
    BuildContext context,
    WidgetRef ref,
    ShopReservation reservation,
  ) async {
    final l10n = AppLocalizations.of(context);
    final controller = ref.read(cancelReservationProvider.notifier);
    if (!await showCancelSheet(context, reservation)) return;
    String message;
    var status = AppStatus.error;
    try {
      final points = await controller.cancel(reservation.id);
      if (points == null || !context.mounted) return;
      status = AppStatus.success;
      message = points == 0
          ? l10n.reservationCancelled
          : l10n.reservationCancelledPoints(shopPoints(context, points));
    } on ShopException catch (exception) {
      message = switch (exception.error) {
        ShopError.cancelNotAllowed => l10n.shopCancelNotAllowed,
        ShopError.reservationNotOpen ||
        ShopError.reservationNotFound => l10n.reservationNotOpen,
        _ => l10n.reservationCancelFailed,
      };
    } catch (_) {
      message = l10n.reservationCancelFailed;
    }
    if (context.mounted) showAppSnackBar(context, message, status: status);
  }
}
