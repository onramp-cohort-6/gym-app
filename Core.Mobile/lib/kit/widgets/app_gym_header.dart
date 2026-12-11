import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/kit/widgets/app_avatar.dart';
import 'package:gymhive/kit/widgets/app_icon_button.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The top bar of the main tabs: the active gym and the shortcuts.
///
/// Everything about the gym comes in as values. A missing callback hides its
/// button, so a screen shows only what works.
class AppGymHeader extends StatelessWidget implements PreferredSizeWidget {
  const AppGymHeader({
    required this.gymName,
    this.logo,
    this.onSwitchGym,
    this.onSearch,
    this.onNotifications,
    this.unreadNotifications = 0,
    super.key,
  });

  final String gymName;

  /// The gym's logo (`Workspace.LogoUrl`). Without one its initials show.
  final ImageProvider? logo;

  /// Opens the gym switcher. Null for a member of one gym.
  final VoidCallback? onSwitchGym;
  final VoidCallback? onSearch;
  final VoidCallback? onNotifications;
  final int unreadNotifications;

  @override
  Size get preferredSize => const Size.fromHeight(64);

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;

    final identity = Row(
      mainAxisSize: MainAxisSize.min,
      spacing: AppSpacing.sm,
      children: [
        AppAvatar(name: gymName, image: logo),
        Flexible(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                l10n.appName,
                style: textTheme.labelSmall!.copyWith(color: AppColors.accent),
              ),
              Text(
                gymName.toUpperCase(),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: textTheme.headlineSmall,
              ),
            ],
          ),
        ),
        if (onSwitchGym != null)
          const Icon(Symbols.expand_more, color: AppColors.onSurfaceVariant),
      ],
    );

    return AppBar(
      // A main tab is never a page to go back from.
      automaticallyImplyLeading: false,
      toolbarHeight: preferredSize.height,
      titleSpacing: AppSpacing.page,
      title: onSwitchGym == null
          ? identity
          : Semantics(
              button: true,
              label: l10n.switchGymFrom(gymName),
              excludeSemantics: true,
              child: InkWell(
                onTap: onSwitchGym,
                borderRadius: AppRadii.md,
                child: ConstrainedBox(
                  constraints: const BoxConstraints(
                    minHeight: AppSizes.touchTarget,
                  ),
                  child: identity,
                ),
              ),
            ),
      actions: [
        if (onSearch != null)
          AppIconButton(
            icon: Symbols.search,
            label: l10n.search,
            isFilled: true,
            onPressed: onSearch,
          ),
        if (onNotifications != null)
          Padding(
            padding: const EdgeInsetsDirectional.only(start: AppSpacing.sm),
            child: Badge(
              isLabelVisible: unreadNotifications > 0,
              smallSize: 8,
              backgroundColor: AppColors.primary,
              child: AppIconButton(
                icon: Symbols.notifications,
                label: unreadNotifications > 0
                    ? l10n.notificationsUnread(unreadNotifications)
                    : l10n.notifications,
                isFilled: true,
                onPressed: onNotifications,
              ),
            ),
          ),
        const SizedBox(width: AppSpacing.page),
      ],
    );
  }
}
