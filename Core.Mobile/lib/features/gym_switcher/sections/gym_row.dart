import 'package:gymhive/features/gym_switcher/gym_switcher_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One gym in the switcher: logo, name, role, and whether it is the active one.
class GymRow extends StatelessWidget {
  const GymRow({
    required this.gym,
    required this.isSwitching,
    required this.onTap,
    super.key,
  });

  final GymMembership gym;
  final bool isSwitching;

  /// Null while the gym cannot be chosen.
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final logo = gym.logoUrl;
    final Widget trailing;
    if (isSwitching) {
      trailing = const SizedBox.square(
        dimension: AppSizes.iconLg / 2,
        child: CircularProgressIndicator(strokeWidth: 2),
      );
    } else if (!gym.isWorkspaceActive) {
      trailing = AppStatusBadge(
        label: l10n.switcherUnavailable,
        status: AppStatus.warning,
      );
    } else if (gym.isCurrent) {
      trailing = Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          AppStatusBadge(label: l10n.switcherActive, status: AppStatus.success),
          const SizedBox(width: AppSpacing.sm),
          const Icon(Symbols.check_circle, color: AppColors.accent),
        ],
      );
    } else {
      trailing = const Icon(
        Symbols.radio_button_unchecked,
        color: AppColors.onSurfaceVariant,
      );
    }
    return AppListTile(
      title: gym.title,
      subtitle: gym.roleName,
      leading: AppAvatar(
        name: gym.title,
        image: logo == null ? null : NetworkImage(logo),
      ),
      trailing: trailing,
      onTap: onTap,
    );
  }
}
