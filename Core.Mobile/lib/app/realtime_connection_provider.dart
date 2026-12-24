import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/infrastructure/api/realtime_api.dart';

/// Keeps the live connection following the session: open while the member is
/// signed in to a gym and the app is on screen. A gym switch connects again,
/// because the server chooses the gym's events when the connection opens.
///
/// In the background Android cuts the connection anyway; push covers that
/// time, and coming back reads again what was missed.
final realtimeConnectionProvider = Provider<void>((ref) {
  final hasGym = ref.watch(
    sessionProvider.select((s) => s.signedIn && s.hasGym),
  );
  final gymId = ref.watch(activeGymIdProvider);
  if (!hasGym || gymId == null) return;

  final client = ref.watch(realtimeClientProvider)..start();
  final lifecycle = AppLifecycleListener(
    onPause: client.stop,
    onRestart: () => client.start(missed: true),
  );
  ref.onDispose(() {
    lifecycle.dispose();
    client.stop();
  });
});
