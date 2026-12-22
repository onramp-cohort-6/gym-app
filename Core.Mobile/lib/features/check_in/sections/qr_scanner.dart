import 'dart:async';

import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile_scanner/mobile_scanner.dart';

/// Builds the camera preview and reports the text of each QR code it sees.
typedef QrCameraBuilder = Widget Function({
  required ValueChanged<String> onCode,
  required VoidCallback onOpenSettings,
});

/// The scan area of screen 03. It reports one code, then waits: the camera
/// starts again with "Scan again", so a poster that stays in view is never
/// sent twice.
///
/// The camera runs only while this page is on screen.
class QrScanner extends StatefulWidget {
  const QrScanner({
    required this.cameraBuilder,
    required this.isSending,
    required this.onScan,
    required this.onOpenSettings,
    super.key,
  });

  final QrCameraBuilder cameraBuilder;
  final bool isSending;
  final ValueChanged<String> onScan;

  /// Opens the app's settings, for a denied camera permission.
  final VoidCallback onOpenSettings;

  @override
  State<QrScanner> createState() => _QrScannerState();
}

class _QrScannerState extends State<QrScanner> {
  bool _scanned = false;

  void _onCode(String code) {
    if (_scanned || widget.isSending) return;
    setState(() => _scanned = true);
    widget.onScan(code);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    // Off in a hidden tab and under another page.
    final pageVisible = TickerMode.valuesOf(context).enabled;

    final Widget content;
    if (widget.isSending) {
      content = const AppStateView.loading();
    } else if (_scanned) {
      content = Center(
        child: AppButton(
          label: l10n.checkInScanAgain,
          icon: Symbols.qr_code_scanner,
          expand: false,
          onPressed: () => setState(() => _scanned = false),
        ),
      );
    } else if (pageVisible) {
      content = widget.cameraBuilder(
        onCode: _onCode,
        onOpenSettings: widget.onOpenSettings,
      );
    } else {
      content = const SizedBox.expand();
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.md,
      children: [
        AspectRatio(
          aspectRatio: 1,
          child: ClipRRect(
            borderRadius: AppRadii.lg,
            child: ColoredBox(color: AppColors.surface, child: content),
          ),
        ),
        Text(
          l10n.checkInScanTitle,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.titleMedium,
        ),
        Text(
          l10n.checkInScanHint,
          textAlign: TextAlign.center,
          style: Theme.of(context).textTheme.bodySmall
              ?.copyWith(color: AppColors.onSurfaceVariant),
        ),
      ],
    );
  }
}

/// The real camera, QR codes only. Asks for the camera permission when shown,
/// and stops while the app is in the background.
class DeviceQrCamera extends StatefulWidget {
  const DeviceQrCamera({
    required this.onCode,
    required this.onOpenSettings,
    super.key,
  });

  final ValueChanged<String> onCode;
  final VoidCallback onOpenSettings;

  @override
  State<DeviceQrCamera> createState() => _DeviceQrCameraState();
}

class _DeviceQrCameraState extends State<DeviceQrCamera> {
  final _controller = MobileScannerController(
    formats: const [BarcodeFormat.qrCode],
  );
  late final AppLifecycleListener _lifecycle;

  @override
  void initState() {
    super.initState();
    // Stops the camera itself: a hidden app draws no frames, so rebuilding
    // without it would come too late. Not onInactive, because the permission
    // dialog also makes the app inactive.
    _lifecycle = AppLifecycleListener(
      onHide: () => unawaited(_controller.stop()),
      onShow: () => unawaited(_restart()),
    );
  }

  /// Also picks up a permission that was just given in the settings.
  Future<void> _restart() async {
    try {
      await _controller.start();
    } on MobileScannerException {
      // Already starting, or closed meanwhile. Other errors are in its state.
    }
  }

  @override
  void dispose() {
    _lifecycle.dispose();
    unawaited(_controller.dispose());
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return Stack(
      fit: StackFit.expand,
      children: [
        Semantics(
          label: l10n.checkInCameraLabel,
          child: MobileScanner(
            controller: _controller,
            placeholderBuilder: (context) => const AppStateView.loading(),
            onDetect: (capture) {
              final code = capture.barcodes.firstOrNull?.rawValue;
              if (code != null && code.isNotEmpty) widget.onCode(code);
            },
            errorBuilder: (context, error) =>
                error.errorCode == MobileScannerErrorCode.permissionDenied
                ? AppStateView.empty(
                    icon: Symbols.no_photography,
                    title: l10n.checkInCameraDeniedTitle,
                    message: l10n.checkInCameraDeniedMessage,
                    actionLabel: l10n.checkInOpenSettings,
                    onAction: widget.onOpenSettings,
                  )
                : AppStateView.empty(
                    icon: Symbols.no_photography,
                    title: l10n.checkInCameraErrorTitle,
                    message: l10n.checkInCameraErrorMessage,
                  ),
          ),
        ),
        PositionedDirectional(
          end: AppSpacing.sm,
          bottom: AppSpacing.sm,
          child: ValueListenableBuilder(
            valueListenable: _controller,
            builder: (context, state, _) {
              final hasTorch =
                  state.isRunning && state.torchState != TorchState.unavailable;
              if (!hasTorch) return const SizedBox.shrink();
              final isOn = state.torchState == TorchState.on;
              return AppIconButton(
                icon: isOn ? Symbols.flashlight_off : Symbols.flashlight_on,
                label: isOn ? l10n.checkInTorchOff : l10n.checkInTorchOn,
                isFilled: true,
                onPressed: _controller.toggleTorch,
              );
            },
          ),
        ),
      ],
    );
  }
}
