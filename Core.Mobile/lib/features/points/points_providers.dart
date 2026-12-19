import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/points/points_models.dart';
import 'package:gymhive/features/points/points_repository.dart';
import 'package:gymhive/features/points/points_sample_data.dart';

/// The points data source. Sample data in debug builds; null in release
/// builds until the real API client (#65) lands, so the screens show a
/// coming-soon state there and make no request.
final pointsRepositoryProvider = Provider<PointsRepository?>(
  (ref) => kDebugMode ? SamplePointsRepository() : null,
);

/// `GET /me/points`. Throws when there is no data source; the page checks
/// [pointsRepositoryProvider] first.
final myPointsProvider = FutureProvider<MyPoints>((ref) {
  final repository = ref.watch(pointsRepositoryProvider);
  if (repository == null) throw StateError('No points data source.');
  return repository.getMyPoints();
});
