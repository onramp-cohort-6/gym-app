import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/push/push_devices_repository.dart';
import 'package:gymhive/app/push/push_registration.dart';
import 'package:gymhive/app/push/push_token_source.dart';
import 'package:gymhive/app/session_provider.dart';

/// A token source that hands out [current] when [allowed].
class _FakeTokens implements PushTokenSource {
  _FakeTokens({this.allowed = true});

  bool allowed;
  String? current = 'token-aaaaaa111111';
  int prompts = 0;
  final refreshes = StreamController<String>.broadcast();

  @override
  Future<bool> requestPermission() async {
    prompts++;
    return allowed;
  }

  @override
  Future<String?> token() async => current;

  @override
  Stream<String> get onTokenRefresh => refreshes.stream;

  @override
  Future<void> deleteToken() async => current = null;
}

class _FailingDevices extends FakePushDevicesRepository {
  @override
  Future<PushDevice> register({
    required String token,
    required String platform,
  }) => throw StateError('push switched off on the server');
}

const _signedOut = SessionState(
  signedIn: false,
  membershipStatus: MembershipStatus.none,
);
const _signedIn = SessionState(
  signedIn: true,
  membershipStatus: MembershipStatus.active,
);

/// A container that starts signed out, with push watched like the app does.
ProviderContainer _container(
  PushTokenSource tokens,
  PushDevicesRepository devices,
) {
  final container = ProviderContainer(
    overrides: [
      pushTokenSourceProvider.overrideWithValue(tokens),
      pushDevicesRepositoryProvider.overrideWithValue(devices),
    ],
  );
  addTearDown(container.dispose);
  container.read(sessionProvider.notifier).set(_signedOut);
  container.read(pushRegistrationProvider);
  return container;
}

Future<void> _settle() => Future<void>.delayed(Duration.zero);

void main() {
  test('signing in registers this phone', () async {
    final tokens = _FakeTokens();
    final devices = FakePushDevicesRepository();
    final container = _container(tokens, devices);
    expect(devices.tokens, isEmpty);

    container.read(sessionProvider.notifier).set(_signedIn);
    await _settle();

    expect(tokens.prompts, 1);
    expect(devices.tokens, ['token-aaaaaa111111']);
  });

  test('signing out removes this phone and forgets the token', () async {
    final tokens = _FakeTokens();
    final devices = FakePushDevicesRepository();
    await devices.register(token: 'other-phone-222222', platform: 'android');
    final container = _container(tokens, devices);
    container.read(sessionProvider.notifier).set(_signedIn);
    await _settle();

    await container.read(pushRegistrationProvider).unregister();

    expect(devices.tokens, ['other-phone-222222']);
    expect(tokens.current, isNull);
  });

  test('a new token is registered while signed in', () async {
    final tokens = _FakeTokens();
    final devices = FakePushDevicesRepository();
    final container = _container(tokens, devices);
    container.read(sessionProvider.notifier).set(_signedIn);
    await _settle();

    tokens.refreshes.add('token-bbbbbb333333');
    await _settle();

    expect(devices.tokens, contains('token-bbbbbb333333'));
  });

  test('refused permission registers nothing', () async {
    final tokens = _FakeTokens(allowed: false);
    final devices = FakePushDevicesRepository();
    final container = _container(tokens, devices);
    container.read(sessionProvider.notifier).set(_signedIn);
    await _settle();

    expect(devices.tokens, isEmpty);
  });

  test('a server refusal never breaks sign-in or sign-out', () async {
    final tokens = _FakeTokens();
    final container = _container(tokens, _FailingDevices());
    container.read(sessionProvider.notifier).set(_signedIn);
    await _settle();

    await container.read(pushRegistrationProvider).unregister();
    expect(tokens.current, isNull);
  });

  test('sign-out does not wait for a server that never answers', () async {
    final tokens = _FakeTokens();
    final registration = PushRegistration(
      tokens: tokens,
      devices: _SilentDevices(),
      signOutWait: const Duration(milliseconds: 20),
    );

    await registration.unregister().timeout(const Duration(seconds: 2));

    expect(tokens.current, isNull);
  });

  test('a build without Firebase asks nothing and registers nothing', () async {
    final devices = FakePushDevicesRepository();
    final container = _container(const DisabledPushTokenSource(), devices);
    container.read(sessionProvider.notifier).set(_signedIn);
    await _settle();

    expect(devices.tokens, isEmpty);
  });
}

class _SilentDevices extends FakePushDevicesRepository {
  @override
  Future<List<PushDevice>> list() => Completer<List<PushDevice>>().future;
}
