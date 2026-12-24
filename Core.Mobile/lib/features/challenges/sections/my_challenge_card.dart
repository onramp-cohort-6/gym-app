import 'package:gymhive/features/challenges/challenges_format.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The member's own score, and the button to join or leave. An ended
/// challenge has no button.
class MyChallengeCard extends StatelessWidget {
  const MyChallengeCard({
    required this.challenge,
    required this.isSaving,
    required this.onJoin,
    required this.onLeave,
    super.key,
  });

  final ChallengeDto challenge;
  final bool isSaving;
  final VoidCallback onJoin;
  final VoidCallback onLeave;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final isActive = challenge.status == ChallengeStatus.active;
    if (!challenge.joined) {
      return isActive
          ? AppButton(
              label: l10n.challengeJoin,
              isLoading: isSaving,
              onPressed: onJoin,
            )
          : const SizedBox.shrink();
    }
    final rank = challenge.myRank;
    final score = challenge.myScore ?? 0;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Align(
            alignment: AlignmentDirectional.centerStart,
            child: AppStatusBadge(
              label: l10n.challengesJoined,
              status: AppStatus.accent,
            ),
          ),
          Text(
            l10n.challengeCheckIns(score, challengeNumber(context, score)),
            style: textTheme.titleLarge!.tabular,
          ),
          if (rank != null)
            Text(
              l10n.challengeYourRank(challengeNumber(context, rank)),
              style: textTheme.bodyMedium!.tabular,
            ),
          if (isActive)
            AppButton(
              label: l10n.challengeLeave,
              variant: AppButtonVariant.secondary,
              isLoading: isSaving,
              onPressed: onLeave,
            ),
        ],
      ),
    );
  }
}
