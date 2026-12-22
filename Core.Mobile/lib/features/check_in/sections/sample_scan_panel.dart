import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Debug builds only, until the camera scanner lands (#86): sends sample
/// scans so every result screen can be reached.
class SampleScanPanel extends StatelessWidget {
  const SampleScanPanel({
    required this.onScan,
    required this.isSending,
    super.key,
  });

  final ValueChanged<SampleScan> onScan;
  final bool isSending;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final labels = {
      SampleScan.atGym: l10n.checkInSampleAtGym,
      SampleScan.farAway: l10n.checkInSampleFarAway,
      SampleScan.wrongQr: l10n.checkInSampleWrongQr,
      SampleScan.noLocation: l10n.checkInSampleNoLocation,
    };

    return AppCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        spacing: AppSpacing.sm,
        children: [
          Text(l10n.checkInSampleTitle, style: textTheme.titleMedium),
          Text(
            l10n.checkInSampleHint,
            style: textTheme.bodySmall?.copyWith(
              color: AppColors.onSurfaceVariant,
            ),
          ),
          for (final scan in SampleScan.values)
            AppButton(
              label: labels[scan]!,
              variant: scan == SampleScan.atGym
                  ? AppButtonVariant.primary
                  : AppButtonVariant.secondary,
              onPressed: isSending ? null : () => onScan(scan),
            ),
        ],
      ),
    );
  }
}
