import 'package:gymhive/features/coach/coach_models.dart';

/// `/coach/plans` of the API contract (M11, P2). The server has no stub for
/// these routes yet, so there is no generated client to call.
abstract interface class CoachRepository {
  /// True while the answers are made up, so the pages say so.
  bool get usesSampleData;

  Future<CoachProfile> profile();

  /// `POST /coach/plans`.
  Future<CoachPlan> createPlan(CoachPlanRequest request);

  /// `GET /coach/plans/{id}`.
  Future<CoachPlan> plan(String id);

  /// `POST /coach/plans/{id}/accept`.
  Future<CoachPlan> accept(String id);

  /// `POST /coach/plans/{id}/decline`.
  Future<CoachPlan> decline(String id);

  /// `POST /coach/plans/{id}/bookings`: one booking request per item. Reuse
  /// [idempotencyKey] when retrying, so a retry never books twice.
  Future<List<CoachBookingResult>> requestBookings(
    String planId,
    List<String> itemIds, {
    required String idempotencyKey,
  });
}
