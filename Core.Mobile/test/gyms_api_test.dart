import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

Map<String, Object?> _profile({String? experienceLevel = 'Beginner'}) => {
  'userId': 'u-1',
  'firstName': 'Layla',
  'lastName': 'Haddad',
  'displayName': 'Layla H.',
  'avatarUrl': null,
  'username': 'layla',
  'memberNumber': 'M-0007',
  'bio': null,
  'goals': null,
  'experienceLevel': experienceLevel,
  'preferredTimes': [
    {'day': 'Monday', 'from': '06:30', 'to': '08:00'},
  ],
  'dateOfBirth': '05031995',
  'gender': 2,
  'levelName': 'Level 4',
  'lookingForPartner': true,
  'showOnLeaderboard': true,
  'pushEnabled': true,
  'inAppEnabled': false,
};

void main() {
  test('preview and join send the code in the body', () async {
    final adapter = okAdapter(
      (_, path) => path.endsWith('/preview')
          ? {
              'gymName': 'Harbor Gym',
              'logoUrl': null,
              'address': '1 Example Street',
              'description': null,
              'codeKind': 'Member',
              'requiresApproval': true,
            }
          : {'gymId': 'g-1', 'status': 'Pending'},
    );
    final api = apiContainer(adapter).read(gymsApiProvider);

    final preview = await api.preview('ABCD2345');
    final answer = await api.join('ABCD2345');

    final [first, second] = adapter.requests;
    expect(first.path, '/api/v1/gyms/join/preview');
    expect(jsonDecode(first.data as String), {'code': 'ABCD2345'});
    expect(second.path, '/api/v1/Gyms/join');
    expect(second.data, {'code': 'ABCD2345'});
    expect(preview.codeKind, JoinCodeKind.member);
    expect(preview.requiresApproval, isTrue);
    expect(answer.gymId, 'g-1');
    expect(answer.pending, isTrue);
  });

  test(
    'join reads both answers: a bare gym id and gym id with status',
    () async {
      Future<JoinAnswer> joinAnswering(Object payload) =>
          apiContainer(okAdapter((_, _) => payload))
              .read(gymsApiProvider)
              .join('ABCD2345');

      final pending = await joinAnswering({
        'gymId': 'g-2',
        'status': 'Pending',
      });
      final active = await joinAnswering({'gymId': 'g-3', 'status': 'Active'});
      final bare = await joinAnswering('g-5');

      expect((pending.gymId, pending.pending), ('g-2', true));
      expect((active.gymId, active.pending), ('g-3', false));
      // A bare gym id (the answer before join approval) means the member is in.
      expect((bare.gymId, bare.pending), ('g-5', false));
      // A status the app does not know is never guessed.
      await expectLater(
        joinAnswering({'gymId': 'g-4', 'status': 'Other'}),
        throwsA(
          isA<ApiException>().having(
            (e) => e.kind,
            'kind',
            ApiFailureKind.unreadable,
          ),
        ),
      );
    },
  );

  test('my gyms come from the starter my-workspaces route', () async {
    final adapter = okAdapter(
      (_, _) => [
        {
          'workspaceId': 'g-1',
          'workspaceName': 'Harbor Gym',
          'roleId': 'r-1',
          'roleName': 'Member',
          'roleLevel': 3,
          'isCurrent': true,
          'isWorkspaceActive': true,
          'kind': 1,
          'displayName': 'Harbor',
          'logoUrl': null,
          'timeZone': 'Asia/Beirut',
          'currency': 'USD',
          'membershipStatus': 'Active',
        },
        {
          'workspaceId': 'g-2',
          'workspaceName': 'Waiting Gym',
          'roleId': 'r-1',
          'roleName': 'Member',
          'roleLevel': 4,
          'isCurrent': false,
          'isWorkspaceActive': true,
          'kind': 1,
          'membershipStatus': 'Pending',
        },
      ],
    );

    final gyms = await apiContainer(adapter).read(gymsApiProvider).myGyms();

    expect(adapter.requests.single.path, '/api/v1/Auth/my-workspaces');
    expect(gyms.first.isCurrent, isTrue);
    expect(gyms.first.displayName, 'Harbor');
    expect(gyms.first.isPendingApproval, isFalse);
    expect(gyms.last.isPendingApproval, isTrue);
    expect(gyms.last.isCurrent, isFalse);
  });

  test('leave sends the hide choice and reads the time', () async {
    final adapter = okAdapter(
      (_, _) => {'leftAt': '21122026 10:00:00', 'contentHidden': true},
    );

    final left = await apiContainer(adapter)
        .read(gymsApiProvider)
        .leave(hideMyContent: true);

    expect(adapter.requests.single.path, '/api/v1/gyms/mine/leave');
    expect(jsonDecode(adapter.requests.single.data as String), {
      'hideMyContent': true,
    });
    expect(left.leftAtUtc, DateTime.utc(2026, 12, 21, 10));
    expect(left.contentHidden, isTrue);
  });

  test('the invite code is the bare string', () async {
    final adapter = okAdapter((_, _) => {'inviteCode': 'K7PQ2MXW9R'});

    final code = await apiContainer(adapter).read(gymsApiProvider).inviteCode();

    expect(adapter.requests.single.path, '/api/v1/me/invite-code');
    expect(code, 'K7PQ2MXW9R');
  });

  test('the profile reads its level and birth date', () async {
    final adapter = okAdapter((_, _) => _profile());
    final api = apiContainer(adapter).read(gymsApiProvider);

    final profile = await api.profile();

    expect(adapter.requests.single.path, '/api/v1/me/profile');
    expect(profile.experienceLevel, ExperienceLevel.beginner);
    expect(profile.dateOfBirthDate, const GymDate(1995, 3, 5));
    expect(profile.preferredTimes.single.day, DayOfWeek.monday);
    expect(profile.gender?.value, 2);
  });

  test('a profile without a level reads as null', () async {
    final adapter = okAdapter((_, _) => _profile(experienceLevel: null));

    final profile = await apiContainer(adapter).read(gymsApiProvider).profile();

    expect(profile.experienceLevel, isNull);
  });

  test('update profile sends the wire formats', () async {
    final adapter = okAdapter((_, _) => _profile());
    final api = apiContainer(adapter).read(gymsApiProvider);

    await api.updateProfile(
      firstName: 'Layla',
      lastName: 'Haddad',
      experienceLevel: ExperienceLevel.intermediate,
      dateOfBirth: const GymDate(1995, 3, 5),
    );
    await api.updateProfile(firstName: 'Layla', lastName: 'Haddad');

    final [first, second] = adapter.requests;
    expect(first.method, 'PUT');
    final body = jsonDecode(first.data as String) as Map<String, Object?>;
    expect(body['experienceLevel'], 'Intermediate');
    expect(body['dateOfBirth'], '05031995');
    final cleared = jsonDecode(second.data as String) as Map<String, Object?>;
    expect(cleared['experienceLevel'], isNull);
    expect(cleared['dateOfBirth'], isNull);
  });

  test('update preferences sends only what is given', () async {
    final adapter = okAdapter(
      (_, _) => {
        'lookingForPartner': false,
        'showOnLeaderboard': true,
        'pushEnabled': true,
        'inAppEnabled': true,
      },
    );

    final prefs = await apiContainer(adapter)
        .read(gymsApiProvider)
        .updatePreferences(lookingForPartner: false);

    expect(adapter.requests.single.path, '/api/v1/me/preferences');
    final body = jsonDecode(
      adapter.requests.single.data as String,
    ) as Map<String, Object?>;
    expect(body['lookingForPartner'], isFalse);
    expect(body['pushEnabled'], isNull);
    expect(prefs.lookingForPartner, isFalse);
  });

  test('a wrong code is an ApiException with the API code', () async {
    final adapter = FakeHttpAdapter(
      (_) => jsonBody(404, {
        'status': false,
        'message': 'Invalid code.',
        'code': 'Gym.InvalidJoinCode',
        'errors': null,
        'payload': null,
      }),
    );

    expect(
      apiContainer(adapter).read(gymsApiProvider).join('WRONG'),
      throwsA(
        isA<ApiException>()
            .having((e) => e.status, 'status', 404)
            .having((e) => e.code, 'code', 'Gym.InvalidJoinCode'),
      ),
    );
  });

  test(
    'my gym entries tell a pending gym, with or without the status',
    () async {
      Map<String, Object?> row(String id, {String? status}) => {
        'workspaceId': id,
        'workspaceName': id,
        'roleId': 'r-1',
        'roleName': 'Member',
        'roleLevel': 4,
        'isCurrent': false,
        'isWorkspaceActive': true,
        'kind': 1,
        'membershipStatus': ?status,
      };
      final adapter = okAdapter(
        (_, _) => [
          row('g-1'),
          row('g-2', status: 'Pending'),
          row('g-3', status: 'active'),
        ],
      );

      final entries = await apiContainer(adapter)
          .read(gymsApiProvider)
          .myGymEntries();

      expect([for (final e in entries) e.pending], [false, true, false]);
    },
  );
}
