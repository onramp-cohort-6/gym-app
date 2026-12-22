import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/staff_shortcuts_provider.dart';
import 'package:gymhive/features/staff_shortcuts/sections/staff_count_tile.dart';
import 'package:gymhive/features/staff_shortcuts/staff_shortcuts_providers.dart';
import 'package:gymhive/infrastructure/api/staff_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// What waits for staff in the active gym. Each row shows only when the API
/// gave its count, so staff see only what their permissions allow.
class StaffShortcutsPage extends ConsumerStatefulWidget {
  const StaffShortcutsPage({super.key});

  @override
  ConsumerState<StaffShortcutsPage> createState() => _StaffShortcutsPageState();
}

class _StaffShortcutsPageState extends ConsumerState<StaffShortcutsPage> {
  @override
  void initState() {
    super.initState();
    // Profile keeps the counts it loaded, so read them again on every opening.
    // Not loaded yet (a deep link): the first watch below reads them anyway.
    final provider = staffShortcutsProvider(ref.read(activeGymIdProvider));
    if (!ref.read(provider.exist)) return;
    // Providers cannot be changed while the page is being built.
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) ref.invalidate(provider);
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final gymId = ref.watch(activeGymIdProvider);
    final provider = staffShortcutsProvider(gymId);
    final joinProvider = joinRequestCountProvider(gymId);
    final shortcuts = ref.watch(provider);
    void retry() => ref.invalidate(provider);
    Future<void> refresh() async {
      ref.invalidate(joinProvider);
      try {
        ref.invalidate(provider);
        await ref.read(provider.future);
      } on ApiException {
        // The page shows the failure from the provider's state.
      }
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenStaffShortcuts),
      body: SafeArea(
        top: false,
        child: switch (shortcuts) {
          AsyncData(:final value?) => RefreshIndicator(
            onRefresh: refresh,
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
                // The join requests list needs the same permission as check-ins.
                if (value.todaysCheckIns != null)
                  switch (ref.watch(joinProvider)) {
                    AsyncData(value: final count?) => StaffCountTile(
                      icon: Symbols.person_add,
                      title: l10n.staffJoinRequests,
                      count: count,
                    ),
                    AsyncData() => const SizedBox.shrink(),
                    AsyncError() => Padding(
                      padding: const EdgeInsetsDirectional.symmetric(
                        horizontal: AppSpacing.lg,
                      ),
                      child: AppStateView.error(
                        isCompact: true,
                        onRetry: () => ref.invalidate(joinProvider),
                      ),
                    ),
                    _ => const AppSkeletonListTile(),
                  },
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
