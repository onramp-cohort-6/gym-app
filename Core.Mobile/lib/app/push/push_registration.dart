import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/push/push_config.dart';
import 'package:gymhive/app/push/push_devices_repository.dart';
import 'package:gymhive/app/push/push_token_source.dart';
import 'package:gymhive/app/session_provider.dart';

final pushTokenSourceProvider = Provider<PushTokenSource>(
  (ref) => PushConfig.isConfigured
      ? FirebasePushTokenSource()
      : const DisabledPushTokenSource(),
);

/// Whether push registration has a server to talk to. There is none yet, so a
/// release build does nothing (no permission prompt, no token, no request);
/// debug builds and tests use the fake.
final pushRegistrationEnabledProvider = Provider<bool>((ref) => kDebugMode);

final pushDevicesRepositoryProvider = Provider<PushDevicesRepository>((ref) {
  if (!ref.watch(pushRegistrationEnabledProvider)) {
    throw StateError('No push devices data source.');
  }
  return FakePushDevicesRepository();
});

/// Registers this phone for push after sign-in and removes it at sign-out.
///
/// Push never blocks the member: every failure (permission refused, push
/// switched off on the server, no network) is logged and ignored.
final pushRegistrationProvider = Provider<PushRegistration>((ref) {
  final enabled = ref.watch(pushRegistrationEnabledProvider);
  final registration = PushRegistration(
    tokens: ref.watch(pushTokenSourceProvider),
    devices: enabled ? ref.watch(pushDevicesRepositoryProvider) : null,
  );
  ref.onDispose(registration.dispose);
  if (!enabled) return registration;
  ref.listen<bool>(sessionProvider.select((s) => s.signedIn), (_, signedIn) {
    if (signedIn) {
      unawaited(registration.register());
    } else {
      registration.stopListening();
    }
  }, fireImmediately: true);
  return registration;
});

class PushRegistration {
  PushRegistration({
    required this.tokens,
    required this.devices,
    this.signOutWait = const Duration(seconds: 3),
  });

  /// How long sign-out waits for each push step, so a dead network never holds the member signed in.
  final Duration signOutWait;

  final PushTokenSource tokens;

  /// Null while push registration is switched off: every call does nothing.
  final PushDevicesRepository? devices;

  static const platform = 'android';

  StreamSubscription<String>? _refresh;
  Future<void>? _registering;

  /// Asks for permission, then registers the token and keeps it up to date.
  Future<void> register() =>
      _registering ??= _register().whenComplete(() => _registering = null);

  Future<void> _register() async {
    final devices = this.devices;
    if (devices == null) return;
    try {
      if (!await tokens.requestPermission()) return;
      final token = await tokens.token();
      if (token == null) return;
      await devices.register(token: token, platform: platform);
      await _refresh?.cancel();
      _refresh = tokens.onTokenRefresh.listen(_registerQuietly);
    } on Object catch (error) {
      debugPrint('Push registration skipped: ${error.runtimeType}');
    }
  }

  Future<void> _registerQuietly(String token) async {
    final devices = this.devices;
    if (devices == null) return;
    try {
      await devices.register(token: token, platform: platform);
    } on Object catch (error) {
      debugPrint('Push token refresh not sent: ${error.runtimeType}');
    }
  }

  /// Removes this phone from the member's devices, then forgets the token.
  /// Call it before the session ends, while the API still accepts the member.
  Future<void> unregister() async {
    final devices = this.devices;
    if (devices == null) return;
    stopListening();
    try {
      await _removeThisPhone(devices).timeout(signOutWait);
    } on Object catch (error) {
      debugPrint('Push device not removed: ${error.runtimeType}');
    }
    try {
      await tokens.deleteToken().timeout(signOutWait);
    } on Object catch (error) {
      debugPrint('Push token not deleted: ${error.runtimeType}');
    }
  }

  Future<void> _removeThisPhone(PushDevicesRepository devices) async {
    await _registering;
    final token = await tokens.token();
    if (token == null) return;
    final hint = tokenHintOf(token);
    for (final device in await devices.list()) {
      if (device.tokenHint == hint) await devices.remove(device.id);
    }
  }

  void stopListening() {
    unawaited(_refresh?.cancel());
    _refresh = null;
  }

  void dispose() => stopListening();
}
