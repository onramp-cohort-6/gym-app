import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/account_api.dart';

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

  static const all = {
    challenges,
    shop,
    services,
    trainTogether,
    chat,
    aiAssistant,
    aiCoach,
    buddyMatching,
    checkIn,
    accounting,
  };
}

/// Which features are on for this member in the active gym. Every feature is
/// on unless [off] names it.
class FeatureSwitches {
  const FeatureSwitches({this.off = const {}});

  final Set<String> off;

  bool isEnabled(String key) => !off.contains(key);
}

/// The features the server says are on, by gym id, so another gym's switches
/// are never used after a gym switch.
final _enabledFeaturesProvider = FutureProvider.autoDispose
    .family<Set<String>?, String?>(
      (ref, gymId) => ref.watch(accountApiProvider).enabledFeatures(),
      retry: (_, _) => null,
    );

/// The switches of the active gym. Until the server has answered, or when it
/// cannot be reached, everything is on: this only decides what the app shows,
/// and the server refuses a feature that is off.
final featureSwitchesProvider = Provider.autoDispose<FeatureSwitches>((ref) {
  final gymId = ref.watch(activeGymIdProvider);
  final enabled = ref.watch(_enabledFeaturesProvider(gymId)).value;
  if (enabled == null) return const FeatureSwitches();
  return FeatureSwitches(off: FeatureKeys.all.difference(enabled));
});
