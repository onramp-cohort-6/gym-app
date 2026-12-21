import 'package:gymhive/features/profile/profile_models.dart';

/// `GET /me/profile`, `PUT /me/profile` and `PUT /me/preferences` (S0.1 stubs).
abstract interface class ProfileRepository {
  Future<MyProfile> myProfile();
  Future<void> updateProfile(ProfileUpdate update);
  Future<void> updatePreferences(Preferences preferences);
}

/// Stands in for the API and keeps what was saved in memory. A first name of
/// `Fail` makes saving fail, so the error state can be reached by hand.
class FakeProfileRepository implements ProfileRepository {
  FakeProfileRepository({
    this.latency = const Duration(milliseconds: 600),
    MyProfile? profile,
  }) : _profile =
           profile ??
           const MyProfile(
             firstName: 'Alex',
             lastName: 'Kareem',
             username: 'alex.lifts',
             levelName: 'Level 4',
             currentStreakWeeks: 4,
             bestStreakWeeks: 9,
             lookingForPartner: false,
             showOnLeaderboard: true,
             pushEnabled: true,
             inAppEnabled: true,
             experience: ExperienceLevel.intermediate,
           );

  final Duration latency;
  MyProfile _profile;

  @override
  Future<MyProfile> myProfile() async {
    await Future<void>.delayed(latency);
    return _profile;
  }

  @override
  Future<void> updateProfile(ProfileUpdate update) async {
    await Future<void>.delayed(latency);
    if (update.firstName == 'Fail') throw StateError('offline');
    _profile = MyProfile(
      firstName: update.firstName,
      lastName: update.lastName,
      username: _profile.username,
      avatarUrl: _profile.avatarUrl,
      bio: update.bio,
      goals: update.goals,
      experience: update.experience,
      preferredTimes: update.preferredTimes,
      dateOfBirth: update.dateOfBirth,
      gender: update.gender,
      levelName: _profile.levelName,
      currentStreakWeeks: _profile.currentStreakWeeks,
      bestStreakWeeks: _profile.bestStreakWeeks,
      lookingForPartner: _profile.lookingForPartner,
      showOnLeaderboard: _profile.showOnLeaderboard,
      pushEnabled: _profile.pushEnabled,
      inAppEnabled: _profile.inAppEnabled,
    );
  }

  @override
  Future<void> updatePreferences(Preferences preferences) async {
    await Future<void>.delayed(latency);
    _profile = _profile.copyWith(
      lookingForPartner: preferences.lookingForPartner,
      showOnLeaderboard: preferences.showOnLeaderboard,
      pushEnabled: preferences.pushEnabled,
      inAppEnabled: preferences.inAppEnabled,
    );
  }
}
