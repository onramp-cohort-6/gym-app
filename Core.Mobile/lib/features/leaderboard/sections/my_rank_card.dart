import 'package:gymhive/features/leaderboard/sections/leaderboard_format.dart';
import 'package:gymhive/infrastructure/api/points_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The member's own rank, or why there is none. A hidden member is shown no
/// rank and no points.
class MyRankCard extends StatelessWidget {
  const MyRankCard({required this.me, required this.onOpenPrivacy, super.key});

  final LeaderboardMeDto me;
  final VoidCallback onOpenPrivacy;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;

    if (me.isHidden) {
      return AppCard(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          spacing: AppSpacing.sm,
          children: [
            const Icon(
              Symbols.visibility_off,
              color: AppColors.onSurfaceVariant,
            ),
            Text(l10n.leaderboardHiddenTitle, style: textTheme.titleMedium),
            Text(l10n.leaderboardHiddenMessage, style: textTheme.bodyMedium),
            AppButton(
              label: l10n.leaderboardPrivacy,
              variant: AppButtonVariant.secondary,
              onPressed: onOpenPrivacy,
            ),
          ],
        ),
      );
    }

    final rank = me.rank;
    final onTint = textTheme.titleMedium!.copyWith(
      color: AppColors.onPrimaryTint,
    );
    return Container(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      decoration: BoxDecoration(
        color: AppColors.primaryTint,
        borderRadius: AppRadii.lg,
        border: Border.all(color: AppColors.primary),
      ),
      child: MergeSemantics(
        child: Row(
          spacing: AppSpacing.md,
          children: [
            Expanded(
              child: Text(
                rank == null
                    ? l10n.leaderboardNotRanked
                    : l10n.leaderboardYourRank(formatNumber(context, rank)),
                style: onTint,
              ),
            ),
            Text(
              l10n.leaderboardPoints(
                me.points,
                formatNumber(context, me.points),
              ),
              style: onTint.tabular,
            ),
          ],
        ),
      ),
    );
  }
}
