import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Where the member stands with the active gym. Joining needs staff approval.
enum MembershipStatus { none, pending, active }

/// What the router needs to know about the member.
class SessionState {
  const SessionState({required this.signedIn, required this.membershipStatus});

  final bool signedIn;
  final MembershipStatus membershipStatus;

  /// True only when staff approved the membership.
  bool get hasGym => membershipStatus == MembershipStatus.active;

  SessionState copyWith({bool? signedIn, MembershipStatus? membershipStatus}) =>
      SessionState(
        signedIn: signedIn ?? this.signedIn,
        membershipStatus: membershipStatus ?? this.membershipStatus,
      );
}

/// Fake session for the router. Always signed in with an active gym.
/// Replace the body of [build] with the real session when auth exists.
/// No auth logic belongs here.
final sessionProvider = NotifierProvider<SessionNotifier, SessionState>(
  SessionNotifier.new,
);

class SessionNotifier extends Notifier<SessionState> {
  @override
  SessionState build() => const SessionState(
    signedIn: true,
    membershipStatus: MembershipStatus.active,
  );

  void set(SessionState session) => state = session;
}
