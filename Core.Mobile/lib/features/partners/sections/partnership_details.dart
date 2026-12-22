import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The partner, the buddy bonus and the actions of one partnership.
class PartnershipDetails extends StatelessWidget {
  const PartnershipDetails({
    required this.partnership,
    required this.myName,
    required this.isEnding,
    required this.onOpenChat,
    required this.onEnd,
    super.key,
  });

  final PartnershipDto partnership;

  /// Null until it is read.
  final String? myName;
  final bool isEnding;
  final VoidCallback onOpenChat;
  final VoidCallback onEnd;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final textTheme = Theme.of(context).textTheme;
    final muted = textTheme.bodySmall!.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final partner = partnership.partner;
    final avatar = partner.avatarUrl;
    final isActive = partnership.status == PartnershipStatus.active;
    final isEnded = partnership.status == PartnershipStatus.ended;
    final started = westernDigits(DateFormat.yMMMd(language))
        .format(partnership.startedAtUtc.toLocal());

    return ListView(
      padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
      children: [
        AppCard(
          child: Column(
            spacing: AppSpacing.sm,
            children: [
              AppAvatar(
                name: partner.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
                size: 72,
              ),
              Text(
                switch (myName) {
                  final me? => l10n.partnershipPair(me, partner.displayName),
                  null => partner.displayName,
                },
                style: textTheme.titleLarge,
                textAlign: TextAlign.center,
              ),
              Text(l10n.partnershipStartedOn(started), style: muted),
              if (isActive || isEnded)
                AppStatusBadge(
                  label: isActive
                      ? l10n.partnershipActive
                      : l10n.partnershipEnded,
                  status: isActive ? AppStatus.success : AppStatus.neutral,
                ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        AppButton(
          label: l10n.partnershipOpenChat,
          icon: Symbols.chat_bubble,
          onPressed: onOpenChat,
        ),
        const SizedBox(height: AppSpacing.lg),
        if (isActive) ...[
          AppCard(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              spacing: AppSpacing.sm,
              children: [
                Text(l10n.partnershipBonusTitle, style: textTheme.titleMedium),
                Text(
                  l10n.partnershipBonusMessage(partner.displayName),
                  style: muted,
                ),
              ],
            ),
          ),
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: l10n.partnershipEnd,
            icon: Symbols.link_off,
            variant: AppButtonVariant.destructive,
            isLoading: isEnding,
            onPressed: onEnd,
          ),
        ],
        if (isEnded)
          AppBanner(message: l10n.partnershipEndedMessage(partner.displayName)),
      ],
    );
  }
}
