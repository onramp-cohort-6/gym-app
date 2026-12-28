import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/invite/invite_models.dart';
import 'package:gymhive/features/invite/invite_repository.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

final inviteRepositoryProvider = Provider<InviteRepository>(
  (ref) => RealInviteRepository(ref.watch(gymsApiProvider)),
);

/// The member's invite code in the active gym (it differs per gym, so a gym
/// switch reads it again).
final myInviteCodeProvider = FutureProvider.autoDispose<InviteCode?>((ref) {
  ref.watch(activeGymIdProvider);
  return ref.watch(inviteRepositoryProvider).myCode();
});
