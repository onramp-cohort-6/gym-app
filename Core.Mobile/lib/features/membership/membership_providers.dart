import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/membership_api.dart';

/// The member's plan, dues and receipts in the active gym.
final myMembershipProvider = FutureProvider.autoDispose<MyMembershipDto>((ref) {
  ref.watch(activeGymIdProvider);
  return ref.watch(membershipApiProvider).mine();
}, retry: (_, _) => null);
