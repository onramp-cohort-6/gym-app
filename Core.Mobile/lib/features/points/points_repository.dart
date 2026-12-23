import 'package:gymhive/features/points/points_models.dart';

/// Where the points feature gets its data. Widgets go through the providers
/// in `points_providers.dart`.
///
/// Today only `SamplePointsRepository` exists. The real one calls the API
/// through the generated client (#65) once it lands.
abstract interface class PointsRepository {
  /// True while the data is sample data. The screens then show a banner.
  bool get usesSampleData;

  /// `GET /me/points`.
  Future<MyPoints> getMyPoints();

  /// `GET /me/points/transactions`, newest first. Pass the last page's
  /// `nextCursor` to get the next one.
  Future<PointsTransactionsPage> getTransactions({
    String? cursor,
    PointsDirection? direction,
  });
}
