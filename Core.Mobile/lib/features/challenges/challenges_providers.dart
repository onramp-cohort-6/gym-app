import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/challenges_api.dart';

/// The active gym's challenges with one status.
final challengesProvider = FutureProvider.autoDispose
    .family<List<ChallengeListItemDto>, ChallengeStatus>((ref, status) {
      ref.watch(activeGymIdProvider);
      return ref.watch(challengesApiProvider).list(status);
    }, retry: (_, _) => null);
