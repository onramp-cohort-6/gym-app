import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/report/report_models.dart';
import 'package:gymhive/features/report/report_repository.dart';

/// Whether reporting has a data source. There is no real one yet (#516), so a
/// release build shows coming soon and sends nothing; debug builds and tests
/// use the fake.
final reportAvailableProvider = Provider<bool>((ref) => kDebugMode);

final reportRepositoryProvider = Provider<ReportRepository>((ref) {
  if (!ref.watch(reportAvailableProvider)) {
    throw StateError('No report data source.');
  }
  return FakeReportRepository();
});

final reportProvider =
    NotifierProvider.autoDispose<ReportNotifier, ReportState>(
      ReportNotifier.new,
    );

class ReportState {
  const ReportState({this.reason, this.isSending = false, this.outcome});

  final ReportReason? reason;
  final bool isSending;

  /// Null until a submit has finished.
  final ReportOutcome? outcome;

  ReportState copyWith({
    ReportReason? reason,
    bool? isSending,
    ReportOutcome? outcome,
  }) => ReportState(
    reason: reason ?? this.reason,
    isSending: isSending ?? this.isSending,
    outcome: outcome,
  );
}

class ReportNotifier extends Notifier<ReportState> {
  @override
  ReportState build() => const ReportState();

  void select(ReportReason reason) =>
      state = state.copyWith(reason: reason, outcome: state.outcome);

  Future<void> submit({
    required ReportTarget target,
    required String targetId,
    String? details,
  }) async {
    final reason = state.reason;
    if (reason == null || state.isSending) return;
    state = state.copyWith(isSending: true);
    ReportOutcome outcome;
    try {
      final text = details?.trim();
      outcome = await ref
          .read(reportRepositoryProvider)
          .submit(
            target: target,
            targetId: targetId,
            reason: reason,
            details: (text == null || text.isEmpty) ? null : text,
          );
    } on Object {
      outcome = ReportOutcome.failed;
    }
    state = ReportState(reason: reason, outcome: outcome);
  }
}
