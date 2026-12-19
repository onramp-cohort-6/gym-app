import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/join_gym/join_gym_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Shown while staff have not yet approved the member's request.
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
    final approved = await checkApproval(ref);
    if (!mounted) return;
    setState(() => _isChecking = false);
    if (!approved) showAppSnackBar(context, l10n.pendingStillWaiting);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final gym = ref.watch(pendingGymProvider);
    return Scaffold(
      appBar: AppTopBar(title: l10n.screenJoinPending),
      body: SafeArea(
        top: false,
        child: Padding(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const Icon(
                Symbols.hourglass_top,
                size: AppSizes.iconLg,
                color: AppColors.accent,
              ),
              const SizedBox(height: AppSpacing.lg),
              Text(
                l10n.pendingTitle,
                textAlign: TextAlign.center,
                style: textTheme.headlineSmall,
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                gym == null ? l10n.pendingMessage : l10n.pendingMessageGym(gym),
                textAlign: TextAlign.center,
                style: textTheme.bodyMedium,
              ),
              const SizedBox(height: AppSpacing.xl),
              AppButton(
                label: l10n.pendingCheck,
                variant: AppButtonVariant.secondary,
                isLoading: _isChecking,
                onPressed: _check,
              ),
            ],
          ),
        ),
      ),
    );
  }
}
