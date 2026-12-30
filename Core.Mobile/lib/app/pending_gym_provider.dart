import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/session_provider.dart';

/// The gym whose approval the member is waiting for.
class PendingGym {
  const PendingGym({
    required this.gymId,
    this.name,
    this.logoUrl,
    this.isRejected = false,
  });

  /// The gym id `POST /gyms/join` answered.
  final String gymId;

  /// The join answer has no name, so this is null until the waiting screen reads it from the member's join requests.
  final String? name;
  final String? logoUrl;

  /// Staff declined the request.
  final bool isRejected;
}

final pendingGymProvider = NotifierProvider<PendingGymNotifier, PendingGym?>(
  PendingGymNotifier.new,
);

class PendingGymNotifier extends Notifier<PendingGym?> {
  @override
  PendingGym? build() => null;

  void set(PendingGym? gym) => state = gym;

  /// The member cancelled their request to [gymId]. If it was the one the
  /// waiting screen shows, it is forgotten and a member who has no gym goes
  /// back to joining one.
  void withdraw(String gymId, SessionNotifier session) {
    if (state?.gymId != gymId) return;
    state = null;
    if (session.current.membershipStatus == MembershipStatus.pending) {
      session.set(
        session.current.copyWith(membershipStatus: MembershipStatus.none),
      );
    }
  }
}
