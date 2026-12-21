import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';
import 'package:gymhive/infrastructure/api/generated/gym/gym_api.dart';

export 'package:gymhive/infrastructure/api/core/api_result.dart'
    show ApiException, ApiFailureKind;
export 'package:gymhive/infrastructure/api/generated/gym/exports.dart'
    show
        ReportCreatedDto,
        ReportReason,
        ReportReasonKnown,
        ReportReasonUnknown,
        ReportReasonValue,
        ReportTargetType,
        ReportTargetTypeKnown,
        ReportTargetTypeUnknown,
        ReportTargetTypeValue;

/// Member reports (M9, `POST /reports`). Throws [ApiException] on failure. The moderation queue
/// (`/report-cases`) is the dashboard's.
///
/// Serves `ReportRepository.submit` (#113). A second report on the same item is a 409
/// `Report.AlreadyReported`; another gym's item, or a chat the member is not in, is a 404
/// `Report.TargetNotFound`.
class ReportsApi {
  ReportsApi(this._client);

  final M9ReportsAndModerationClient _client;

  /// Files a report. Reels and stories are `Post` targets.
  Future<ReportCreatedDto> submit({
    required ReportTargetType targetType,
    required String targetId,
    required ReportReason reason,
    String? details,
  }) => guard(
    () async => requirePayload(
      (await _client.reportsCreate(
        body: CreateReportRequest(
          targetType: targetType,
          targetId: targetId,
          reason: reason,
          details: details,
        ),
      )).payload,
    ),
  );
}

final reportsApiProvider = Provider<ReportsApi>(
  (ref) => ReportsApi(ref.watch(gymApiProvider).m9ReportsAndModeration),
);
