import 'package:flutter/foundation.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/settings/settings_models.dart';
import 'package:gymhive/features/settings/settings_providers.dart';
import 'package:gymhive/features/settings/settings_repository.dart';
import 'package:gymhive/features/settings/settings_validators.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

/// The settings repository the app really uses, over a fake network.
void main() {
  SettingsRepository repositoryOf(FakeHttpAdapter adapter) =>
      apiContainer(adapter).read(settingsRepositoryProvider);

  Map<String, Object?> session(String id, {required bool current}) => {
    'sessionId': id,
    'ipAddress': null,
    'userAgent': 'GYMHIVE (Android)',
    'createdAt': '10012030 09:30:00',
    'expiresAt': '17012030 09:30:00',
    'isCurrentSession': current,
    'isSuspicious': !current,
    'anomalyReasons': <String>[],
  };

  test('the account is the starter profile', () async {
    final adapter = okAdapter(
      (_, _) => {
        'firstName': 'Layla',
        'lastName': 'Haddad',
        'email': 'layla@example.com',
        'birthday': '',
        'phoneNumber': '',
        'address': '',
        'postcode': '',
        'city': '',
        'country': '',
        'img': '',
        'gender': null,
      },
    );

    final account = await repositoryOf(adapter).account();

    expect(adapter.requests.single.path, '/api/v1/account/profile');
    expect(
      (account.name, account.email),
      ('Layla Haddad', 'layla@example.com'),
    );
  });

  test('sessions are listed and one is revoked', () async {
    final adapter = okAdapter(
      (method, _) => method == 'GET'
          ? [session('a', current: true), session('b', current: false)]
          : null,
    );
    final repository = repositoryOf(adapter);

    final sessions = await repository.sessions();
    await repository.revokeSession('b');

    expect([for (final s in sessions) s.isCurrent], [true, false]);
    expect(sessions.last.isSuspicious, isTrue);
    expect(sessions.first.createdAt.toUtc(), DateTime.utc(2030, 1, 10, 9, 30));
    expect(adapter.requests.last.method, 'DELETE');
    expect(adapter.requests.last.path, '/api/v1/account/sessions/b');
  });

  Future<PasswordException> refusal(int status, Object? body) async {
    final adapter = FakeHttpAdapter((_) => jsonBody(status, body));
    try {
      await repositoryOf(adapter).changePassword(
        currentPassword: 'old-password-1234',
        newPassword: 'new-password-5678',
      );
    } on PasswordException catch (error) {
      return error;
    }
    return fail('The change should have been refused.');
  }

  test('a wrong current password is told apart', () async {
    final error = await refusal(401, {
      'status': false,
      'code': 'Auth.InvalidCredentials',
      'message': 'Current password is incorrect.',
    });

    expect(error.failure, PasswordFailure.wrongCurrent);
  });

  test('the broken policy rules of the server are read by code', () async {
    final error = await refusal(422, {
      'status': false,
      'code': 'Validation.Failed',
      'errors': {
        'NewPassword': [
          'Password.NoUppercase: Password must contain at least one uppercase letter',
          'Password.NoDigit: Password must contain at least one digit',
          'Auth.PasswordUnchanged',
        ],
      },
    });

    expect(error.failure, PasswordFailure.refused);
    expect(error.rules, {
      PasswordRule.uppercase,
      PasswordRule.digit,
      PasswordRule.unchanged,
    });
  });

  test('an unknown refusal stays general', () async {
    final error = await refusal(500, {'status': false});

    expect(error.failure, PasswordFailure.unknown);
  });

  test('every request names the device for the sessions list', () async {
    final adapter = okAdapter((_, _) => <Object>[]);

    await repositoryOf(adapter).sessions();

    expect(
      adapter.requests.single.headers['User-Agent'],
      appUserAgent(defaultTargetPlatform),
    );
    expect(
      deviceKindOf(appUserAgent(TargetPlatform.android)),
      DeviceKind.android,
    );
    expect(deviceKindOf(appUserAgent(TargetPlatform.iOS)), DeviceKind.ios);
  });
}
