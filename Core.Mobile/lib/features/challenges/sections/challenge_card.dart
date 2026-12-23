import 'package:gymhive/features/challenges/challenges_format.dart';
import 'package:gymhive/features/challenges/sections/challenge_cover.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One challenge in the list. A tap opens it.
class ChallengeCard extends StatelessWidget {
  const ChallengeCard({
    required this.challenge,
    required this.onTap,
    super.key,
  });

  final ChallengeListItemDto challenge;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final detail = textTheme.bodySmall!.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final day = challengeDay(context, challenge.endsAtUtc);
    final count = challenge.participantCount;
    return AppCard(
      padding: EdgeInsetsDirectional.zero,
      onTap: onTap,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ChallengeCover(url: challenge.coverUrl),
          Padding(
            padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.sm,
              children: [
                Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.xs,
                  children: [
                    challengeStatusBadge(l10n, challenge.status),
                    if (challenge.joined)
                      AppStatusBadge(
                        label: l10n.challengesJoined,
                        status: AppStatus.accent,
                      ),
                  ],
                ),
                Text(challenge.title, style: textTheme.titleLarge),
                Wrap(
                  spacing: AppSpacing.lg,
                  children: [
                    Text(
                      l10n.challengesParticipants(
                        count,
                        challengeNumber(context, count),
                      ),
                      style: detail,
                    ),
                    Text(
                      challenge.status == ChallengeStatus.active
                          ? l10n.challengesEndsOn(day)
                          : l10n.challengesEndedOn(day),
                      style: detail,
                    ),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
