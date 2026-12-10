import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/kit/widgets/app_button.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

enum _Kind { loading, empty, error, offline, comingSoon }

/// What a page or section shows when it has no content to show.
class AppStateView extends StatelessWidget {
  const AppStateView.loading({super.key})
    : _kind = _Kind.loading,
      title = null,
      message = null,
      icon = null,
      actionLabel = null,
      onAction = null;

  /// Nothing here yet. Say what will appear and, if possible, how to add it.
  const AppStateView.empty({
    required String this.title,
    this.message,
    this.icon = Symbols.inbox,
    this.actionLabel,
    this.onAction,
    super.key,
  }) : _kind = _Kind.empty;

  const AppStateView.error({
    this.message,
    required VoidCallback onRetry,
    super.key,
  }) : _kind = _Kind.error,
       title = null,
       icon = Symbols.error,
       actionLabel = null,
       onAction = onRetry;

  const AppStateView.offline({required VoidCallback onRetry, super.key})
    : _kind = _Kind.offline,
      title = null,
      message = null,
      icon = Symbols.wifi_off,
      actionLabel = null,
      onAction = onRetry;

  /// A feature that is not built or not switched on. Make no request for it.
  const AppStateView.comingSoon({this.message, super.key})
    : _kind = _Kind.comingSoon,
      title = null,
      icon = Symbols.schedule,
      actionLabel = null,
      onAction = null;

  final _Kind _kind;
  final String? title;
  final String? message;
  final IconData? icon;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    if (_kind == _Kind.loading) {
      return Center(
        child: Padding(
          padding: const EdgeInsetsDirectional.all(AppSpacing.xl),
          child: CircularProgressIndicator(semanticsLabel: l10n.loading),
        ),
      );
    }

    final (defaultTitle, defaultMessage, color) = switch (_kind) {
      _Kind.error => (
        l10n.errorTitle,
        l10n.errorMessage,
        AppColors.errorForeground,
      ),
      _Kind.offline => (
        l10n.offlineTitle,
        l10n.offlineMessage,
        AppColors.warningForeground,
      ),
      _Kind.comingSoon => (
        l10n.comingSoonTitle,
        l10n.comingSoonMessage,
        AppColors.onSurfaceVariant,
      ),
      _ => ('', null, AppColors.onSurfaceVariant),
    };
    final text = message ?? defaultMessage;
    final button = actionLabel ?? (_kind == _Kind.empty ? null : l10n.tryAgain);
    final textTheme = Theme.of(context).textTheme;

    return Center(
      child: SingleChildScrollView(
        padding: const EdgeInsetsDirectional.all(AppSpacing.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          spacing: AppSpacing.sm,
          children: [
            Icon(icon, size: AppSizes.iconLg, color: color),
            Text(
              title ?? defaultTitle,
              style: textTheme.titleLarge,
              textAlign: TextAlign.center,
            ),
            if (text != null)
              Text(
                text,
                style: textTheme.bodyMedium!.copyWith(
                  color: AppColors.onSurfaceVariant,
                ),
                textAlign: TextAlign.center,
              ),
            if (onAction != null && button != null) ...[
              const SizedBox(height: AppSpacing.sm),
              AppButton(
                label: button,
                onPressed: onAction,
                variant: AppButtonVariant.secondary,
                expand: false,
              ),
            ],
          ],
        ),
      ),
    );
  }
}
