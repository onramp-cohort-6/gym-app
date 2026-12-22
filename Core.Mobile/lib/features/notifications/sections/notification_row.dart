import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One notification. An unread one has a lighter fill and a dot.
class NotificationRow extends StatelessWidget {
  const NotificationRow({
    required this.title,
    required this.body,
    required this.type,
    required this.isRead,
    required this.onTap,
    super.key,
  });

  final String title;
  final String body;

  /// The API's notification type: 0 info, 1 success, 2 warning, 3 error,
  /// 4 announcement.
  final int type;
  final bool isRead;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final (icon, color) = switch (type) {
      1 => (Symbols.check_circle, AppColors.success),
      2 => (Symbols.warning, AppColors.warning),
      3 => (Symbols.error, AppColors.error),
      4 => (Symbols.campaign, AppColors.accent),
      _ => (Symbols.notifications, AppColors.onSurfaceVariant),
    };
    return Material(
      color: isRead ? AppColors.surface : AppColors.surfaceElevated,
      shape: const RoundedRectangleBorder(
        borderRadius: AppRadii.lg,
        side: BorderSide(color: AppColors.border),
      ),
      clipBehavior: Clip.antiAlias,
      child: AppListTile(
        leading: Icon(icon, color: color),
        title: title,
        subtitle: body,
        trailing: isRead
            ? null
            : Icon(
                Symbols.circle,
                fill: 1,
                size: AppSpacing.md,
                color: AppColors.primary,
                semanticLabel: AppLocalizations.of(context)
                    .notificationsUnreadDot,
              ),
        onTap: onTap,
      ),
    );
  }
}
