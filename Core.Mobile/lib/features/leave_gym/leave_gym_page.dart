import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/features/leave_gym/leave_gym_providers.dart';
import 'package:gymhive/features/leave_gym/sections/content_choice.dart';
import 'package:gymhive/features/leave_gym/sections/left_view.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart' show ApiException;
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The refusals that have their own message.
const _refusals = {'Workspace.SoleAdmin', 'Coach.HasFutureSessions'};

/// Leaving the active gym, with the choice to hide the member's content.
class LeaveGymPage extends ConsumerWidget {
  const LeaveGymPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final info = ref.watch(leaveGymInfoProvider);
    final status = ref.watch(leaveGymProvider);
    final choice = ref.watch(contentChoiceProvider);

    Future<void> confirm(String gym) async {
      final ok = await showAppConfirmDialog(
        context,
        title: l10n.leaveConfirmTitle(gym),
        message: choice == ContentChoice.hide
            ? l10n.leaveConfirmHide
            : l10n.leaveConfirmKeep,
        confirmLabel: l10n.leaveConfirm,
        isDestructive: true,
      );
      if (!ok || !context.mounted) return;
      await ref.read(leaveGymProvider.notifier).leave();
      if (!context.mounted) return;
      if (ref.read(leaveGymProvider) == LeaveStatus.failure) {
        final error = ref.read(leaveGymProvider.notifier).error;
        showAppSnackBar(
          context,
          error is ApiException && _refusals.contains(error.code)
              ? apiErrorMessage(l10n, error)
              : l10n.leaveError,
          status: AppStatus.error,
        );
      }
    }

    Future<void> retrySwitch() async {
      final ok = await ref.read(leaveGymProvider.notifier).retrySwitch();
      if (ok || !context.mounted) return;
      showAppSnackBar(context, l10n.switcherError, status: AppStatus.error);
    }

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenLeaveGym),
      body: SafeArea(
        top: false,
        child: switch (info) {
          AsyncData(:final value) when status == LeaveStatus.left => LeftView(
            gymName: value.gymName,
            nowIn: ref.watch(leaveNextGymProvider)?.name,
            switchFailed: ref.watch(leaveNextGymProvider)?.switched == false,
            retrying: ref.watch(retryingSwitchProvider),
            onRetry: retrySwitch,
            // Back to the switcher, as the ticket asks.
            onSwitch: () {
              context.go(AppRoutes.home);
              context.push(AppRoutes.gymSwitcher);
            },
            onJoin: () => context.push(AppRoutes.joinGym),
          ),
          AsyncData(:final value) => ListView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            children: [
              Text(
                l10n.leaveTitle(value.gymName),
                style: Theme.of(context).textTheme.headlineSmall,
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(l10n.leaveLoseAccess(value.gymName)),
              const SizedBox(height: AppSpacing.md),
              AppBanner(message: l10n.leaveAccountKept),
              const SizedBox(height: AppSpacing.lg),
              Text(
                l10n.leaveContentTitle,
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: AppSpacing.sm),
              ContentChoiceList(
                selected: choice,
                onSelected: ref.read(contentChoiceProvider.notifier).choose,
              ),
              const SizedBox(height: AppSpacing.xl),
              AppButton(
                label: l10n.leaveConfirm,
                icon: Symbols.logout,
                isLoading: status == LeaveStatus.leaving,
                onPressed: () => confirm(value.gymName),
              ),
              const SizedBox(height: AppSpacing.sm),
              AppButton(
                label: l10n.cancel,
                variant: AppButtonVariant.secondary,
                onPressed: () => context.pop(),
              ),
            ],
          ),
          AsyncError() => AppStateView.error(
            onRetry: () => ref.invalidate(leaveGymInfoProvider),
          ),
          _ => const Column(children: [AppSkeletonCard(), AppSkeletonCard()]),
        },
      ),
    );
  }
}
