import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_providers.dart';
import 'package:gymhive/features/gym_switcher/sections/gym_row.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Lists the member's gyms and switches the active one.
class GymSwitcherPage extends ConsumerWidget {
  const GymSwitcherPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final gyms = ref.watch(myGymsProvider);
    final switching = ref.watch(switchingGymProvider);

    Future<void> choose(GymMembership gym) async {
      final ok = await ref
          .read(switchingGymProvider.notifier)
          .switchTo(gym.workspaceId);
      if (!context.mounted) return;
      if (ok) {
        context.go(AppRoutes.home);
        showAppSnackBar(
          context,
          l10n.switcherSwitched(gym.title),
          status: AppStatus.success,
        );
      } else {
        showAppSnackBar(context, l10n.switcherError, status: AppStatus.error);
      }
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenGymSwitcher),
      body: SafeArea(
        top: false,
        child: switch (gyms) {
          AsyncData(:final value) when value.isEmpty => Column(
            children: [
              Expanded(
                child: AppStateView.empty(
                  title: l10n.switcherEmptyTitle,
                  message: l10n.switcherEmptyMessage,
                  icon: Symbols.fitness_center,
                  actionLabel: l10n.switcherJoinAnother,
                  onAction: () => context.push(AppRoutes.joinGym),
                ),
              ),
              const Padding(
                padding: EdgeInsetsDirectional.all(AppSpacing.lg),
                child: _BrowseGymsButton(),
              ),
            ],
          ),
          AsyncData(:final value) => ListView(
            padding: const EdgeInsetsDirectional.symmetric(
              vertical: AppSpacing.md,
            ),
            children: [
              for (final gym in value)
                GymRow(
                  gym: gym,
                  isSwitching: switching == gym.workspaceId,
                  onTap:
                      gym.isCurrent ||
                          !gym.isWorkspaceActive ||
                          gym.isPendingApproval
                      ? null
                      : () => choose(gym),
                ),
              Padding(
                padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
                child: Text(
                  l10n.switcherNote,
                  style: Theme.of(context).textTheme.bodySmall!
                      .copyWith(color: AppColors.onSurfaceVariant),
                ),
              ),
              Padding(
                padding: const EdgeInsetsDirectional.symmetric(
                  horizontal: AppSpacing.lg,
                ),
                child: AppButton(
                  label: l10n.switcherJoinAnother,
                  icon: Symbols.add,
                  variant: AppButtonVariant.secondary,
                  onPressed: () => context.push(AppRoutes.joinGym),
                ),
              ),
              const Padding(
                padding: EdgeInsetsDirectional.all(AppSpacing.lg),
                child: _BrowseGymsButton(),
              ),
            ],
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(myGymsProvider),
          ),
          _ => const _LoadingList(),
        },
      ),
    );
  }
}

/// Opens the public gym directory, and under it the waiting requests.
class _BrowseGymsButton extends StatelessWidget {
  const _BrowseGymsButton();

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.sm,
      children: [
        AppButton(
          label: l10n.screenBrowseGyms,
          icon: Symbols.search,
          variant: AppButtonVariant.secondary,
          onPressed: () => context.push(AppRoutes.directory),
        ),
        AppButton(
          label: l10n.screenJoinRequests,
          icon: Symbols.hourglass_top,
          variant: AppButtonVariant.secondary,
          onPressed: () => context.push(AppRoutes.joinRequests),
        ),
      ],
    );
  }
}

class _LoadingList extends StatelessWidget {
  const _LoadingList();

  @override
  Widget build(BuildContext context) => const Column(
    children: [
      AppSkeletonListTile(),
      AppSkeletonListTile(),
      AppSkeletonListTile(),
    ],
  );
}
