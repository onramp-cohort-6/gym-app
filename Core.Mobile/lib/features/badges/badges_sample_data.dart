import 'package:gymhive/features/badges/badges_models.dart';
import 'package:gymhive/features/badges/badges_repository.dart';

/// Sample badges shaped like the API, for debug builds only, until the
/// generated API client (#65) lands. The codes are the real eight; the
/// descriptions, dates and progress targets are made up (the real unlock
/// rules belong to the server). The screen shows a "Sample data" banner.
class SampleBadgesRepository implements BadgesRepository {
  SampleBadgesRepository({
    DateTime Function()? clock,
    this.latency = const Duration(milliseconds: 400),
  }) : _clock = clock ?? DateTime.now;

  final DateTime Function() _clock;
  final Duration latency;

  /// code, name, description, earned days ago (null = locked), progress.
  static const _rows = [
    ('FirstStep', 'First Step', 'Your first accepted check-in.', 60, 1, 1),
    ('Regular', 'Regular', 'Qualifying weeks in a row.', 30, 4, 4),
    ('IronHabit', 'Iron Habit', 'A long run of qualifying weeks.', null, 4, 12),
    ('Comeback', 'Comeback', 'Back at the gym after a break.', 20, 1, 1),
    (
      'TrainingBuddy',
      'Training Buddy',
      'Days trained with a partner.',
      15,
      3,
      3,
    ),
    ('Recruiter', 'Recruiter', 'Friends who joined the gym.', null, 0, 1),
    ('Challenger', 'Challenger', 'Took part in a challenge.', 25, 1, 1),
    ('Podium', 'Podium', 'Finished a challenge in the top three.', null, 0, 1),
  ];

  @override
  bool get usesSampleData => true;

  @override
  Future<MyBadges> getMyBadges() async {
    await Future<void>.delayed(latency);
    final now = _clock().toUtc();
    final items = [
      for (final (code, name, description, daysAgo, current, target) in _rows)
        GymBadge(
          code: code,
          name: name,
          description: description,
          iconKey: 'badge-${code.toLowerCase()}',
          isEarned: daysAgo != null,
          awardedAt: daysAgo == null
              ? null
              : now.subtract(Duration(days: daysAgo)),
          progressCurrent: current,
          progressTarget: target,
        ),
    ];
    return MyBadges(
      earnedCount: items.where((badge) => badge.isEarned).length,
      items: items,
    );
  }
}
