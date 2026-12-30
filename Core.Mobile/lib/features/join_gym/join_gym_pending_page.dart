import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/join_gym/join_gym_models.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Shown while staff have not yet approved the member's request, and when they
/// declined it.
class JoinGymPendingPage extends ConsumerStatefulWidget {
  const JoinGymPendingPage({super.key});

  @override
  ConsumerState<JoinGymPendingPage> createState() => _JoinGymPendingPageState();
}

class _JoinGymPendingPageState extends ConsumerState<JoinGymPendingPage> {
  bool _isChecking = false;

  Future<void> _check() async {
    final l10n = AppLocalizations.of(context);
    setState(() => _isChecking = true);
    final status = await checkApproval(ref);
    if (!mounted) return;
    setState(() => _isChecking = false);
    if (status == RequestStatus.pending) {
      showAppSnackBar(context, l10n.pendingStillWaiting);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final gym =
        ref.watch(waitingGymProvider).value ?? ref.watch(pendingGymProvider);
    final isRejected = gym?.isRejected ?? false;
    final logo = gym?.logoUrl;
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenJoinPending),
      body: SafeArea(
        top: false,
        // Centred, and scrolls on a small phone or with large text.
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                if (gym?.name != null) ...[
                  Center(
                    child: AppAvatar(
                      name: gym!.name!,
                      size: 72,
                      image: logo == null ? null : NetworkImage(logo),
                    ),
                  ),
                  const SizedBox(height: AppSpacing.sm),
                  Text(
                    gym.name!,
                    textAlign: TextAlign.center,
                    style: textTheme.titleMedium,
                  ),
                  const SizedBox(height: AppSpacing.lg),
                ],
                Icon(
                  isRejected ? Symbols.cancel : Symbols.hourglass_top,
                  size: AppSizes.iconLg,
                  color: isRejected ? AppColors.error : AppColors.accent,
                ),
                const SizedBox(height: AppSpacing.lg),
                Text(
                  isRejected ? l10n.pendingRejectedTitle : l10n.pendingTitle,
                  textAlign: TextAlign.center,
                  style: textTheme.headlineSmall,
                ),
                const SizedBox(height: AppSpacing.sm),
                Text(
                  isRejected
                      ? l10n.pendingRejectedMessage
                      : (gym?.name == null
                            ? l10n.pendingMessage
                            : l10n.pendingMessageGym(gym!.name!)),
                  textAlign: TextAlign.center,
                  style: textTheme.bodyMedium,
                ),
                const SizedBox(height: AppSpacing.xl),
                if (isRejected)
                  AppButton(
                    label: l10n.pendingJoinAnother,
                    onPressed: () => leaveRejectedRequest(ref),
                  )
                else if (ref.watch(approvalCheckAvailableProvider))
                  AppButton(
                    label: l10n.pendingCheck,
                    variant: AppButtonVariant.secondary,
                    isLoading: _isChecking,
                    onPressed: _check,
                  ),
                TextButton(
                  onPressed: () => context.push(AppRoutes.joinRequests),
                  child: Text(l10n.screenJoinRequests),
                ),
                TextButton(
                  onPressed: () => context.push(AppRoutes.notices),
                  child: Text(l10n.notifications),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
