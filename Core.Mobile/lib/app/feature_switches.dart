import 'package:flutter_riverpod/flutter_riverpod.dart';

/// The gym feature keys of the backend `FeatureRegistry` the app reads.
abstract final class FeatureKeys {
  static const challenges = 'gym.challenges';
  static const shop = 'gym.shop';
  static const services = 'gym.services';
  static const trainTogether = 'gym.trainTogether';
  static const chat = 'gym.chat';
  static const aiAssistant = 'gym.ai.assistant';
  static const aiCoach = 'gym.ai.coach';
  static const buddyMatching = 'gym.ai.buddyMatching';

  /// Check-in and the points and leaderboard that come from it.
  static const checkIn = 'gym.checkIn';

  /// The member's plan, dues and receipts.
  static const accounting = 'gym.accounting';
}

/// Which features are on for this member in the active gym. The real list
/// is `features` in `GET /me/policy`; a key with no switch row is on, so the
/// fake answers yes to everything unless [off] names it.
class FeatureSwitches {
  const FeatureSwitches({this.off = const {}});

  final Set<String> off;

  bool isEnabled(String key) => !off.contains(key);
}

final featureSwitchesProvider = Provider<FeatureSwitches>(
  (ref) => const FeatureSwitches(),
);
