import 'package:gymhive/features/leave_gym/leave_gym_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// Keep or hide the member's content in the gym they are leaving.
class ContentChoiceList extends StatelessWidget {
  const ContentChoiceList({
    required this.selected,
    required this.onSelected,
    super.key,
  });

  final ContentChoice selected;
  final ValueChanged<ContentChoice> onSelected;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return AppCard(
      child: Column(
        children: [
          for (final (choice, title, subtitle) in [
            (ContentChoice.keep, l10n.leaveKeepTitle, l10n.leaveKeepSubtitle),
            (ContentChoice.hide, l10n.leaveHideTitle, l10n.leaveHideSubtitle),
          ])
            Semantics(
              inMutuallyExclusiveGroup: true,
              selected: choice == selected,
              child: AppListTile(
                title: title,
                subtitle: subtitle,
                trailing: Icon(
                  choice == selected
                      ? Symbols.radio_button_checked
                      : Symbols.radio_button_unchecked,
                  color: choice == selected
                      ? AppColors.accent
                      : AppColors.onSurfaceVariant,
                ),
                onTap: () => onSelected(choice),
              ),
            ),
        ],
      ),
    );
  }
}
