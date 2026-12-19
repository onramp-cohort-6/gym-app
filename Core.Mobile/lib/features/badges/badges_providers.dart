import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/badges/badges_models.dart';
import 'package:gymhive/features/badges/badges_repository.dart';
import 'package:gymhive/features/badges/badges_sample_data.dart';

/// The badges data source. Sample data in debug builds; null in release
/// builds until the real API client (#65) lands, so the screen shows a
/// coming-soon state there and makes no request.
final badgesRepositoryProvider = Provider<BadgesRepository?>(
  (ref) => kDebugMode ? SampleBadgesRepository() : null,
);

/// `GET /me/badges`. Throws when there is no data source; the page checks
/// [badgesRepositoryProvider] first.
final myBadgesProvider = FutureProvider<MyBadges>((ref) {
  final repository = ref.watch(badgesRepositoryProvider);
  if (repository == null) throw StateError('No badges data source.');
  return repository.getMyBadges();
});
