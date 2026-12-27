import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart' as api;
import 'package:gymhive/infrastructure/api/points_api.dart';

/// `GET /me/profile`, `PUT /me/profile` and `PUT /me/preferences`. The app uses [RealProfileRepository]; the fake
/// lives in the tests.
abstract interface class ProfileRepository {
  Future<MyProfile> myProfile();
  Future<void> updateProfile(ProfileUpdate update);
  Future<void> updatePreferences(Preferences preferences);
}

/// The profile over the API. The streak comes from the points summary; when that cannot be read (the points feature
/// is off, or no network for it) the streak shows 0 and the profile still opens.
///
/// Only the two switches the server saves are sent. `pushEnabled` and `inAppEnabled` are accepted by the API but not
/// stored (M10.0-B), so they are never sent and the page shows them as coming soon.
class RealProfileRepository implements ProfileRepository {
  RealProfileRepository(this._gyms, this._points);

  final api.GymsApi _gyms;
  final PointsApi _points;

  static const List<api.DayOfWeek> _days = [
    api.DayOfWeek.monday,
    api.DayOfWeek.tuesday,
    api.DayOfWeek.wednesday,
    api.DayOfWeek.thursday,
    api.DayOfWeek.friday,
    api.DayOfWeek.saturday,
    api.DayOfWeek.sunday,
  ];

  /// The starter's `Gender` enum is sent as a number: Male 0, Female 1.
  static const _male = 0;
  static const _female = 1;

  @override
  Future<MyProfile> myProfile() async {
    final dto = await _gyms.profile();
    var current = 0;
    var best = 0;
    try {
      final summary = await _points.summary();
      current = summary.streakWeeks;
      best = summary.bestStreakWeeks;
    } on api.ApiException {
      // The streak is a bonus on this page, not a reason to hide the profile.
    }
    return MyProfile(
      firstName: dto.firstName,
      lastName: dto.lastName,
      username: dto.username,
      avatarUrl: dto.avatarUrl,
      bio: dto.bio,
      goals: dto.goals,
      experience: _experience(dto.experienceLevel),
      preferredTimes: [for (final s in dto.preferredTimes) _slot(s)],
      dateOfBirth: _dateOfBirth(dto.dateOfBirth),
      gender: switch (dto.gender?.value) {
        _male => Gender.male,
        _female => Gender.female,
        _ => null,
      },
      levelName: dto.levelName,
      currentStreakWeeks: current,
      bestStreakWeeks: best,
      lookingForPartner: dto.lookingForPartner,
      showOnLeaderboard: dto.showOnLeaderboard,
      pushEnabled: dto.pushEnabled,
      inAppEnabled: dto.inAppEnabled,
    );
  }

  @override
  Future<void> updateProfile(ProfileUpdate update) async {
    await _gyms.updateProfile(
      firstName: update.firstName,
      lastName: update.lastName,
      bio: update.bio,
      goals: update.goals,
      experienceLevel: switch (update.experience) {
        ExperienceLevel.beginner => api.ExperienceLevel.beginner,
        ExperienceLevel.intermediate => api.ExperienceLevel.intermediate,
        ExperienceLevel.advanced => api.ExperienceLevel.advanced,
        null => null,
      },
      preferredTimes: [
        for (final slot in update.preferredTimes)
          api.PreferredTimeSlot(
            day: _days[slot.day - 1],
            from: api.GymTime(slot.fromHour, 0).toWire(),
            to: api.GymTime(slot.toHour, 0).toWire(),
          ),
      ],
      dateOfBirth: update.dateOfBirth == null
          ? null
          : api.GymDate.parse(update.dateOfBirth!),
      gender: switch (update.gender) {
        Gender.male => const api.Gender(_male),
        Gender.female => const api.Gender(_female),
        null => null,
      },
    );
  }

  @override
  Future<void> updatePreferences(Preferences preferences) async {
    await _gyms.updatePreferences(
      lookingForPartner: preferences.lookingForPartner,
      showOnLeaderboard: preferences.showOnLeaderboard,
    );
  }

  ExperienceLevel? _experience(api.ExperienceLevel? level) => switch (level) {
    api.ExperienceLevelKnown(:final value) => switch (value) {
      api.ExperienceLevelValue.beginner => ExperienceLevel.beginner,
      api.ExperienceLevelValue.intermediate => ExperienceLevel.intermediate,
      api.ExperienceLevelValue.advanced => ExperienceLevel.advanced,
    },
    _ => null,
  };

  TrainingSlot _slot(api.PreferredTimeSlot slot) {
    final day = _days.indexOf(slot.day);
    return TrainingSlot(
      day: day < 0 ? 1 : day + 1,
      fromHour: api.GymTime.parse(slot.from).hour,
      toHour: api.GymTime.parse(slot.to).hour,
    );
  }

  /// `ddMMyyyy`. The website's `yyyy-MM-dd` is read too (the API keeps whichever shape an unchanged date had).
  String? _dateOfBirth(String? value) {
    if (value == null) return null;
    final iso = RegExp(r'^(\d{4})-(\d{2})-(\d{2})$').firstMatch(value);
    return iso == null ? value : '${iso[3]}${iso[2]}${iso[1]}';
  }
}
