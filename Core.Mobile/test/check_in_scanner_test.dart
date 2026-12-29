import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/check_in/check_in_location.dart';
import 'package:gymhive/features/check_in/check_in_models.dart';
import 'package:gymhive/features/check_in/check_in_providers.dart';
import 'package:gymhive/features/check_in/check_in_repository.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';
import 'package:gymhive/features/check_in/sections/qr_scanner.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';
import 'package:mobile_scanner/mobile_scanner.dart';

/// The QR scanner with the location check (#86), with a fake camera, location
/// and server.
const atGym = LocationFound(
  SampleCheckInRepository.gymLatitude,
  SampleCheckInRepository.gymLongitude,
);

class FakeLocation implements LocationSource {
  FakeLocation(this.location);

  MemberLocation location;
  var settingsOpened = 0;

  @override
  Future<MemberLocation> locate() async => location;

  @override
  Future<void> openLocationSettings() async => settingsOpened++;

  @override
  Future<void> openAppSettings() async {}
}

/// A camera that works, and knows if it is on.
class FakeCamera extends MobileScannerPlatform {
  final codes = StreamController<BarcodeCapture?>.broadcast();
  var isOn = false;

  @override
  Stream<BarcodeCapture?> get barcodesStream => codes.stream;

  @override
  Stream<TorchState> get torchStateStream => const Stream.empty();

  @override
  Stream<double> get zoomScaleStateStream => const Stream.empty();

  @override
  Widget buildCameraView() => const SizedBox.expand();

  @override
  Future<MobileScannerViewAttributes> start(StartOptions startOptions) async {
    isOn = true;
    return const MobileScannerViewAttributes(
      cameraDirection: CameraFacing.back,
      currentTorchMode: TorchState.off,
      size: Size(480, 640),
    );
  }

  @override
  Future<void> stop({bool force = false}) async => isOn = false;

  @override
  Future<void> dispose() async => isOn = false;
}

/// Records each request. It can lose the connection before the answer.
class RecordingRepository implements CheckInRepository {
  final _sample = SampleCheckInRepository(latency: Duration.zero);
  final requests = <({double? latitude, String key})>[];
  var loseAnswers = 0;
  var statusCalls = 0;

  /// What the server says today is, instead of the sample.
  CheckInStatus? statusOverride;

  @override
  bool get usesSampleData => false;

  @override
  Future<CheckInStatus> getStatus() {
    statusCalls++;
    return statusOverride != null
        ? Future.value(statusOverride)
        : _sample.getStatus();
  }

  @override
  Future<CheckInOutcome> checkIn({
    required String qrToken,
    required double? latitude,
    required double? longitude,
    required String idempotencyKey,
  }) async {
    requests.add((latitude: latitude, key: idempotencyKey));
    final outcome = await _sample.checkIn(
      qrToken: qrToken,
      latitude: latitude,
      longitude: longitude,
      idempotencyKey: idempotencyKey,
    );
    if (loseAnswers-- > 0) throw Exception('connection lost');
    return outcome;
  }
}

