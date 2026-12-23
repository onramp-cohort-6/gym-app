import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// Another member's profile in the active gym.
final memberProfileProvider = FutureProvider.autoDispose
    .family<MemberProfileDto, String>(
      (ref, userId) {
        ref.watch(activeGymIdProvider);
        return ref.read(gymsApiProvider).memberProfile(userId);
      },
      // The page has its own "Try again".
      retry: (_, _) => null,
    );
