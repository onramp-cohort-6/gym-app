import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/check_in/check_in_messages.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_providers.dart';
import 'package:gymhive/features/check_in/sections/qr_scanner.dart';
import 'package:gymhive/features/check_in/sections/sample_scan_panel.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The check-in tab (screen 03): scan the gym's printed QR code. Once today's
/// check-in is done the camera stays off.
class CheckInPage extends ConsumerStatefulWidget {
  const CheckInPage({super.key});

  @override
  ConsumerState<CheckInPage> createState() => _CheckInPageState();
}

class _CheckInPageState extends ConsumerState<CheckInPage> {
  late final AppLifecycleListener _lifecycle;
  bool? _tabVisible;

  @override
  void initState() {
    super.initState();
    // The day can change while the app is away, and the server decides what
    // today is. onShow, not onResume: the camera and location permission
    // dialogs also cause a resume.
    _lifecycle = AppLifecycleListener(onShow: _reload);
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    // The tabs stay mounted in the background; tickers are off in a hidden one.
    final visible = TickerMode.valuesOf(context).enabled;
    final cameBack = _tabVisible == false && visible;
    _tabVisible = visible;
    if (cameBack) {
      // Not during the build: wait for the end of the frame.
      WidgetsBinding.instance.addPostFrameCallback((_) => _reload());
    }
  }

  @override
  void dispose() {
    _lifecycle.dispose();
    super.dispose();
  }

  void _reload() {
    if (mounted) ref.invalidate(checkInStatusProvider);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final repository = ref.watch(checkInRepositoryProvider);
    final appBar = AppTopBar(title: l10n.navCheckIn);
    if (repository == null) {
      return Scaffold(appBar: appBar, body: const AppStateView.comingSoon());
    }

    final isSending = ref.watch(checkInControllerProvider);
    final status = ref.watch(checkInStatusProvider);

    Future<void> open(Future<CheckInOutcome?> attempt) async {
      try {
        final outcome = await attempt;
        if (outcome == null || !context.mounted) return;
        context.go(
          outcome is CheckInAccepted
              ? AppRoutes.checkInSuccess
              : AppRoutes.checkInRefused,
          extra: outcome,
        );
      } on LocationNotFoundException {
        if (!context.mounted) return;
        showAppSnackBar(
          context,
          l10n.checkInLocationNotFound,
          status: AppStatus.warning,
        );
      } on Exception {
        if (!context.mounted) return;
        showAppSnackBar(
          context,
          l10n.checkInSendFailed,
          status: AppStatus.error,
        );
      }
    }

    final controller = ref.read(checkInControllerProvider.notifier);

    return Scaffold(
      appBar: appBar,
      // A reload keeps the old answer on screen until the new one is there.
      body: switch (status) {
        AsyncValue(hasValue: true, :final requireValue) => ListView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.page),
          children: [
            if (repository.usesSampleData) ...[
              AppBanner(message: l10n.sampleDataMessage),
              const SizedBox(height: AppSpacing.md),
            ],
            if (requireValue.checkedInToday) ...[
              _AlreadyToday(checkedInAt: requireValue.checkedInAt),
              const SizedBox(height: AppSpacing.md),
            ] else ...[
              QrScanner(
                cameraBuilder: ref.watch(qrCameraProvider),
                isSending: isSending,
                onScan: (code) => open(controller.submitScan(code)),
                onOpenSettings: ref
                    .read(locationSourceProvider)
                    .openAppSettings,
              ),
              const SizedBox(height: AppSpacing.xl),
            ],
            if (repository.usesSampleData)
              SampleScanPanel(
                onScan: (scan) => open(controller.submitSample(scan)),
                isSending: isSending,
              ),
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
