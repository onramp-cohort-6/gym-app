import 'package:dio/dio.dart' show RequestOptions;
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/points_api.dart';

import 'support/fake_api.dart';

Map<String, Object?> _transaction({
  String reason = 'Rule',
  int? originalPoints,
  num? multiplier,
}) => {
  'id': 't-1',
  'occurredAt': '21122026 05:30:00',
  'points': 20,
  'reason': reason,
  'title': 'Check-in',
  'detail': null,
  'originalPoints': originalPoints,
  'multiplier': multiplier,
};

(PointsApi, List<RequestOptions>) _api(Object? Function(String path) payload) {
  final (container, adapter) = fakeApiContainer(payload);
  return (container.read(pointsApiProvider), adapter.requests);
}

void main() {
  test('the summary carries the current and the best streak', () async {
    final (api, requests) = _api(
      (_) => {
        'balance': 1215,
        'lifetimePoints': 4200,
        'level': {'number': 3, 'name': 'Regular', 'minLifetimePoints': 3000},
        'nextLevel': null,
        'pointsToNextLevel': null,
        'streakWeeks': 4,
        'bestStreakWeeks': 9,
        'weekVisits': 2,
        'weekTarget': 3,
        'weekDays': ['21122026', '23122026'],
        'weekBonuses': [
          {'visits': 4, 'points': 5},
        ],
        'activeDoubleWindow': {
          'name': 'New year',
          'endsAt': '31122026 21:00:00',
          'multiplier': 2,
        },
      },
    );

    final summary = await api.summary();

    expect(requests.single.path, '/api/v1/me/points');
    expect(summary.streakWeeks, 4);
    expect(summary.bestStreakWeeks, 9);
    expect(summary.nextLevel, isNull);
    expect(summary.gymWeekDays, [
      const GymDate(2026, 12, 21),
      const GymDate(2026, 12, 23),
    ]);
    expect(
      summary.activeDoubleWindow!.endsAtUtc,
      DateTime.utc(2026, 12, 31, 21),
    );
  });

  test('transactions carry the capped amount and the multiplier', () async {
    final (api, requests) = _api(
      (_) => {
        'items': [
          _transaction(multiplier: 2),
          _transaction(reason: 'ChallengeBonus', originalPoints: 150),
          _transaction(reason: 'Lottery'),
        ],
        'nextCursor': null,
      },
    );

    final page = await api.transactions(direction: PointDirection.earned);

    expect(requests.single.path, '/api/v1/me/points/transactions');
    expect(requests.single.queryParameters, {'direction': 'Earned'});
    final [doubled, capped, unknown] = page.items;
    expect(doubled.multiplier, 2);
    expect(doubled.originalPoints, isNull);
    expect(capped.originalPoints, 150);
    expect(capped.reason, PointReason.challengeBonus);
    expect(doubled.occurredAtUtc, DateTime.utc(2026, 12, 21, 5, 30));
    expect(unknown.reason, isA<PointReasonUnknown>());
  });

  test('a leaderboard asks for its period', () async {
    final (api, requests) = _api(
      (_) => {
        'periodStart': '01122026',
        'periodEnd': '31122026',
        'entries': [
          {
            'rank': 1,
            'userId': 'u-2',
            'displayName': 'Jad',
            'avatarUrl': null,
            'levelName': 'Regular',
            'points': 900,
          },
          {
            'rank': 1,
            'userId': 'u-3',
            'displayName': 'Lina',
            'avatarUrl': null,
            'levelName': 'Regular',
            'points': 900,
          },
        ],
        'me': {'rank': 14, 'points': 300, 'isHidden': false},
      },
    );

    final monthly = await api.leaderboard(LeaderboardPeriod.month);

    expect(requests.single.path, '/api/v1/leaderboards');
    expect(requests.single.queryParameters, {'period': 'Month'});
    expect([for (final e in monthly.entries) e.rank], [1, 1]);
    expect(monthly.me.rank, 14);
    expect(monthly.periodStartDate, const GymDate(2026, 12, 1));
    expect(monthly.periodEndDate, const GymDate(2026, 12, 31));
  });

  test('the all-time leaderboard has no period', () async {
    final (api, _) = _api(
      (_) => {
        'periodStart': null,
        'periodEnd': null,
        'entries': <Object>[],
        'me': {'rank': null, 'points': 0, 'isHidden': true},
      },
    );

    final allTime = await api.leaderboard(LeaderboardPeriod.all);

    expect(allTime.periodStartDate, isNull);
    expect(allTime.me.isHidden, isTrue);
  });

  test('badges list earned and unearned ones', () async {
    final (api, requests) = _api(
      (_) => {
        'earnedCount': 1,
        'items': [
          {
            'code': 'first',
            'name': 'First visit',
            'description': 'Check in once.',
            'iconKey': 'door',
            'isEarned': true,
            'awardedAt': '01122026 06:00:00',
            'progressCurrent': 1,
            'progressTarget': 1,
          },
          {
            'code': 'streak3',
            'name': 'Three weeks',
            'description': 'Keep a 3-week streak.',
            'iconKey': 'flame',
            'isEarned': false,
            'awardedAt': null,
            'progressCurrent': 2,
            'progressTarget': 3,
          },
        ],
      },
    );

    final badges = await api.badges();

    expect(requests.single.path, '/api/v1/me/badges');
    expect(badges.items.first.awardedAtUtc, DateTime.utc(2026, 12, 1, 6));
    expect(badges.items.last.awardedAtUtc, isNull);
  });
}
