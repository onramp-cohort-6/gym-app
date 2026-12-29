import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/gym_choice.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

/// The auth calls the screens need. The app uses [RealAuthRepository]; the fake lives in the tests.
abstract interface class AuthRepository {
  Future<AuthResult> signIn(SignInRequest request);

  /// Creates the account and signs in to it.
  Future<AuthResult> signUp(SignUpRequest request);

  /// Asks for a reset code by email. The API answers success for any account.
  Future<void> requestPasswordReset(String email);

  /// Chooses a new password with the emailed code. Signs nobody in.
  Future<void> resetPassword(ResetPasswordRequest request);

  /// Opens the session kept from the last run: null when there is none or the API refused it. Throws
  /// [AuthException]: [AuthFailure.network] when it is worth trying again (no network, a gateway or "too many
  /// requests" answer), another failure when it is not. The stored token is kept in both cases.
  Future<AuthResult?> restore();

  /// Ends the session on this device (and on the server when it can be reached).
  Future<void> signOut();

  /// Fires when the API refuses the session: the member must sign in again.
  Stream<void> get sessionExpired;

  /// Fires when the member lost the gym of the session (removed, or the gym suspended) and the API moved the
  /// session to another workspace: gym data must be dropped and a gym chosen again.
  Stream<void> get gymLost;

  /// Picks the gym the session should be in again (the same rule as sign-in) and moves the session there.
  Future<AuthResult> reopenGym();
}

/// The auth calls against the real API.
class RealAuthRepository implements AuthRepository {
  RealAuthRepository(this._sessions, this._gyms);

  final SessionApi _sessions;
  final GymsApi _gyms;

  @override
  Stream<void> get sessionExpired => _sessions.expired;

  @override
  Stream<void> get gymLost => _sessions.gymLost;

  @override
  Future<AuthResult> reopenGym() => _openGym(_failure);

  @override
  Future<AuthResult> signIn(SignInRequest request) async {
    final SignInOutcome outcome;
    try {
      outcome = await _sessions.signIn(request.identifier, request.password);
    } on ApiException catch (error) {
      throw AuthException(_failure(error));
    }
    switch (outcome) {
      case SignInOutcome.twoFactorRequired:
        throw const AuthException(AuthFailure.twoFactorRequired);
      case SignInOutcome.passwordChangeRequired:
        throw const AuthException(AuthFailure.passwordChangeRequired);
      case SignInOutcome.signedIn:
        try {
          return await _openGym(_failure);
        } on AuthException {
          // No session without knowing the gym: the member signs in again.
          await _sessions.signOut();
          rethrow;
        }
    }
  }

  @override
  Future<AuthResult?> restore() async {
    try {
      if (!await _sessions.restore()) return null;
    } on ApiException catch (error) {
      // The API refused the stored token: it was cleared, so there is no session.
      if (error.status == 401) return null;
      throw AuthException(_restoreFailure(error));
    }
    return _openGym(_restoreFailure);
  }

  @override
  Future<void> signOut() => _sessions.signOut();

  @override
  Future<AuthResult> signUp(SignUpRequest request) async {
    await _call(
      () => _sessions.register(
        email: request.email,
        password: request.password,
        firstName: request.firstName,
        lastName: request.lastName,
        username: request.username,
      ),
    );
    // Registration gives no session: sign in with what was just chosen.
    try {
      return await signIn(
        SignInRequest(identifier: request.email, password: request.password),
      );
    } on AuthException catch (error) {
      if (error.failure == AuthFailure.emailVerificationRequired) rethrow;
      throw const AuthException(AuthFailure.accountCreated);
    }
  }

  @override
  Future<void> requestPasswordReset(String email) =>
      _call(() => _sessions.forgotPassword(email));

  @override
  Future<void> resetPassword(ResetPasswordRequest request) => _call(
    () => _sessions.resetPassword(
      identifier: request.email,
      code: request.code,
      newPassword: request.newPassword,
    ),
  );

  /// The calls made without a session: every refusal has its own meaning.
  Future<void> _call(Future<void> Function() call) async {
    try {
      await call();
    } on ApiException catch (error) {
      final rules = brokenPasswordRules(error.fieldErrors);
      if (rules.isNotEmpty) {
        throw AuthException(AuthFailure.weakPassword, passwordRules: rules);
      }
      throw AuthException(switch (error.code) {
        'Auth.EmailAlreadyExists' => AuthFailure.emailTaken,
        'Username.Taken' => AuthFailure.usernameTaken,
        'Username.Reserved' => AuthFailure.usernameReserved,
        'Auth.SignUpClosed' => AuthFailure.signUpClosed,
        'Auth.InvalidResetCode' => AuthFailure.invalidResetCode,
        // Only the two reset calls can be switched off this way: the server has no email to send.
        'Feature.Disabled' => AuthFailure.resetUnavailable,
        _ when _namesUsername(error) => AuthFailure.usernameInvalid,
        _ => _failure(error),
      });
    }
  }

  bool _namesUsername(ApiException error) => error.fieldErrors.values.any(
    (messages) => messages.any((m) => m.startsWith('Username.Invalid')),
  );

  /// Puts the session in the right gym and says which.
  Future<AuthResult> _openGym(
    AuthFailure Function(ApiException) failureOf,
  ) async {
    try {
      final choice = chooseGym(await _gyms.myGymEntries());
      if (choice.switchTo) await _sessions.switchTo(choice.gymId!);
      return AuthResult(
        membershipStatus: choice.gymId == null
            ? MembershipStatus.none
            : MembershipStatus.active,
        gymId: choice.gymId,
      );
    } on ApiException catch (error) {
      throw AuthException(failureOf(error));
    }
  }

  /// At app start a passing server problem counts as no network: the app tries again.
  AuthFailure _restoreFailure(ApiException error) =>
      const [429, 502, 503, 504].contains(error.status)
      ? AuthFailure.network
      : _failure(error);

  AuthFailure _failure(ApiException error) {
    if (error.kind == ApiFailureKind.network) return AuthFailure.network;
    if (error.status == 401) return AuthFailure.invalidCredentials;
    if (error.status == 429) return AuthFailure.tooManyRequests;
    if (error.code == 'Auth.EmailVerificationRequired') {
      return AuthFailure.emailVerificationRequired;
    }
    return AuthFailure.failed;
  }
}
