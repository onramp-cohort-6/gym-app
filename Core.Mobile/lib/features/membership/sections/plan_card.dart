import 'package:gymhive/features/membership/membership_format.dart';
import 'package:gymhive/features/membership/sections/membership_row.dart';
import 'package:gymhive/infrastructure/api/membership_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The current plan with its status and dates, or a note that there is none.
class PlanCard extends StatelessWidget {
  const PlanCard({required this.subscription, super.key});

  final SubscriptionDto? subscription;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final plan = subscription;
    if (plan == null) {
      return AppCard(
        child: Text(l10n.membershipNoPlan, style: textTheme.bodyMedium),
      );
    }
    final badge = _badge(l10n, plan.status);
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Text(
            l10n.membershipPlan,
            style: textTheme.bodySmall!.copyWith(
              color: AppColors.onSurfaceVariant,
            ),
          ),
          Text(plan.planName, style: textTheme.headlineSmall),
          if (badge != null)
            Align(alignment: AlignmentDirectional.centerStart, child: badge),
          MembershipRow(
            label: l10n.membershipStartDate,
            value: membershipDay(context, plan.startsOnDate),
          ),
          MembershipRow(
            label: l10n.membershipEndDate,
            value: membershipDay(context, plan.expiresOnDate),
          ),
        ],
      ),
    );
  }

  /// Null for a status this version of the app does not know.
  static AppStatusBadge? _badge(
    AppLocalizations l10n,
    SubscriptionStatus status,
  ) => switch (status) {
    SubscriptionStatus.active => AppStatusBadge(
      label: l10n.membershipActive,
      status: AppStatus.success,
    ),
    SubscriptionStatus.frozen => AppStatusBadge(
      label: l10n.membershipFrozen,
      status: AppStatus.warning,
    ),
    SubscriptionStatus.expired => AppStatusBadge(
      label: l10n.membershipExpired,
      status: AppStatus.error,
    ),
    SubscriptionStatus.cancelled => AppStatusBadge(
      label: l10n.membershipCancelled,
    ),
    _ => null,
  };
}
