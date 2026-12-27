import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/features/profile/profile_repository.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart' show gymsApiProvider;
import 'package:gymhive/infrastructure/api/points_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

const _profile = {
  'userId': 'u-1',
  'firstName': 'Layla',
  'lastName': 'Haddad',
  'displayName': 'Layla H.',
  'avatarUrl': null,
  'username': 'layla',
  'memberNumber': null,
  'bio': 'Runner',
  'goals': null,
  'experienceLevel': 'Advanced',
  'preferredTimes': [
    {'day': 'Wednesday', 'from': '06:00', 'to': '10:00'},
  ],
  'dateOfBirth': '1995-03-05',
  'gender': 1,
  'levelName': 'Level 4',
  'lookingForPartner': true,
  'showOnLeaderboard': false,
  'pushEnabled': true,
  'inAppEnabled': true,
};

/// `RealProfileRepository` over a fake network.
void main() {
  late FakeHttpAdapter adapter;
  late ProfileRepository repository;

  void build({bool pointsFail = false}) {
    adapter = FakeHttpAdapter(
      (request) => request.path == '/api/v1/me/points'
          ? (pointsFail
                ? jsonBody(403, {'status': false, 'code': 'Feature.Disabled'})
                : jsonBody(
                    200,
                    ok({
                      'balance': 0,
                      'lifetimePoints': 0,
                      'level': {
                        'number': 1,
                        'name': 'Rookie',
                        'minLifetimePoints': 0,
                      },
                      'nextLevel': null,
                      'pointsToNextLevel': null,
                      'streakWeeks': 4,
                      'bestStreakWeeks': 9,
                      'weekVisits': 0,
                      'weekTarget': 3,
                      'weekDays': <String>[],
                      'weekBonuses': <Object>[],
                      'activeDoubleWindow': null,
                    }),
                  ))
          : jsonBody(200, ok(_profile)),
    );
    final container = apiContainer(adapter);
    repository = RealProfileRepository(
      container.read(gymsApiProvider),
      container.read(pointsApiProvider),
    );
  }

  test('the profile is read with its streak, slots, date and gender', () async {
    build();
    final profile = await repository.myProfile();
    expect(profile.displayName, 'Layla Haddad');
    expect(profile.experience, ExperienceLevel.advanced);
    expect(profile.gender, Gender.female);
    expect(profile.dateOfBirth, '05031995');
    expect(profile.preferredTimes, [
      const TrainingSlot(day: 3, fromHour: 6, toHour: 10),
    ]);
    expect((profile.currentStreakWeeks, profile.bestStreakWeeks), (4, 9));
    expect(profile.showOnLeaderboard, isFalse);
  });

  test('a streak that cannot be read does not hide the profile', () async {
    build(pointsFail: true);
    final profile = await repository.myProfile();
    expect(profile.firstName, 'Layla');
    expect((profile.currentStreakWeeks, profile.bestStreakWeeks), (0, 0));
  });

  test('saving sends the wire formats', () async {
    build();
    await repository.updateProfile(
      const ProfileUpdate(
        firstName: 'Layla',
        lastName: 'Haddad',
        experience: ExperienceLevel.beginner,
        preferredTimes: [TrainingSlot(day: 1, fromHour: 17, toHour: 21)],
        dateOfBirth: '05031995',
        gender: Gender.male,
      ),
    );
    final request = adapter.requests.single;
    expect(request.method, 'PUT');
    expect(request.path, '/api/v1/me/profile');
    final body = _body(request.data);
    expect(body['experienceLevel'], 'Beginner');
    expect(body['dateOfBirth'], '05031995');
    expect(body['gender'], 0);
    expect(body['preferredTimes'], [
      {'day': 'Monday', 'from': '17:00', 'to': '21:00'},
    ]);
    expect(body['bio'], isNull);
  });

  test('only the two switches the server saves are sent', () async {
    build();
    await repository.updatePreferences(
      const Preferences(
        lookingForPartner: false,
        showOnLeaderboard: true,
        pushEnabled: false,
        inAppEnabled: false,
      ),
    );
    final request = adapter.requests.single;
    expect(request.path, '/api/v1/me/preferences');
    final body = _body(request.data);
    expect(body['lookingForPartner'], false);
    expect(body['showOnLeaderboard'], true);
    expect(body['pushEnabled'], isNull);
    expect(body['inAppEnabled'], isNull);
  });
}

Map<String, Object?> _body(Object? data) =>
    (data is String ? jsonDecode(data) : data) as Map<String, Object?>;
