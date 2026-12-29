import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Shown after the member left: the account is still there.
class LeftView extends StatelessWidget {
  const LeftView({
    required this.gymName,
    required this.onSwitch,
    required this.onJoin,
    this.nowIn,
    this.switchFailed = false,
    this.retrying = false,
    this.onRetry,
    super.key,
  });

  final String gymName;

  /// The gym the session moved to, when the member has another one.
  final String? nowIn;

  /// The leave worked but moving to [nowIn] failed: say so and offer a retry.
  final bool switchFailed;
  final bool retrying;
  final VoidCallback? onRetry;
  final VoidCallback onSwitch;
  final VoidCallback onJoin;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return Padding(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const Icon(
            Symbols.check_circle,
            size: AppSizes.iconLg,
            color: AppColors.successForeground,
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(
            l10n.leftTitle(gymName),
            textAlign: TextAlign.center,
            style: textTheme.headlineSmall,
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(
            l10n.leftMessage,
            textAlign: TextAlign.center,
            style: textTheme.bodyMedium,
          ),
          if (nowIn != null) ...[
            const SizedBox(height: AppSpacing.sm),
            Text(
              switchFailed
                  ? l10n.leftSwitchFailed(nowIn!)
                  : l10n.leftNowIn(nowIn!),
              textAlign: TextAlign.center,
              style: textTheme.titleSmall,
            ),
            if (switchFailed && onRetry != null) ...[
              const SizedBox(height: AppSpacing.sm),
              AppButton(
                label: l10n.leftSwitchRetry,
                variant: AppButtonVariant.secondary,
                isLoading: retrying,
                onPressed: onRetry,
              ),
            ],
          ],
          const SizedBox(height: AppSpacing.xl),
          AppButton(label: l10n.leftSwitch, onPressed: onSwitch),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: l10n.leftJoin,
            variant: AppButtonVariant.secondary,
            onPressed: onJoin,
          ),
        ],
      ),
    );
  }
}
