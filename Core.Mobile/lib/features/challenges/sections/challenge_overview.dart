import 'package:gymhive/features/challenges/challenges_format.dart';
import 'package:gymhive/features/challenges/sections/challenge_cover.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Picture, title, dates, number of members, rules and the top-three rewards.
class ChallengeOverview extends StatelessWidget {
  const ChallengeOverview({required this.challenge, super.key});

  final ChallengeDto challenge;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isActive = challenge.status == ChallengeStatus.active;
    final left = challenge.endsAtUtc.difference(DateTime.now().toUtc());
    final count = challenge.participantCount;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.lg,
      children: [
        ClipRRect(
          borderRadius: AppRadii.lg,
          child: ChallengeCover(url: challenge.coverUrl),
        ),
        Align(
          alignment: AlignmentDirectional.centerStart,
          child: challengeStatusBadge(l10n, challenge.status),
        ),
        Semantics(
          header: true,
          child: Text(challenge.title, style: textTheme.headlineSmall),
        ),
        AppCard(
          child: Column(
            spacing: AppSpacing.md,
            children: [
              _Fact(
                label: l10n.challengeDates,
                value: l10n.challengeDateRange(
                  challengeDay(context, challenge.startsAtUtc),
                  challengeDay(context, challenge.endsAtUtc),
                ),
              ),
              if (isActive && !left.isNegative)
                _Fact(
                  label: l10n.challengeRemaining,
                  value: l10n.challengeDaysLeft(left.inDays),
                ),
              _Fact(
                label: l10n.challengeMembers,
                value: challengeNumber(context, count),
              ),
            ],
          ),
        ),
        AppCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            spacing: AppSpacing.sm,
            children: [
              Text(l10n.challengeRules, style: textTheme.titleMedium),
              if (challenge.description.isNotEmpty)
                Text(challenge.description, style: textTheme.bodyMedium),
              Text(
                l10n.challengeScoring,
                style: textTheme.bodySmall!.copyWith(
                  color: AppColors.onSurfaceVariant,
                ),
              ),
            ],
          ),
        ),
        if (challenge.rewards.isNotEmpty)
          AppCard(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.md,
              children: [
                Text(l10n.challengeRewards, style: textTheme.titleMedium),
                for (final reward in challenge.rewards)
                  _Fact(
                    label: l10n.challengePlace(
                      challengeNumber(context, reward.rank),
                    ),
                    value: l10n.challengePoints(
                      reward.bonusPoints,
                      challengeNumber(context, reward.bonusPoints),
                    ),
                  ),
              ],
            ),
          ),
      ],
    );
  }
}

class _Fact extends StatelessWidget {
  const _Fact({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    return MergeSemantics(
      child: Row(
        spacing: AppSpacing.md,
        children: [
          Expanded(
            child: Text(
              label,
              style: textTheme.bodyMedium!.copyWith(
                color: AppColors.onSurfaceVariant,
              ),
            ),
          ),
          Flexible(
            child: Text(
              value,
              textAlign: TextAlign.end,
              style: textTheme.labelLarge!.tabular,
            ),
          ),
        ],
      ),
    );
  }
}
