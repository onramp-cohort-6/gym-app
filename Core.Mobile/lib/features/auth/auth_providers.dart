import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_repository.dart';

final authRepositoryProvider = Provider<AuthRepository>(
  (ref) => const FakeAuthRepository(),
);

enum ActionStatus { idle, loading, success, failure }

/// Where a form action stands: not started, running, done or failed.
class ActionState {
  const ActionState(this.status, {this.failure, this.sentTo});

  const ActionState.idle() : this(ActionStatus.idle);

  final ActionStatus status;
  final AuthFailure? failure;

  /// The email a reset was sent to (forgot password only).
  final String? sentTo;

  bool get isLoading => status == ActionStatus.loading;
}

AuthFailure _failureOf(Object error) =>
    error is AuthException ? error.failure : AuthFailure.network;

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
      state = const ActionState(ActionStatus.success);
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
