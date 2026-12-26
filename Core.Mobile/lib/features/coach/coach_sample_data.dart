import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/features/coach/coach_repository.dart';

/// Stands in for the API. The service ids match the sample services, so
/// "View service" opens a page.
class SampleCoachRepository implements CoachRepository {
  SampleCoachRepository({
    this.latency = const Duration(milliseconds: 900),
    this.failWith,
    DateTime? now,
  }) : _now = now ?? DateTime.now();

  final Duration latency;

  /// Every call to [createPlan] fails with this, when set.
  final CoachFailure? failWith;
  final DateTime _now;
  final _plans = <String, CoachPlan>{};
  final _byKey = <String, List<CoachBookingResult>>{};

  @override
  bool get usesSampleData => true;

  @override
  Future<CoachProfile> profile() async => (
    experience: CoachExperience.intermediate,
    preferredTimes: <CoachTimeSlot>[
      (day: DateTime.monday, from: '18:00', to: '20:00'),
      (day: DateTime.wednesday, from: '18:00', to: '20:00'),
      (day: DateTime.friday, from: '18:00', to: '20:00'),
    ],
  );

  @override
  Future<CoachPlan> createPlan(CoachPlanRequest request) async {
    await _wait();
    final failure = failWith;
    if (failure != null) throw CoachException(failure);
    final plan = CoachPlan(
      id: 'cp${_plans.length + 1}',
      status: CoachPlanStatus.draft,
      currency: 'USD',
      goal: request.goal.value,
      summary:
          'One coaching session, one conditioning class, one recovery class '
          'and one open-gym lift, around your evening times.',
      disclaimer:
          'This plan is a planning tool, not medical advice or a replacement '
          'for a qualified trainer. Check with a doctor before you start if '
          'you have a health condition or an injury.',
      items: [
        CoachPlanItem(
          id: 'i1',
          title: 'Strength Coaching Session',
          note: 'Sets clean squat and deadlift technique for your goal.',
          serviceId: 's2',
          sessionId: 's2-1',
          startsAt: _next(DateTime.monday, 18),
          coachName: 'Marcus Vance',
          price: 55,
          requiresApproval: true,
        ),
        CoachPlanItem(
          id: 'i2',
          title: 'HIIT Turf Conditioning',
          note: 'Builds work capacity between your heavy days.',
          serviceId: 's1',
          sessionId: 's1-1',
          startsAt: _next(DateTime.wednesday, 18),
          coachName: 'Nadia Khoury',
          price: 18,
          requiresApproval: true,
        ),
        const CoachPlanItem(
          id: 'i3',
          title: 'Open gym: compound strength',
          note: 'Practise your pushing and pulling lifts on Friday evening.',
        ),
        CoachPlanItem(
          id: 'i4',
          title: 'Mobility and Yoga Flow',
          note: 'Supports hip and shoulder mobility between strength days.',
          serviceId: 's3',
          sessionId: 's3-1',
          startsAt: _next(DateTime.saturday, 10),
          coachName: 'Sara Haddad',
        ),
      ],
    );
    return _plans[plan.id] = plan;
  }

  @override
  Future<CoachPlan> plan(String id) async =>
      _plans[id] ?? (throw const CoachException(CoachFailure.planNotFound));

  @override
  Future<CoachPlan> accept(String id) => _decide(id, CoachPlanStatus.accepted);

  @override
  Future<CoachPlan> decline(String id) => _decide(id, CoachPlanStatus.declined);

  @override
  Future<List<CoachBookingResult>> requestBookings(
    String planId,
    List<String> itemIds, {
    required String idempotencyKey,
  }) async {
    await _wait();
    final current = await plan(planId);
    if (current.status != CoachPlanStatus.accepted) {
      throw const CoachException(CoachFailure.planNotAccepted);
    }
    return _byKey[idempotencyKey] ??= [
      for (final item in current.items)
        if (item.isBookable && itemIds.contains(item.id))
          CoachBookingResult(
            itemId: item.id,
            bookingId: 'b-${item.sessionId}',
            status: item.requiresApproval
                ? CoachBookingStatus.requested
                : CoachBookingStatus.approved,
          ),
    ];
  }

  Future<CoachPlan> _decide(String id, CoachPlanStatus status) async {
    final current = await plan(id);
    if (current.status != CoachPlanStatus.draft) {
      throw const CoachException(CoachFailure.planNotDraft);
    }
    return _plans[id] = current.withStatus(status);
  }

  /// No timer without a latency: tests call the repository directly.
  Future<void> _wait() async {
    if (latency > Duration.zero) await Future<void>.delayed(latency);
  }

  /// The next [weekday] after today, at [hour].
  DateTime _next(int weekday, int hour) {
    final ahead = (weekday - _now.weekday + 6) % 7 + 1;
    return DateTime(_now.year, _now.month, _now.day + ahead, hour);
  }
}
