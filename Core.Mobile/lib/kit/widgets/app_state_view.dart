import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/kit/widgets/app_button.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

enum _Kind { loading, empty, error, offline, permission, comingSoon }

/// What a page or section shows when it has no content to show.
///
/// The full size fills a page or a card. [isCompact] gives a one-line row for
/// a section inside a page, like a list that failed to load under a header.
class AppStateView extends StatelessWidget {
  const AppStateView.loading({super.key})
    : _kind = _Kind.loading,
      title = null,
      message = null,
      icon = null,
      actionLabel = null,
      onAction = null,
      isCompact = false;

  /// Nothing here yet. Say what will appear and, if possible, how to add it.
  const AppStateView.empty({
    required String this.title,
    this.message,
    this.icon = Symbols.inbox,
    this.actionLabel,
    this.onAction,
    this.isCompact = false,
    super.key,
  }) : _kind = _Kind.empty;

  const AppStateView.error({
    this.message,
    required VoidCallback onRetry,
    this.isCompact = false,
    super.key,
  }) : _kind = _Kind.error,
       title = null,
       icon = Symbols.error,
       actionLabel = null,
       onAction = onRetry;

  const AppStateView.offline({
    required VoidCallback onRetry,
    this.isCompact = false,
    super.key,
  }) : _kind = _Kind.offline,
       title = null,
       message = null,
       icon = Symbols.wifi_off,
       actionLabel = null,
       onAction = onRetry;

  /// The member's role or the gym's settings do not allow this. Never show a
  /// retry: trying again will not help.
  const AppStateView.permissionDenied({
    this.message,
    this.isCompact = false,
    super.key,
  }) : _kind = _Kind.permission,
       title = null,
       icon = Symbols.lock,
       actionLabel = null,
       onAction = null;

  /// A feature that is not built or not switched on. Make no request for it.
  const AppStateView.comingSoon({
    this.message,
    this.isCompact = false,
    super.key,
  }) : _kind = _Kind.comingSoon,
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
  final bool isCompact;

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
      _Kind.permission => (
        l10n.permissionTitle,
        l10n.permissionMessage,
        AppColors.errorForeground,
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
    // permission and comingSoon have no action, so no button.
    final textTheme = Theme.of(context).textTheme;

    if (isCompact) {
      return _CompactState(
        icon: icon!,
        color: color,
        // One line: the message if the caller gave one, else the title.
        text: message ?? title ?? defaultTitle,
        borderColor: _kind == _Kind.error ? AppColors.error : AppColors.border,
        actionLabel: onAction == null ? null : button,
        onAction: onAction,
      );
    }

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

class _CompactState extends StatelessWidget {
  const _CompactState({
    required this.icon,
    required this.color,
    required this.text,
    required this.borderColor,
    required this.actionLabel,
    required this.onAction,
  });

  final IconData icon;
  final Color color;
  final String text;
  final Color borderColor;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: BoxDecoration(
        color: AppColors.surface,
        borderRadius: AppRadii.lg,
        border: Border.all(color: borderColor),
      ),
      child: Padding(
        padding: const EdgeInsetsDirectional.symmetric(
          horizontal: AppSpacing.md,
          vertical: AppSpacing.sm,
        ),
        child: Row(
          spacing: AppSpacing.md,
          children: [
            Icon(icon, color: color),
            Expanded(
              child: Padding(
                padding: const EdgeInsetsDirectional.symmetric(
                  vertical: AppSpacing.sm,
                ),
                child: Text(text, style: Theme.of(context).textTheme.bodySmall),
              ),
            ),
            if (actionLabel != null)
              // Flexible lets the label wrap with large text on a small phone.
              Flexible(
                child: AppButton(
                  label: actionLabel!,
                  onPressed: onAction,
                  variant: AppButtonVariant.secondary,
                  expand: false,
                ),
              ),
          ],
        ),
      ),
    );
  }
}
