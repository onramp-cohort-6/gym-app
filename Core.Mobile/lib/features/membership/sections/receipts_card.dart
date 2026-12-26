import 'package:gymhive/features/membership/membership_format.dart';
import 'package:gymhive/features/membership/sections/membership_row.dart';
import 'package:gymhive/infrastructure/api/membership_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The member's recent receipts, in the order the API gives them.
class ReceiptsCard extends StatelessWidget {
  const ReceiptsCard({required this.receipts, super.key});

  final List<ReceiptSummaryDto> receipts;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.md,
        children: [
          Semantics(
            header: true,
            child: Text(l10n.membershipReceipts, style: textTheme.titleMedium),
          ),
          if (receipts.isEmpty)
            Text(
              l10n.membershipNoReceipts,
              style: textTheme.bodySmall!.copyWith(
                color: AppColors.onSurfaceVariant,
              ),
            ),
          for (final (index, receipt) in receipts.indexed) ...[
            if (index > 0) const Divider(height: 1),
            MembershipRow(
              label: l10n.membershipReceipt(receipt.receiptNumber),
              detail: membershipPaidDay(context, receipt.paidAtUtc),
              value: membershipAmount(context, receipt.amount),
            ),
          ],
        ],
      ),
    );
  }
}
