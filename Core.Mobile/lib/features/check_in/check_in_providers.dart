import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/check_in/check_in_repository.dart';
import 'package:gymhive/features/check_in/check_in_sample_data.dart';

/// The check-in data source. Sample data in debug builds; null in release
/// builds until the real API client (#65) lands, so the tab shows a
/// coming-soon state there and makes no request.
final checkInRepositoryProvider = Provider<CheckInRepository?>(
  (ref) => kDebugMode ? SampleCheckInRepository() : null,
);