void main() {
  late FakeLocation location;
  late RecordingRepository repository;
  late ProviderContainer container;

  Future<void> open(
    WidgetTester tester, {
    MemberLocation at = atGym,
    String language = 'en',
    CheckInStatus? status,
  }) async {
    location = FakeLocation(at);
    repository = RecordingRepository()..statusOverride = status;
    container = ProviderContainer(
      overrides: [
        checkInRepositoryProvider.overrideWithValue(repository),
        locationSourceProvider.overrideWithValue(location),
        qrCameraProvider.overrideWithValue(
          ({required onCode, required onOpenSettings}) => TextButton(
            onPressed: () {
              // A poster that stays in view is read again and again.
              onCode(SampleCheckInRepository.qrToken);
              onCode(SampleCheckInRepository.qrToken);
            },
            child: const Text('fake camera'),
          ),
        ),
      ],
    );
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(Locale(language));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.checkIn);
    await tester.pumpAndSettle();
  }

  Future<void> tap(WidgetTester tester, String text) async {
    await tester.tap(find.text(text));
    await tester.pumpAndSettle();
  }

  String path() => container.read(routerProvider).state.uri.path;

  testWidgets('a scan at the gym is sent once with the location', (
    tester,
  ) async {
    await open(tester);
    await tap(tester, 'fake camera');
    expect(path(), AppRoutes.checkInSuccess);
    expect(repository.requests.length, 1);
    expect(repository.requests.single.latitude, isNotNull);

    container.read(routerProvider).go(AppRoutes.checkIn);
    await tester.pumpAndSettle();
    expect(find.textContaining('You already checked in'), findsOneWidget);
    expect(find.text('fake camera'), findsNothing);
  });

  testWidgets('without location access there are no points', (tester) async {
    await open(tester, at: const LocationDenied());
    await tap(tester, 'fake camera');
    expect(repository.requests.single.latitude, isNull);
    expect(path(), AppRoutes.checkInRefused);
    expect(find.text('Location access is off'), findsOneWidget);
    expect(find.textContaining('+'), findsNothing);
    final status = container.read(checkInStatusProvider).value;
    expect(status?.checkedInToday, isFalse);

    await tap(tester, 'Open location settings');
    expect(location.settingsOpened, 1);
  });

  testWidgets('with no position nothing is sent, and a new scan works', (
    tester,
  ) async {
    await open(tester, at: const LocationNotFound());
    await tap(tester, 'fake camera');
    expect(repository.requests, isEmpty);
    expect(path(), AppRoutes.checkIn);
    expect(find.textContaining("couldn't find your location"), findsOneWidget);
    expect(find.text('fake camera'), findsNothing);

    location.location = atGym;
    await tap(tester, 'Scan again');
    await tap(tester, 'fake camera');
    expect(path(), AppRoutes.checkInSuccess);
  });

  testWidgets('a retry after a lost answer uses the same key', (tester) async {
    await open(tester);
    repository.loseAnswers = 1;
    await tap(tester, 'fake camera');
    expect(find.textContaining("wasn't sent"), findsOneWidget);

    // The server did count it, so today's status says so already.
    final retry = container
        .read(checkInControllerProvider.notifier)
        .submitScan(SampleCheckInRepository.qrToken);
    await tester.pumpAndSettle();
    expect(await retry, isA<CheckInAccepted>());
    expect(repository.requests.map((request) => request.key).toSet().length, 1);
  });

  testWidgets('a retry from a new spot sends a new key', (tester) async {
    await open(tester);
    repository.loseAnswers = 1;
    await tap(tester, 'fake camera');
    expect(find.textContaining("wasn't sent"), findsOneWidget);

    // The member moved a few metres, still inside the gym.
    location.location = const LocationFound(33.8939, 35.5018);
    final retry = container
        .read(checkInControllerProvider.notifier)
        .submitScan(SampleCheckInRepository.qrToken);
    await tester.pumpAndSettle();
    expect(await retry, isA<CheckInRefused>());
    expect(repository.requests, hasLength(2));
    expect(repository.requests.first.latitude, isNot(33.8939));
    expect(repository.requests.last.latitude, 33.8939);
    expect(repository.requests.first.key, isNot(repository.requests.last.key));
  });

  const doneToday = CheckInStatus(
    checkedInToday: true,
    checkedInAt: null,
    gymLatitude: SampleCheckInRepository.gymLatitude,
    gymLongitude: SampleCheckInRepository.gymLongitude,
    radiusMeters: 100,
  );
  const newDay = CheckInStatus(
    checkedInToday: false,
    checkedInAt: null,
    gymLatitude: SampleCheckInRepository.gymLatitude,
    gymLongitude: SampleCheckInRepository.gymLongitude,
    radiusMeters: 100,
  );

  /// The app goes to the background and comes back to the front.
  Future<void> leaveAndReturn(WidgetTester tester) async {
    for (final state in [
      AppLifecycleState.inactive,
      AppLifecycleState.hidden,
      AppLifecycleState.paused,
      AppLifecycleState.hidden,
      AppLifecycleState.inactive,
      AppLifecycleState.resumed,
    ]) {
      tester.binding.handleAppLifecycleStateChanged(state);
    }
    await tester.pumpAndSettle();
  }

  testWidgets('the status is read again when the app comes back', (
    tester,
  ) async {
    await open(tester, status: doneToday);
    expect(find.textContaining('You already checked in'), findsOneWidget);
    expect(find.text('fake camera'), findsNothing);
    final calls = repository.statusCalls;

    // Midnight passed: the server now says it is a new day.
    repository.statusOverride = newDay;
    await leaveAndReturn(tester);
    expect(repository.statusCalls, greaterThan(calls));
    expect(find.text('fake camera'), findsOneWidget);
  });

  testWidgets('the status is read again when the member returns to the tab', (
    tester,
  ) async {
    await open(tester, status: doneToday);
    expect(find.text('fake camera'), findsNothing);

    container.read(routerProvider).go(AppRoutes.home);
    await tester.pumpAndSettle();
    repository.statusOverride = newDay;
    container.read(routerProvider).go(AppRoutes.checkIn);
    await tester.pumpAndSettle();
    expect(find.text('fake camera'), findsOneWidget);
  });

  testWidgets('after a gym switch the tab shows the new gym status', (
    tester,
  ) async {
    await open(tester, status: doneToday);
    expect(find.text('fake camera'), findsNothing);

    repository.statusOverride = newDay;
    container.read(activeGymIdProvider.notifier).set('other-gym');
    await tester.pumpAndSettle();
    expect(find.text('fake camera'), findsOneWidget);
  });

  testWidgets('the camera is off while another tab is open', (tester) async {
    await open(tester);
    expect(find.text('fake camera'), findsOneWidget);
    container.read(routerProvider).go(AppRoutes.home);
    await tester.pumpAndSettle();
    expect(find.text('fake camera', skipOffstage: false), findsNothing);
  });

  testWidgets('the camera stops while the app is in the background', (
    tester,
  ) async {
    final camera = FakeCamera();
    final before = MobileScannerPlatform.instance;
    MobileScannerPlatform.instance = camera;
    addTearDown(() => MobileScannerPlatform.instance = before);
    final codes = <String>[];
    await tester.pumpWidget(
      MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        home: DeviceQrCamera(onCode: codes.add, onOpenSettings: () {}),
      ),
    );
    await tester.pumpAndSettle();
    expect(camera.isOn, isTrue);

    camera.codes.add(
      const BarcodeCapture(barcodes: [Barcode(rawValue: 'gym-token')]),
    );
    await tester.pump();
    expect(codes, ['gym-token']);

    final lifecycle = tester.binding.handleAppLifecycleStateChanged;
    lifecycle(AppLifecycleState.inactive);
    await tester.pump();
    expect(camera.isOn, isTrue, reason: 'a permission dialog is open');
    lifecycle(AppLifecycleState.hidden);
    await tester.pump();
    expect(camera.isOn, isFalse);

    lifecycle(AppLifecycleState.inactive);
    lifecycle(AppLifecycleState.resumed);
    await tester.pumpAndSettle();
    expect(camera.isOn, isTrue);

    await tester.pumpWidget(const SizedBox());
    await tester.pumpAndSettle();
    expect(camera.isOn, isFalse);
  });

  testWidgets('shows the scan texts in Arabic', (tester) async {
    await open(tester, language: 'ar');
    expect(find.text('امسح رمز QR المطبوع في ناديك'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}
