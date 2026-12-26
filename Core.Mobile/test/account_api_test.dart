import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/account_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

Map<String, Object?> _policy(List<String> features) => {
  'capabilities': <String, bool>{},
  'mfaChannels': <String>[],
  'mfaChannelRetiring': null,
  'mustVerifyEmail': false,
  'features': features,
  'setupRequired': false,
};

void main() {
  test('the account profile comes from the starter route', () async {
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

    final profile = await apiContainer(adapter)
        .read(accountApiProvider)
        .profile();

    expect(adapter.requests.single.path, '/api/v1/account/profile');
    expect(profile.email, 'layla@example.com');
    expect(profile.gender, isNull);
  });

  test('the features that are on come from the policy', () async {
    final adapter = okAdapter((_, _) => _policy(['gym.shop', 'gym.chat']));

    final features = await apiContainer(adapter)
        .read(accountApiProvider)
        .enabledFeatures();

    expect(adapter.requests.single.path, '/api/v1/me/policy');
    expect(features, {'gym.shop', 'gym.chat'});
  });

  test('change password posts both passwords', () async {
    final adapter = okAdapter((_, _) => null);

    await apiContainer(adapter)
        .read(accountApiProvider)
        .changePassword(currentPassword: 'old-pass', newPassword: 'new-pass');

    final request = adapter.requests.single;
    expect(request.path, '/api/v1/users/me/change-password');
    expect(jsonDecode(request.data as String), {
      'currentPassword': 'old-pass',
      'newPassword': 'new-pass',
    });
  });

  test('a refused new password keeps the field errors', () async {
    final adapter = FakeHttpAdapter(
      (_) => jsonBody(422, {
        'status': false,
        'message': 'Validation failed.',
        'code': 'Validation.Failed',
        'errors': {
          'newPassword': ['Too short.'],
        },
        'payload': null,
      }),
    );

    expect(
      apiContainer(adapter)
          .read(accountApiProvider)
          .changePassword(currentPassword: 'old-pass', newPassword: 'x'),
      throwsA(
        isA<ApiException>().having(
          (e) => e.fieldErrors['newPassword'],
          'fieldErrors',
          ['Too short.'],
        ),
      ),
    );
  });

  test('sessions list and revoke', () async {
    final adapter = okAdapter(
      (method, _) => method == 'GET'
          ? [
              {
                'sessionId': 's-1',
                'ipAddress': null,
                'userAgent': 'Android',
                'createdAt': '20122026 08:00:00',
                'expiresAt': '27122026 08:00:00',
                'isCurrentSession': true,
                'isSuspicious': false,
                'anomalyReasons': <String>[],
              },
            ]
          : null,
    );
    final api = apiContainer(adapter).read(accountApiProvider);

    final sessions = await api.sessions();
    await api.revokeSession('s-2');

    expect(sessions.single.isCurrentSession, isTrue);
    expect(sessions.single.expiresAtUtc, DateTime.utc(2026, 12, 27, 8));
    expect(adapter.requests.last.method, 'DELETE');
    expect(adapter.requests.last.path, '/api/v1/account/sessions/s-2');
  });
}
