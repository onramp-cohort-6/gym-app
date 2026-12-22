import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One member looking for a partner, with what the viewer can do next.
class PartnerCard extends StatelessWidget {
  const PartnerCard({
    required this.member,
    required this.onViewProfile,
    required this.onTrainTogether,
    required this.onAnswer,
    super.key,
  });

  final PartnerSearchRowDto member;
  final VoidCallback onViewProfile;
  final VoidCallback onTrainTogether;

  /// Opens the requests, when this member already asked the viewer.
  final VoidCallback onAnswer;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final textTheme = Theme.of(context).textTheme;
    final muted = textTheme.bodySmall!.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final about = [
      if (member.goals?.trim() case final goals? when goals.isNotEmpty) goals,
      ?levelLabel(l10n, member.experienceLevel),
    ].join(' · ');
    final times = trainingTimeLines(l10n, language, member.preferredTimes);
    final avatar = member.avatarUrl;
    final againFrom = member.canRequestFromUtc?.toLocal();

    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            spacing: AppSpacing.md,
            children: [
              AppAvatar(
                name: member.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
                size: 48,
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  spacing: AppSpacing.xs,
                  children: [
                    Text(member.displayName, style: textTheme.titleMedium),
                    if (about.isNotEmpty) Text(about, style: muted),
                    for (final line in times) Text(line, style: muted.tabular),
                  ],
                ),
              ),
              // Search only lists members who are looking.
              AppStatusBadge(
                label: l10n.partnersOpen,
                status: AppStatus.success,
              ),
            ],
          ),
          Wrap(
            spacing: AppSpacing.sm,
            runSpacing: AppSpacing.sm,
            alignment: WrapAlignment.end,
            children: [
              AppButton(
                label: l10n.partnersViewProfile,
                variant: AppButtonVariant.secondary,
                expand: false,
                onPressed: onViewProfile,
              ),
              switch (member.requestState) {
                RequestState.sent => AppButton(
                  label: l10n.partnersRequestSent,
                  expand: false,
                  onPressed: null,
                ),
                RequestState.received => AppButton(
                  label: l10n.partnersAnswerRequest,
                  expand: false,
                  onPressed: onAnswer,
                ),
                RequestState.waiting => AppButton(
                  label: againFrom == null
                      ? l10n.partnersCannotAskYet
                      : l10n.partnersAskAgainFrom(
                          westernDigits(DateFormat.MMMd(language))
                              .format(againFrom),
                        ),
                  expand: false,
                  onPressed: null,
                ),
                RequestState.none => AppButton(
                  label: l10n.partnersTrainTogether,
                  icon: Symbols.group_add,
                  expand: false,
                  onPressed: onTrainTogether,
                ),
                // A state this app version does not know: offer nothing.
                _ => const SizedBox.shrink(),
              },
            ],
          ),
        ],
      ),
    );
  }
}
