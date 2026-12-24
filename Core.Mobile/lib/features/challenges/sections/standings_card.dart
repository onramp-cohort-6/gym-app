import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/challenges/challenges_format.dart';
import 'package:gymhive/features/challenges/challenges_models.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Rank, member and check-in count, in the server's order and with the
/// server's ranks. It loads and fails apart from the rest of the page.
class StandingsCard extends StatelessWidget {
  const StandingsCard({
    required this.standings,
    required this.onLoadMore,
    required this.onRetry,
    super.key,
  });

  final AsyncValue<StandingsState> standings;
  final VoidCallback onLoadMore;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        Semantics(
          header: true,
          child: Text(l10n.challengeStandings, style: textTheme.titleLarge),
        ),
        ...switch (standings) {
          AsyncData(:final value) when value.rows.isEmpty => [
            Text(l10n.challengeStandingsEmpty, style: textTheme.bodyMedium),
          ],
          AsyncData(:final value) => [
            AppCard(
              padding: EdgeInsetsDirectional.zero,
              child: Column(
                children: [
                  for (final (index, row) in value.rows.indexed) ...[
                    if (index > 0)
                      const Divider(height: 1, color: AppColors.border),
                    _Row(row: row),
                  ],
                ],
              ),
            ),
            if (value.loadMoreFailed)
              AppStateView.error(
                message: l10n.challengeStandingsMoreFailed,
                onRetry: onLoadMore,
                isCompact: true,
              )
            else if (value.nextCursor != null)
              AppButton(
                label: l10n.challengeStandingsMore,
                variant: AppButtonVariant.secondary,
                isLoading: value.isLoadingMore,
                onPressed: onLoadMore,
              ),
          ],
          AsyncError() => [
            AppStateView.error(
              message: l10n.challengeStandingsFailed,
              onRetry: onRetry,
              isCompact: true,
            ),
          ],
          _ => const [AppSkeletonListTile(), AppSkeletonListTile()],
        },
      ],
    );
  }
}

class _Row extends StatelessWidget {
  const _Row({required this.row});

  final ChallengeStandingDto row;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final avatar = row.member.avatarUrl;
    return MergeSemantics(
      child: Padding(
        padding: const EdgeInsetsDirectional.all(AppSpacing.md),
        child: Row(
          spacing: AppSpacing.md,
          children: [
            ConstrainedBox(
              constraints: const BoxConstraints(minWidth: AppSpacing.section),
              child: Text(
                challengeNumber(context, row.rank),
                textAlign: TextAlign.center,
                style: textTheme.titleLarge!.tabular,
              ),
            ),
            ExcludeSemantics(
              child: AppAvatar(
                name: row.member.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
              ),
            ),
            // The count moves below a name that leaves it no room.
            Expanded(
              child: Wrap(
                alignment: WrapAlignment.spaceBetween,
                crossAxisAlignment: WrapCrossAlignment.center,
                spacing: AppSpacing.md,
                children: [
                  Text(row.member.displayName, style: textTheme.titleMedium),
                  Text(
                    l10n.challengeCheckIns(
                      row.checkIns,
                      challengeNumber(context, row.checkIns),
                    ),
                    style: textTheme.labelLarge!.tabular,
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
