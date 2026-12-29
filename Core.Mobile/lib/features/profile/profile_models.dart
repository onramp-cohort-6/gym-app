/// Training experience, as in the S0.1 stub `ExperienceLevel`.
enum ExperienceLevel { beginner, intermediate, advanced }

/// The API's gender has two values only.
enum Gender { male, female }

/// One preferred training time: a weekday and a gym-local hour range
/// (stub `PreferredTimeSlot`; `day` is 1 = Monday to 7 = Sunday).
class TrainingSlot {
  const TrainingSlot({
    required this.day,
    required this.fromHour,
    required this.toHour,
  });

  final int day;
  final int fromHour;
  final int toHour;

  @override
  bool operator ==(Object other) =>
      other is TrainingSlot &&
      other.day == day &&
      other.fromHour == fromHour &&
      other.toHour == toHour;

  @override
  int get hashCode => Object.hash(day, fromHour, toHour);
}

/// The member's profile in the active gym. Shaped like the stub
/// `MyProfileDto`, plus the two streak numbers the review of #263 asked for.
class MyProfile {
  const MyProfile({
    required this.firstName,
    required this.lastName,
    required this.username,
    required this.levelName,
    required this.currentStreakWeeks,
    required this.bestStreakWeeks,
    required this.lookingForPartner,
    required this.showOnLeaderboard,
    required this.pushEnabled,
    required this.inAppEnabled,
    this.avatarUrl,
    this.bio,
    this.goals,
    this.experience,
    this.preferredTimes = const [],
    this.dateOfBirth,
    this.gender,
  });

  final String firstName;
  final String lastName;
  final String? username;
  final String? avatarUrl;
  final String? bio;
  final String? goals;
  final ExperienceLevel? experience;
  final List<TrainingSlot> preferredTimes;

  /// DDMMYYYY, the format the API uses for dates of birth.
  final String? dateOfBirth;
  final Gender? gender;
  final String levelName;

  /// Consecutive qualifying weeks now and the best run so far. Null when they
  /// cannot be read.
  final int? currentStreakWeeks;
  final int? bestStreakWeeks;
  final bool lookingForPartner;
  final bool showOnLeaderboard;
  final bool pushEnabled;
  final bool inAppEnabled;

  String get displayName => '$firstName $lastName'.trim();

  MyProfile copyWith({
    String? firstName,
    String? lastName,
    String? bio,
    String? goals,
    ExperienceLevel? experience,
    List<TrainingSlot>? preferredTimes,
    String? dateOfBirth,
    Gender? gender,
    bool? lookingForPartner,
    bool? showOnLeaderboard,
    bool? pushEnabled,
    bool? inAppEnabled,
  }) => MyProfile(
    firstName: firstName ?? this.firstName,
    lastName: lastName ?? this.lastName,
    username: username,
    avatarUrl: avatarUrl,
    bio: bio ?? this.bio,
    goals: goals ?? this.goals,
    experience: experience ?? this.experience,
    preferredTimes: preferredTimes ?? this.preferredTimes,
    dateOfBirth: dateOfBirth ?? this.dateOfBirth,
    gender: gender ?? this.gender,
    levelName: levelName,
    currentStreakWeeks: currentStreakWeeks,
    bestStreakWeeks: bestStreakWeeks,
    lookingForPartner: lookingForPartner ?? this.lookingForPartner,
    showOnLeaderboard: showOnLeaderboard ?? this.showOnLeaderboard,
    pushEnabled: pushEnabled ?? this.pushEnabled,
    inAppEnabled: inAppEnabled ?? this.inAppEnabled,
  );
}

/// What the edit form sends (stub `UpdateMyProfileRequest`). A null optional
/// field clears it.
class ProfileUpdate {
  const ProfileUpdate({
    required this.firstName,
    required this.lastName,
    required this.preferredTimes,
    this.bio,
    this.goals,
    this.experience,
    this.dateOfBirth,
    this.gender,
  });

  final String firstName;
  final String lastName;
  final String? bio;
  final String? goals;
  final ExperienceLevel? experience;
  final List<TrainingSlot> preferredTimes;
  final String? dateOfBirth;
  final Gender? gender;
}

/// The four switches (stub `PreferencesDto`).
class Preferences {
  const Preferences({
    required this.lookingForPartner,
    required this.showOnLeaderboard,
    required this.pushEnabled,
    required this.inAppEnabled,
  });

  final bool lookingForPartner;
  final bool showOnLeaderboard;
  final bool pushEnabled;
  final bool inAppEnabled;
}
