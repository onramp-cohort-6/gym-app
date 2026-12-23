import 'package:gymhive/features/badges/badges_models.dart';

/// Where the badges feature gets its data. Widgets go through the providers
/// in `badges_providers.dart`.
///
/// Today only `SampleBadgesRepository` exists. The real one calls the API
/// through the generated client (#65) once it lands.
abstract interface class BadgesRepository {
  /// True while the data is sample data. The screen then shows a banner.
  bool get usesSampleData;

  /// `GET /me/badges`.
  Future<MyBadges> getMyBadges();
}
