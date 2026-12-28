import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One session: when, where, with whom, and how many spots are left.
class SessionTile extends StatelessWidget {
  const SessionTile({
    required this.session,
    this.isSelected = false,
    this.onTap,
    super.key,
  });

  final ServiceSession session;
  final bool isSelected;

  /// Null when the session cannot be chosen.
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final badge = session.isBooked
        ? AppStatusBadge(label: l10n.sessionBooked, status: AppStatus.success)
        : session.isFull
        ? AppStatusBadge(label: l10n.sessionFull, status: AppStatus.error)
        : AppStatusBadge(label: l10n.serviceSpotsLeft(session.spotsLeft));
    return AppListTile(
      title: gymDayAndTimeText(context, session.date, session.time),
      subtitle: [?session.spaceName, ?session.coach?.name].join(' · '),
      leading: Icon(
        isSelected
            ? Symbols.radio_button_checked
            : Symbols.radio_button_unchecked,
        color: isSelected ? AppColors.accent : AppColors.onSurfaceVariant,
      ),
      trailing: badge,
      onTap: onTap,
    );
  }
}
