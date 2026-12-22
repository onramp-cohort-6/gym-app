import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/infrastructure/api/reports_api.dart';

import 'support/api_container.dart';
import 'support/fake_http.dart';

void main() {
  test('a report sends the target and reason', () async {
    final adapter = okAdapter((_, _) => {'id': 'r-1', 'caseId': 'case-1'});

    final created = await apiContainer(adapter)
        .read(reportsApiProvider)
        .submit(
          targetType: ReportTargetType.post,
          targetId: 'p-1',
          reason: ReportReason.spam,
          details: 'Ads',
        );

    final request = adapter.requests.single;
    expect(request.method, 'POST');
    expect(request.path, '/api/v1/reports');
    expect(jsonDecode(request.data as String), {
      'targetType': 'Post',
      'targetId': 'p-1',
      'reason': 'Spam',
      'details': 'Ads',
    });
    expect(created.caseId, 'case-1');
  });

  test('a repeated report is the API conflict', () async {
    final adapter = FakeHttpAdapter(
      (_) => jsonBody(409, {
        'status': false,
        'message': 'Already reported.',
        'code': 'Report.AlreadyReported',
        'errors': null,
        'payload': null,
      }),
    );

    expect(
      apiContainer(adapter)
          .read(reportsApiProvider)
          .submit(
            targetType: ReportTargetType.message,
            targetId: 'm-1',
            reason: ReportReason.harassment,
          ),
      throwsA(
        isA<ApiException>()
            .having((e) => e.status, 'status', 409)
            .having((e) => e.code, 'code', 'Report.AlreadyReported'),
      ),
    );
  });
}
