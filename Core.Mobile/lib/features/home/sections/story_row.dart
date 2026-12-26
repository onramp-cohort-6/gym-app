import 'package:gymhive/features/home/home_models.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The member's own "add" tile (when [onAdd] is given), then one avatar per
/// author, in the order the API sends (unseen first).
class StoryRow extends StatelessWidget {
  const StoryRow({
    required this.groups,
    required this.onAdd,
    required this.onOpen,
    super.key,
  });

  final List<StoryGroupDto> groups;
  final VoidCallback? onAdd;
  final ValueChanged<StoryDto> onOpen;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        spacing: AppSpacing.xs,
        children: [
          if (onAdd case final add?)
            _Tile(
              name: l10n.homeYourStory,
              label: l10n.homeYourStoryAdd,
              ringColor: AppColors.border,
              onTap: add,
              child: const CircleAvatar(
                radius: _Tile.avatarSize / 2,
                backgroundColor: AppColors.surfaceElevated,
                child: Icon(Symbols.add, color: AppColors.accent),
              ),
            ),
          for (final group in groups)
            if (storyToOpen(group) case final story?)
              _Tile(
                key: ValueKey(group.author.userId),
                name: group.author.displayName.trim().split(' ').first,
                label: group.hasUnseen
                    ? l10n.homeStoryNew(group.author.displayName)
                    : l10n.homeStorySeen(group.author.displayName),
                ringColor: group.hasUnseen
                    ? AppColors.primary
                    : AppColors.border,
                onTap: () => onOpen(story),
                child: AppAvatar(
                  name: group.author.displayName,
                  image: switch (group.author.avatarUrl) {
                    final url? => NetworkImage(url),
                    null => null,
                  },
                  size: _Tile.avatarSize,
                ),
              ),
        ],
      ),
    );
  }
}

class _Tile extends StatelessWidget {
  const _Tile({
    required this.name,
    required this.label,
    required this.ringColor,
    required this.onTap,
    required this.child,
    super.key,
  });

  static const double avatarSize = 52;
  static const double _width = 76;

  final String name;

  /// Read aloud instead of [name]: it also says if the story is new.
  final String label;
  final Color ringColor;
  final VoidCallback onTap;
  final Widget child;

  @override
  Widget build(BuildContext context) => Semantics(
    button: true,
    label: label,
    onTap: onTap,
    excludeSemantics: true,
    child: InkWell(
      onTap: onTap,
      borderRadius: AppRadii.md,
      child: SizedBox(
        width: _width,
        child: Padding(
          padding: const EdgeInsetsDirectional.symmetric(
            vertical: AppSpacing.xs,
          ),
          child: Column(
            spacing: AppSpacing.xs,
            children: [
              Container(
                padding: const EdgeInsetsDirectional.all(2),
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  border: Border.all(color: ringColor, width: 2),
                ),
                child: child,
              ),
              Text(
                name,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: Theme.of(context).textTheme.labelSmall,
              ),
            ],
          ),
        ),
      ),
    ),
  );
}
