import 'package:gymhive/features/check_in/check_in_messages.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Screen 20: a refused check-in, its reason and the next step.
class CheckInRefusedView extends StatelessWidget {
  const CheckInRefusedView({
    required this.message,
    required this.icon,
    required this.isInformation,
    required this.onNextStep,
    required this.onHome,
    super.key,
  });

  final RefusalMessage message;
  final IconData icon;

  /// "Already checked in" is information, not an error.
  final bool isInformation;

  /// Null hides the next-step button, for a step the app can't do yet.
  final VoidCallback? onNextStep;
  final VoidCallback onHome;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final showNextStep =
        onNextStep != null && message.nextStep != RefusalNextStep.goHome;

    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.page),
      children: [
        const SizedBox(height: AppSpacing.xl),
        Icon(
          icon,
          size: AppSizes.iconLg,
          color: isInformation ? AppColors.accent : AppColors.errorForeground,
        ),
        const SizedBox(height: AppSpacing.md),
        Center(
          child: AppStatusBadge(
            label: isInformation
                ? l10n.checkInNoNewPoints
                : l10n.checkInRefusedNoPoints,
            status: isInformation ? AppStatus.accent : AppStatus.error,
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        Text(
          message.title,
          textAlign: TextAlign.center,
          style: textTheme.headlineLarge,
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          message.message,
          textAlign: TextAlign.center,
          style: textTheme.bodyMedium?.copyWith(
            color: AppColors.onSurfaceVariant,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        if (showNextStep) ...[
          AppButton(
            label: message.actionLabel,
            icon: message.nextStep == RefusalNextStep.scanAgain
                ? Symbols.qr_code_scanner
                : Symbols.settings,
            onPressed: onNextStep,
          ),
          const SizedBox(height: AppSpacing.sm),
        ],
        AppButton(
          label: l10n.checkInBackHome,
          variant: showNextStep
              ? AppButtonVariant.secondary
              : AppButtonVariant.primary,
          onPressed: onHome,
        ),
      ],
    );
  }
}
