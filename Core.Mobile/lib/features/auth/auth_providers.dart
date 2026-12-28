import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

final authRepositoryProvider = Provider<AuthRepository>(
  (ref) => RealAuthRepository(
    ref.watch(sessionApiProvider),
    ref.watch(gymsApiProvider),
  ),
);

/// Whether forgot password works. It shows "coming soon" and calls nothing until M1.1-M7.
final selfServiceAuthAvailableProvider = Provider<bool>((ref) => false);

/// How long the app waits before it looks for the stored session again after a start without network.
const restoreRetryAfter = Duration(seconds: 15);

/// Keeps the session following the stored one: finds it when the app opens (and again every
/// [restoreRetryAfter] while there is no network, staying signed in meanwhile), and ends it when the API refuses it.
final sessionLifecycleProvider = Provider<void>((ref) {
  final repository = ref.read(authRepositoryProvider);
  final expired = repository.sessionExpired.listen((_) => _signedOut(ref));
  ref.onDispose(expired.cancel);
  final lost = repository.gymLost.listen(
    (_) => unawaited(_reopenGym(ref, repository)),
  );
  ref.onDispose(lost.cancel);
  if (ref.read(sessionProvider).starting) unawaited(_restore(ref, repository));
});

Future<void> _restore(Ref ref, AuthRepository repository) async {
  while (ref.mounted) {
    try {
      final result = await repository.restore();
      if (!ref.mounted) return;
      result == null ? _signedOut(ref) : _signedIn(ref, result);
      return;
    } on Object catch (error) {
      if (!ref.mounted) return;
      // Anything that a retry will not fix (a server error, an unreadable answer) ends here, on Welcome. The stored
      // token is kept, so the next start tries it again.
      if (_failureOf(error) != AuthFailure.network || error is! AuthException) {
        _signedOut(ref);
        return;
      }
      // No network: the member stays signed in and everything reads again when it is back.
      ref
          .read(sessionProvider.notifier)
          .set(
            const SessionState(
              signedIn: true,
              membershipStatus: MembershipStatus.active,
            ),
          );
      await Future<void>.delayed(restoreRetryAfter);
    }
  }
}

/// The member lost the gym of the session and the API moved it elsewhere: drop the old gym's data right away (every
/// gym provider watches the active gym), then choose a gym again like sign-in does. Without network it tries again.
Future<void> _reopenGym(Ref ref, AuthRepository repository) async {
  ref.read(activeGymIdProvider.notifier).set(null);
  while (ref.mounted) {
    try {
      final result = await repository.reopenGym();
      if (!ref.mounted) return;
      _signedIn(ref, result);
      return;
    } on Object {
      if (!ref.mounted) return;
      await Future<void>.delayed(restoreRetryAfter);
    }
  }
}

void _signedIn(Ref ref, AuthResult result) {
  ref.read(activeGymIdProvider.notifier).set(result.gymId);
  ref
      .read(sessionProvider.notifier)
      .set(
        SessionState(signedIn: true, membershipStatus: result.membershipStatus),
      );
}

void _signedOut(Ref ref) {
  ref.read(activeGymIdProvider.notifier).set(null);
  ref.read(sessionProvider.notifier).set(SessionState.signedOut);
}

enum ActionStatus { idle, loading, success, failure }

/// Where a form action stands: not started, running, done or failed.
class ActionState {
  const ActionState(
    this.status, {
    this.failure,
    this.passwordRules = const {},
    this.sentTo,
  });

  const ActionState.idle() : this(ActionStatus.idle);

  final ActionStatus status;
  final AuthFailure? failure;

  /// The password rules a refused sign-up broke.
  final Set<PasswordRule> passwordRules;

  /// The email a reset was sent to (forgot password only).
  final String? sentTo;

  bool get isLoading => status == ActionStatus.loading;
}

AuthFailure _failureOf(Object error) =>
    error is AuthException ? error.failure : AuthFailure.network;

Set<PasswordRule> _rulesOf(Object error) =>
    error is AuthException ? error.passwordRules : const {};

final signInProvider =
    NotifierProvider.autoDispose<SignInNotifier, ActionState>(
      SignInNotifier.new,
    );

class SignInNotifier extends Notifier<ActionState> {
  @override
  ActionState build() => const ActionState.idle();

  Future<void> submit(SignInRequest request) async {
    state = const ActionState(ActionStatus.loading);
    try {
      final result = await ref.read(authRepositoryProvider).signIn(request);
      state = const ActionState(ActionStatus.success);
      ref.read(activeGymIdProvider.notifier).set(result.gymId);
      ref
          .read(sessionProvider.notifier)
          .set(
            SessionState(
              signedIn: true,
              membershipStatus: result.membershipStatus,
            ),
          );
    } on Object catch (error) {
      state = ActionState(ActionStatus.failure, failure: _failureOf(error));
    }
  }
}

final signUpProvider =
    NotifierProvider.autoDispose<SignUpNotifier, ActionState>(
      SignUpNotifier.new,
    );

class SignUpNotifier extends Notifier<ActionState> {
  @override
  ActionState build() => const ActionState.idle();

  Future<void> submit(SignUpRequest request) async {
    state = const ActionState(ActionStatus.loading);
    try {
      final result = await ref.read(authRepositoryProvider).signUp(request);
      if (!ref.mounted) return;
      state = const ActionState(ActionStatus.success);
      _signedIn(ref, result);
    } on Object catch (error) {
      if (!ref.mounted) return;
      state = ActionState(
        ActionStatus.failure,
        failure: _failureOf(error),
        passwordRules: _rulesOf(error),
      );
    }
  }
}

final forgotPasswordProvider =
    NotifierProvider.autoDispose<ForgotPasswordNotifier, ActionState>(
      ForgotPasswordNotifier.new,
    );

class ForgotPasswordNotifier extends Notifier<ActionState> {
  @override
  ActionState build() => const ActionState.idle();

  Future<void> submit(String email) async {
    state = const ActionState(ActionStatus.loading);
    try {
      await ref.read(authRepositoryProvider).requestPasswordReset(email);
      state = ActionState(ActionStatus.success, sentTo: email);
    } on Object catch (error) {
      state = ActionState(ActionStatus.failure, failure: _failureOf(error));
    }
  }

  /// Back to the form, to correct the email.
  void reset() => state = const ActionState.idle();
}
