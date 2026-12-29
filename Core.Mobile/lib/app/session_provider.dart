import 'package:flutter/foundation.dart' show visibleForTesting;
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Where the member stands with the active gym. Joining needs staff approval.
enum MembershipStatus { none, pending, active }

/// What the router needs to know about the member.
class SessionState {
  const SessionState({
    required this.signedIn,
    required this.membershipStatus,
    this.starting = false,
  });

  /// The app just opened and is looking for the session of the last run.
  static const opening = SessionState(
    signedIn: false,
    membershipStatus: MembershipStatus.none,
    starting: true,
  );

  final bool signedIn;
  final MembershipStatus membershipStatus;

  /// True until the stored session is found or ruled out; the app shows a loading state meanwhile.
  final bool starting;

  /// True only when staff approved the membership.
  bool get hasGym => membershipStatus == MembershipStatus.active;

  SessionState copyWith({bool? signedIn, MembershipStatus? membershipStatus}) =>
      SessionState(
        signedIn: signedIn ?? this.signedIn,
        membershipStatus: membershipStatus ?? this.membershipStatus,
      );

  /// Signed out, with nothing left of a session.
  static const signedOut = SessionState(
    signedIn: false,
    membershipStatus: MembershipStatus.none,
  );
}

/// The session the router follows. The app starts it as [SessionState.opening]; sign-in, restore and sign-out set it
/// (`features/auth/auth_providers.dart`). No auth logic belongs here.
final sessionProvider = NotifierProvider<SessionNotifier, SessionState>(
  SessionNotifier.new,
);

class SessionNotifier extends Notifier<SessionState> {
  /// What the session starts as. Tests (`test/flutter_test_config.dart`) start signed in with an active gym so a
  /// screen can be opened directly; the app never changes it.
  @visibleForTesting
  static SessionState initial = SessionState.opening;

  @override
  SessionState build() => initial;

  SessionState get current => state;

  void set(SessionState session) => state = session;
}
