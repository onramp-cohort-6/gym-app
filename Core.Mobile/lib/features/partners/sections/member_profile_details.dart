import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The body of a member's profile. A null action hides its button.
class MemberProfileDetails extends StatelessWidget {
  const MemberProfileDetails({
    required this.profile,
    required this.onTrainTogether,
    required this.onMessage,
    super.key,
  });

  final MemberProfileDto profile;
  final VoidCallback? onTrainTogether;
  final VoidCallback? onMessage;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final textTheme = Theme.of(context).textTheme;
    final muted = textTheme.labelMedium!.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final avatar = profile.avatarUrl;
    final bio = profile.bio?.trim() ?? '';
    final goals = profile.goals?.trim() ?? '';
    final level = levelLabel(l10n, profile.experienceLevel);
    final times = trainingTimeLines(l10n, language, profile.preferredTimes);
    final training = [
      if (goals.isNotEmpty) (l10n.memberGoals, goals),
      if (level != null) (l10n.memberExperience, level),
      if (times.isNotEmpty) (l10n.memberSchedule, times.join('\n')),
    ];

    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      children: [
        Column(
          spacing: AppSpacing.sm,
          children: [
            AppAvatar(
              name: profile.displayName,
              image: avatar == null ? null : NetworkImage(avatar),
              size: 72,
            ),
            Text(
              profile.displayName,
              style: textTheme.titleLarge,
              textAlign: TextAlign.center,
            ),
            if (profile.lookingForPartner)
              AppStatusBadge(
                label: l10n.memberLooking,
                status: AppStatus.accent,
              ),
            if (bio.isNotEmpty) Text(bio, textAlign: TextAlign.center),
          ],
        ),
        if (onTrainTogether != null) ...[
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: l10n.partnersTrainTogether,
            icon: Symbols.fitness_center,
            onPressed: onTrainTogether,
          ),
        ],
        if (onMessage != null) ...[
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: l10n.memberMessage,
            icon: Symbols.chat_bubble,
            onPressed: onMessage,
          ),
        ],
        if (training.isNotEmpty) ...[
          const SizedBox(height: AppSpacing.lg),
          AppCard(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.md,
              children: [
                Text(l10n.memberTrainingProfile, style: textTheme.titleMedium),
                for (final (label, value) in training)
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    spacing: AppSpacing.xs,
                    children: [
                      Text(label, style: muted),
                      Text(value),
                    ],
                  ),
              ],
            ),
          ),
        ],
        const SizedBox(height: AppSpacing.lg),
        AppCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            spacing: AppSpacing.md,
            children: [
              Text(l10n.memberAchievements, style: textTheme.titleMedium),
              Text(l10n.memberLevel(profile.level.number, profile.level.name)),
              if (profile.badges.isEmpty)
                Text(l10n.memberNoBadges, style: muted)
              else
                Wrap(
                  spacing: AppSpacing.sm,
                  runSpacing: AppSpacing.sm,
                  children: [
                    for (final badge in profile.badges)
                      AppStatusBadge(
                        label: badge.name,
                        status: AppStatus.neutral,
                      ),
                  ],
                ),
            ],
          ),
        ),
      ],
    );
  }
}
