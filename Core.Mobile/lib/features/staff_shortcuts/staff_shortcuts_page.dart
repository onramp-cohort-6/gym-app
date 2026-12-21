import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/staff_shortcuts_provider.dart';
import 'package:gymhive/features/staff_shortcuts/sections/staff_count_tile.dart';
import 'package:gymhive/infrastructure/api/staff_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// What waits for staff in the active gym. Each row shows only when the API
/// gave its count, so staff see only what their permissions allow.
class StaffShortcutsPage extends ConsumerWidget {
  const StaffShortcutsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final provider = staffShortcutsProvider(ref.watch(activeGymIdProvider));
    final shortcuts = ref.watch(provider);
    void retry() => ref.invalidate(provider);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenStaffShortcuts),
      body: SafeArea(
        top: false,
        child: switch (shortcuts) {
          AsyncData(:final value?) => RefreshIndicator(
            onRefresh: () => ref.refresh(provider.future),
            child: ListView(
              physics: const AlwaysScrollableScrollPhysics(),
              padding: const EdgeInsetsDirectional.symmetric(
                vertical: AppSpacing.lg,
              ),
              children: [
                if (value.pendingBookings case final count?)
                  StaffCountTile(
                    icon: Symbols.pending_actions,
                    title: l10n.staffPendingBookings,
                    count: count,
                  ),
                if (value.openReservations case final count?)
                  StaffCountTile(
                    icon: Symbols.shopping_bag,
                    title: l10n.staffOpenReservations,
                    count: count,
                  ),
                if (value.todaysCheckIns case final count?)
                  StaffCountTile(
                    icon: Symbols.how_to_reg,
                    title: l10n.staffTodaysCheckIns,
                    count: count,
                  ),
              ],
            ),
          ),
          AsyncData() => const AppStateView.permissionDenied(),
          AsyncError(:final error)
              when error is ApiException && error.isNotBuilt =>
            const AppStateView.comingSoon(),
          AsyncError(:final error)
              when error is ApiException &&
                  error.kind == ApiFailureKind.network =>
            AppStateView.offline(onRetry: retry),
          AsyncError() => AppStateView.error(onRetry: retry),
          _ => const Column(
            children: [
              AppSkeletonListTile(),
              AppSkeletonListTile(),
              AppSkeletonListTile(),
            ],
          ),
        },
      ),
    );
  }
}
