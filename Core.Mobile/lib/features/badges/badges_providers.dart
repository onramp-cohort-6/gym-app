import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/check_in_revision_provider.dart';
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
/// [badgesRepositoryProvider] first. Loads again after a gym switch and after
/// a check-in, which can award a badge.
final myBadgesProvider = FutureProvider<MyBadges>((ref) {
  ref.watch(activeGymIdProvider);
  ref.watch(checkInRevisionProvider);
  final repository = ref.watch(badgesRepositoryProvider);
  if (repository == null) throw StateError('No badges data source.');
  return repository.getMyBadges();
});
