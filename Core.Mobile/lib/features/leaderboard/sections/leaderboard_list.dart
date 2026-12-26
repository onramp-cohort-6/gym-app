import 'package:gymhive/features/leaderboard/sections/leaderboard_format.dart';
import 'package:gymhive/infrastructure/api/points_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The top ten, in the server's order and with the server's ranks, so tied
/// members show the same number.
class LeaderboardList extends StatelessWidget {
  const LeaderboardList({required this.entries, super.key});

  final List<LeaderboardEntryDto> entries;

  @override
  Widget build(BuildContext context) => AppCard(
    padding: EdgeInsetsDirectional.zero,
    child: Column(
      children: [
        for (final (index, entry) in entries.indexed) ...[
          if (index > 0) const Divider(height: 1, color: AppColors.border),
          _Row(entry: entry),
        ],
      ],
    ),
  );
}

class _Row extends StatelessWidget {
  const _Row({required this.entry});

  final LeaderboardEntryDto entry;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final avatar = entry.avatarUrl;
    final rankColor = switch (entry.rank) {
      1 => AppColors.warningForeground,
      2 => AppColors.onSurface,
      3 => AppColors.accent,
      _ => AppColors.onSurfaceVariant,
    };

    return MergeSemantics(
      child: Padding(
        padding: const EdgeInsetsDirectional.all(AppSpacing.md),
        child: Row(
          spacing: AppSpacing.md,
          children: [
            ConstrainedBox(
              constraints: const BoxConstraints(minWidth: AppSpacing.section),
              child: Text(
                formatNumber(context, entry.rank),
                textAlign: TextAlign.center,
                style: textTheme.headlineSmall!
                    .copyWith(color: rankColor)
                    .tabular,
              ),
            ),
            ExcludeSemantics(
              child: AppAvatar(
                name: entry.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
              ),
            ),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(entry.displayName, style: textTheme.titleMedium),
                  Text(entry.levelName, style: textTheme.bodySmall),
                ],
              ),
            ),
            Text(
              l10n.leaderboardPoints(
                entry.points,
                formatNumber(context, entry.points),
              ),
              style: textTheme.labelLarge!.tabular,
            ),
          ],
        ),
      ),
    );
  }
}
