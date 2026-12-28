import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/services/sections/booking_card.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/features/services/services_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The member's bookings in three lists, with withdraw and cancel requests.
class MyBookingsPage extends ConsumerStatefulWidget {
  const MyBookingsPage({super.key});

  @override
  ConsumerState<MyBookingsPage> createState() => _MyBookingsPageState();
}

class _MyBookingsPageState extends ConsumerState<MyBookingsPage> {
  MyBookingView _view = MyBookingView.upcoming;

  /// The view whose next page is being read, for the spinner on Show more.
  MyBookingView? _loadingMore;

  Future<void> _change(MyBooking booking, {required bool withdraw}) async {
    final l10n = AppLocalizations.of(context);
    final confirmed = await showAppConfirmDialog(
      context,
      title: withdraw ? l10n.bookingWithdrawTitle : l10n.bookingCancelTitle,
      message: withdraw
          ? l10n.bookingWithdrawMessage
          : l10n.bookingCancelMessage,
      confirmLabel: withdraw ? l10n.bookingWithdraw : l10n.bookingRequestCancel,
      isDestructive: true,
    );
    if (!confirmed || !mounted) return;
    final result = await changeBooking(ref, booking, withdraw: withdraw);
    if (!mounted) return;
    final (message, status) = switch (result) {
      BookingActionResult.withdrawn => (
        l10n.bookingWithdrawn,
        AppStatus.success,
      ),
      BookingActionResult.cancelled => (
        l10n.bookingCancelled,
        AppStatus.success,
      ),
      // Inside the cancel window: staff still have to decide.
      BookingActionResult.cancelRequested => (
        l10n.bookingCancelRequested,
        AppStatus.success,
      ),
      BookingActionResult.refused => (l10n.bookingActionError, AppStatus.error),
      BookingActionResult.network => (l10n.bookErrorNetwork, AppStatus.error),
    };
    showAppSnackBar(context, message, status: status);
  }

  Future<void> _loadMore() async {
    if (_loadingMore == _view) return;
    final message = AppLocalizations.of(context).bookingsLoadMoreError;
    final view = _view;
    setState(() => _loadingMore = view);
    final ok = await ref.read(myBookingsProvider(view).notifier).loadMore();
    if (!mounted) return;
    if (_loadingMore == view) setState(() => _loadingMore = null);
    if (ok) return;
    showAppSnackBar(context, message, status: AppStatus.error);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final bookings = ref.watch(myBookingsProvider(_view));
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenMyBookings),
      body: SafeArea(
        top: false,
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
              child: AppTabs(
                labels: [
                  l10n.bookingsTabUpcoming,
                  l10n.bookingsTabPending,
                  l10n.bookingsTabHistory,
                ],
                selectedIndex: _view.index,
                onSelected: (i) =>
                    setState(() => _view = MyBookingView.values[i]),
              ),
            ),
            Expanded(
              child: switch (bookings) {
                AsyncData(:final value) when value.items.isEmpty =>
                  AppStateView.empty(
                    icon: Symbols.event_busy,
                    title: l10n.bookingsEmptyTitle,
                    message: l10n.bookingsEmptyMessage,
                    actionLabel: l10n.bookingsBrowse,
                    onAction: () => context.push(AppRoutes.services),
                  ),
                AsyncData(:final value) => RefreshIndicator(
                  onRefresh: () =>
                      ref.refresh(myBookingsProvider(_view).future),
                  child: ListView(
                    physics: const AlwaysScrollableScrollPhysics(),
                    padding: const EdgeInsetsDirectional.fromSTEB(
                      AppSpacing.lg,
                      0,
                      AppSpacing.lg,
                      AppSpacing.lg,
                    ),
                    children: [
                      AppBanner(message: l10n.bookingsAttendanceInfo),
                      const SizedBox(height: AppSpacing.md),
                      for (final booking in value.items) ...[
                        BookingCard(
                          booking: booking,
                          onWithdraw: () => _change(booking, withdraw: true),
                          onRequestCancel: () =>
                              _change(booking, withdraw: false),
                        ),
                        const SizedBox(height: AppSpacing.md),
                      ],
                      if (value.nextCursor != null)
                        AppButton(
                          label: l10n.bookingsLoadMore,
                          variant: AppButtonVariant.secondary,
                          isLoading: _loadingMore == _view,
                          onPressed: _loadMore,
                        ),
                    ],
                  ),
                ),
                AsyncError() => AppStateView.error(
                  onRetry: () => ref.invalidate(myBookingsProvider),
                ),
                _ => ListView(
                  physics: const NeverScrollableScrollPhysics(),
                  children: const [AppSkeletonCard(), AppSkeletonCard()],
                ),
              },
            ),
          ],
        ),
      ),
    );
  }
}
