import 'dart:async';

import 'package:mobile_scanner/mobile_scanner.dart';

/// Runs before every test file. Tests have no camera: the check-in tab then
/// shows its "camera doesn't work" state instead of loading forever.
Future<void> testExecutable(FutureOr<void> Function() testMain) async {
  MobileScannerPlatform.instance = _NoCamera();
  await testMain();
}

class _NoCamera extends MobileScannerPlatform {
  @override
  Stream<BarcodeCapture?> get barcodesStream => const Stream.empty();

  @override
  Stream<TorchState> get torchStateStream => const Stream.empty();

  @override
  Stream<double> get zoomScaleStateStream => const Stream.empty();

  @override
  Future<MobileScannerViewAttributes> start(StartOptions startOptions) =>
      throw const MobileScannerException(
        errorCode: MobileScannerErrorCode.unsupported,
      );

  @override
  Future<void> stop({bool force = false}) async {}

  @override
  Future<void> dispose() async {}
}
