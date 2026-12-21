import 'package:gymhive/features/report/report_models.dart';

/// Files a report: one per member and item (`Reports` is unique on
/// reporter and case). No endpoint exists in the S0.1 stubs yet.
abstract interface class ReportRepository {
  Future<ReportOutcome> submit({
    required ReportTarget target,
    required String targetId,
    required ReportReason reason,
    String? details,
  });
}

/// Stands in for the API. An item whose id is in [alreadyReported] answers
/// "already reported"; [fail] makes every call fail.
class FakeReportRepository implements ReportRepository {
  FakeReportRepository({
    this.latency = const Duration(milliseconds: 600),
    this.alreadyReported = const {},
    this.fail = false,
  });

  final Duration latency;
  final Set<String> alreadyReported;
  final bool fail;

  /// What the last successful call sent, so tests can check it.
  ({ReportTarget target, String id, ReportReason reason, String? details})?
  last;

  @override
  Future<ReportOutcome> submit({
    required ReportTarget target,
    required String targetId,
    required ReportReason reason,
    String? details,
  }) async {
    await Future<void>.delayed(latency);
    if (fail) return ReportOutcome.failed;
    if (alreadyReported.contains(targetId)) {
      return ReportOutcome.alreadyReported;
    }
    last = (target: target, id: targetId, reason: reason, details: details);
    return ReportOutcome.submitted;
  }
}
