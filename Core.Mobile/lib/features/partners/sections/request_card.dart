import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// One partner request, with the actions open to the viewer.
class RequestCard extends StatelessWidget {
  const RequestCard({
    required this.request,
    required this.isIncoming,
    required this.isBusy,
    required this.onAccept,
    required this.onDecline,
    required this.onCancel,
    super.key,
  });

  final PartnerRequestDto request;
  final bool isIncoming;
  final bool isBusy;
  final VoidCallback onAccept;
  final VoidCallback onDecline;
  final VoidCallback onCancel;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final textTheme = Theme.of(context).textTheme;
    final muted = textTheme.bodySmall!.copyWith(
      color: AppColors.onSurfaceVariant,
    );
    final day = westernDigits(DateFormat.MMMd(language));
    final isPending = request.status == PartnerRequestStatus.pending;
    final suggested = request.suggestedTimeUtc?.toLocal();
    final message = request.message?.trim();
    final avatar = request.avatarUrl;
    // Only the sender is told about the wait after a decline.
    final againFrom =
        !isIncoming && request.status == PartnerRequestStatus.declined
        ? request.canRequestFromUtc?.toLocal()
        : null;
    final status = switch (request.status) {
      PartnerRequestStatus.pending => (
        l10n.partnerRequestPending,
        AppStatus.warning,
      ),
      PartnerRequestStatus.accepted => (
        l10n.partnerRequestAccepted,
        AppStatus.success,
      ),
      PartnerRequestStatus.declined => (
        l10n.partnerRequestDeclined,
        AppStatus.neutral,
      ),
      PartnerRequestStatus.expired => (
        l10n.partnerRequestExpired,
        AppStatus.neutral,
      ),
      PartnerRequestStatus.cancelled => (
        l10n.partnerRequestCancelled,
        AppStatus.neutral,
      ),
      // A status this app version does not know: show none.
      _ => null,
    };
    final sent = l10n.partnerRequestSentOn(
      day.format(request.createdAtUtc.toLocal()),
    );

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
                name: request.displayName,
                image: avatar == null ? null : NetworkImage(avatar),
                size: 48,
              ),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  spacing: AppSpacing.xs,
                  children: [
                    Text(request.displayName, style: textTheme.titleMedium),
                    Text(
                      isPending
                          ? [
                              sent,
                              l10n.partnerRequestExpiresOn(
                                day.format(request.expiresAtUtc.toLocal()),
                              ),
                            ].join(' · ')
                          : sent,
                      style: muted,
                    ),
                    if (status case (final label, final tone))
                      AppStatusBadge(label: label, status: tone),
                  ],
                ),
              ),
            ],
          ),
          if (message != null && message.isNotEmpty)
            Text(message, style: textTheme.bodyMedium),
          if (isPending)
            Text(
              suggested == null
                  ? l10n.partnerRequestOwnTimes
                  : l10n.partnerRequestSuggested(
                      westernDigits(DateFormat.MMMEd(language))
                          .format(suggested),
                      westernDigits(DateFormat.jm(language)).format(suggested),
                    ),
              style: muted.tabular,
            ),
          if (againFrom != null)
            Text(
              l10n.partnerRequestAskAgain(day.format(againFrom)),
              style: muted,
            ),
          if (isPending)
            Wrap(
              spacing: AppSpacing.sm,
              runSpacing: AppSpacing.sm,
              alignment: WrapAlignment.end,
              children: [
                if (isIncoming) ...[
                  AppButton(
                    label: l10n.partnerRequestDecline,
                    variant: AppButtonVariant.secondary,
                    expand: false,
                    onPressed: isBusy ? null : onDecline,
                  ),
                  AppButton(
                    label: l10n.partnerRequestAccept,
                    icon: Symbols.check,
                    expand: false,
                    isLoading: isBusy,
                    onPressed: onAccept,
                  ),
                ] else
                  AppButton(
                    label: l10n.partnerRequestCancel,
                    variant: AppButtonVariant.secondary,
                    expand: false,
                    isLoading: isBusy,
                    onPressed: onCancel,
                  ),
              ],
            ),
        ],
      ),
    );
  }
}
