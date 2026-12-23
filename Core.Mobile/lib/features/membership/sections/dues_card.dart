import 'package:gymhive/features/membership/membership_format.dart';
import 'package:gymhive/features/membership/sections/membership_row.dart';
import 'package:gymhive/infrastructure/api/membership_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// What the member still owes: the total, then each open due.
class DuesCard extends StatelessWidget {
  const DuesCard({required this.dues, super.key});

  final List<DueDto> dues;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final total = dues.fold<num>(0, (sum, due) => sum + due.amount);
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          MembershipRow(
            label: l10n.membershipDuesTotal,
            value: membershipAmount(context, total),
          ),
          if (dues.isEmpty)
            Text(
              l10n.membershipNoDues,
              style: Theme.of(context).textTheme.bodySmall!
                  .copyWith(color: AppColors.onSurfaceVariant),
            ),
          for (final due in dues) ...[
            const Divider(height: 1),
            MembershipRow(
              label: l10n.membershipDueOn(
                membershipDay(context, due.dueOnDate),
              ),
              value: membershipAmount(context, due.amount),
              badge: due.status == DueStatus.overdue
                  ? AppStatusBadge(
                      label: l10n.membershipOverdue,
                      status: AppStatus.error,
                    )
                  : null,
            ),
          ],
        ],
      ),
    );
  }
}
