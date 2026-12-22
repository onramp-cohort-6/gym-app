import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/check_in/check_in_messages.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_providers.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:gymhive/features/check_in/sections/sample_scan_panel.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The check-in tab (screen 03). Until the camera scanner lands (#86) it
/// shows today's status and, with sample data, sample scans.
class CheckInPage extends ConsumerWidget {
  const CheckInPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(checkInRepositoryProvider);
    final appBar = AppTopBar(title: l10n.navCheckIn);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    final isSending = ref.watch(checkInControllerProvider);
    final status = ref.watch(checkInStatusProvider);

    Future<void> send(SampleScan scan) async {
      final outcome = await ref
          .read(checkInControllerProvider.notifier)
          .submitSample(scan);
      if (outcome != null && context.mounted) {
        context.go(
          outcome is CheckInAccepted
              ? AppRoutes.checkInSuccess
              : AppRoutes.checkInRefused,
          extra: outcome,
        );
      }
    }

    return Scaffold(
      appBar: appBar,
      body: switch (status) {
        AsyncData(:final value) => ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.page),
          children: [
            if (repository.usesSampleData) ...[
              AppBanner(message: l10n.sampleDataMessage),
              const SizedBox(height: AppSpacing.md),
            ],
            if (value.checkedInToday) ...[
              _AlreadyToday(checkedInAt: value.checkedInAt),
              const SizedBox(height: AppSpacing.md),
            ],
            if (repository.usesSampleData)
              SampleScanPanel(onScan: send, isSending: isSending),
          ],
        ),
        AsyncError() => AppStateView.error(
          onRetry: () => ref.invalidate(checkInStatusProvider),
        ),
        _ => const AppStateView.loading(),
      },
    );
  }
}

/// "Already checked in" is information, not an error.
class _AlreadyToday extends StatelessWidget {
  const _AlreadyToday({required this.checkedInAt});

  final DateTime? checkedInAt;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final at = checkedInAt;
    final text = refusalMessage(
      l10n,
      CheckInRefusal.alreadyToday,
      checkedInAtTime: at == null ? null : formatCheckInTime(context, at),
    );
    return AppBanner(message: text.message, status: AppStatus.success);
  }
}
