import 'dart:convert';

import 'package:dio/dio.dart' show RequestOptions;
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';

import 'support/fake_api.dart';

Map<String, Object?> _request({String status = 'Pending'}) => {
  'id': 'p-1',
  'userId': 'u-2',
  'displayName': 'Jad',
  'avatarUrl': null,
  'message': 'Leg day?',
  'suggestedTime': '23122026 15:00:00',
  'status': status,
  'createdAt': '21122026 08:00:00',
  'expiresAt': '28122026 08:00:00',
  'canRequestFrom': null,
};

(PartnersApi, List<RequestOptions>) _api(
  Object? Function(String path) payload,
) {
  final (container, adapter) = fakeApiContainer(payload);
  return (container.read(partnersApiProvider), adapter.requests);
}

void main() {
  test('search sends the filters and returns a cursor page', () async {
    final (api, requests) = _api(
      (_) => {
        'items': [
          {
            'userId': 'u-2',
            'displayName': 'Jad',
            'avatarUrl': null,
            'goals': 'Strength',
            'experienceLevel': 'Intermediate',
            'preferredTimes': [
              {'day': 'Monday', 'from': '17:00', 'to': '19:00'},
            ],
            'requestState': 'None',
            'canRequestFrom': null,
          },
        ],
        'nextCursor': 'next',
      },
    );

    final page = await api.search(
      goal: 'Strength',
      level: ExperienceLevel.intermediate,
      time: const GymTime(18, 0),
    );

    expect(requests.single.path, '/api/v1/partners/search');
    expect(requests.single.queryParameters, {
      'goal': 'Strength',
      'level': 'Intermediate',
      'time': '18:00',
    });
    final row = page.items.single;
    expect(row.requestState, RequestState.none);
    expect(row.preferredTimes.single.day, DayOfWeek.monday);
    expect(row.preferredTimes.single.fromTime, const GymTime(17, 0));
    expect(row.canRequestFromUtc, isNull);
    expect(page.hasMore, isTrue);
  });

  test('a member without an experience level reads as null', () async {
    final (api, _) = _api(
      (_) => {
        'items': [
          {
            'userId': 'u-3',
            'displayName': 'Rana',
            'avatarUrl': null,
            'goals': null,
            'experienceLevel': null,
            'preferredTimes': <Object?>[],
            'requestState': 'None',
            'canRequestFrom': null,
          },
        ],
        'nextCursor': null,
      },
    );

    final page = await api.search();

    expect(page.items.single.experienceLevel, isNull);
    expect(page.hasMore, isFalse);
  });

  test('a request sends the suggested time as a UTC timestamp, or none for own times', () async {
    final (api, requests) = _api(
      (_) => {
        'id': 'p-1',
        'status': 'Pending',
        'expiresAt': '28122026 08:00:00',
      },
    );

    final created = await api.sendRequest(
      targetUserId: 'u-2',
      suggestedTime: DateTime.utc(2026, 12, 23, 15),
      message: 'Leg day?',
    );
    await api.sendRequest(targetUserId: 'u-2');

    final [first, second] = requests;
    expect(first.method, 'POST');
    expect(first.path, '/api/v1/partner-requests');
    expect(jsonDecode(first.data as String), {
      'targetUserId': 'u-2',
      'suggestedTime': '23122026 15:00:00',
      'message': 'Leg day?',
    });
    expect(jsonDecode(second.data as String), {
      'targetUserId': 'u-2',
      'suggestedTime': null,
      'message': null,
    });
    expect(created.status, PartnerRequestStatus.pending);
    expect(created.expiresAtUtc, DateTime.utc(2026, 12, 28, 8));
  });

  test('requests, accept, decline and cancel', () async {
    final (api, requests) = _api(
      (path) => switch (path) {
        '/api/v1/partner-requests' => {
          'items': [_request(), _request(status: 'Snoozed')],
          'nextCursor': null,
        },
        final p when p.endsWith('/accept') => {
          'partnershipId': 'ps-1',
          'conversationId': 'c-1',
        },
        final p when p.endsWith('/decline') => {
          'id': 'p-1',
          'status': 'Declined',
        },
        _ => {'id': 'p-1', 'status': 'Cancelled'},
      },
    );

    final page = await api.requests(PartnerRequestDirection.incoming);
    final accepted = await api.accept('p-1');
    final declined = await api.decline('p-1');
    final cancelled = await api.cancel('p-1');

    expect(requests.first.queryParameters, {'direction': 'Incoming'});
    expect(page.items.first.suggestedTimeUtc, DateTime.utc(2026, 12, 23, 15));
    expect(page.items.first.createdAtUtc, DateTime.utc(2026, 12, 21, 8));
    expect(page.items.last.status, isA<PartnerRequestStatusUnknown>());
    expect(accepted.conversationId, 'c-1');
    expect(declined.status, PartnerRequestStatus.declined);
    expect(cancelled.status, PartnerRequestStatus.cancelled);
    expect(
      [for (final r in requests.skip(1)) '${r.method} ${r.path}'],
      [
        'POST /api/v1/partner-requests/p-1/accept',
        'POST /api/v1/partner-requests/p-1/decline',
        'POST /api/v1/partner-requests/p-1/cancel',
      ],
    );
  });

  test('partnerships list and end', () async {
    final (api, requests) = _api(
      (path) => path.endsWith('/end')
          ? {'id': 'ps-1', 'status': 'Ended', 'endedAt': '21122026 09:00:00'}
          : {
              'items': [
                {
                  'id': 'ps-1',
                  'partner': {
                    'userId': 'u-2',
                    'displayName': 'Jad',
                    'avatarUrl': null,
                  },
                  'status': 'Active',
                  'startedAt': '01122026 08:00:00',
                  'endedAt': null,
                  'conversationId': 'c-1',
                },
              ],
            },
    );

    final partnerships = await api.partnerships();
    final ended = await api.endPartnership('ps-1');

    expect(requests.first.path, '/api/v1/me/partnerships');
    expect(partnerships.single.partner.displayName, 'Jad');
    expect(partnerships.single.startedAtUtc, DateTime.utc(2026, 12, 1, 8));
    expect(partnerships.single.endedAtUtc, isNull);
    expect(requests.last.path, '/api/v1/partnerships/ps-1/end');
    expect(ended.status, PartnershipStatus.ended);
    expect(ended.endedAtUtc, DateTime.utc(2026, 12, 21, 9));
  });
}
