import 'package:gymhive/features/services/services_format.dart';
import 'package:gymhive/features/services/services_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// One service in the list: kind, name, price, coach and next session.
class ServiceCard extends StatelessWidget {
  const ServiceCard({required this.service, required this.onTap, super.key});

  final Service service;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final next = service.nextSession;
    final coach = service.coaches.isEmpty ? null : service.coaches.first.name;
    return AppCard(
      onTap: onTap,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Wrap(
            spacing: AppSpacing.sm,
            runSpacing: AppSpacing.xs,
            children: [
              AppStatusBadge(
                label: kindText(l10n, service.kind),
                status: AppStatus.accent,
              ),
              if (next != null && next.spotsLeft <= 3)
                AppStatusBadge(
                  label: l10n.serviceSpotsLeft(next.spotsLeft),
                  status: AppStatus.warning,
                ),
            ],
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(service.name, style: textTheme.titleMedium),
          if (service.description != null)
            Text(service.description!, style: textTheme.bodySmall),
          const SizedBox(height: AppSpacing.sm),
          Row(
            children: [
              Text(
                priceText(context, service),
                style: textTheme.titleSmall!.copyWith(color: AppColors.accent),
              ),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Text(
                  [
                    ?coach,
                    l10n.serviceMinutes(service.durationMinutes),
                  ].join(' · '),
                  style: textTheme.bodySmall,
                ),
              ),
            ],
          ),
          const SizedBox(height: AppSpacing.xs),
          Text(
            next == null ? l10n.serviceNoSessions : _nextText(context, next),
            style: textTheme.bodySmall,
          ),
        ],
      ),
    );
  }

  // The gym's wall clock when the API gives it; the phone's time zone only for a gym without one.
  String _nextText(BuildContext context, NextSession next) =>
      switch ((next.date, next.time)) {
        (final date?, final time?) => gymDayAndTimeText(context, date, time),
        _ => dayAndTimeText(context, next.startsAt.toLocal()),
      };
}
