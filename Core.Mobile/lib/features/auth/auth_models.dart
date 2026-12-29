import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/app/session_provider.dart';

/// Why an auth call failed. The page maps each value to a message.
enum AuthFailure {
  invalidCredentials,
  emailTaken,
  usernameTaken,
  usernameReserved,
  usernameInvalid,

  /// The new password breaks the server's policy; [AuthException.passwordRules] says how.
  weakPassword,
  signUpClosed,

  /// The account was made but the app could not sign in to it.
  accountCreated,

  /// The server wants the email confirmed before the account can be used; the app has no screen for that.
  emailVerificationRequired,
  invalidResetCode,
  resetUnavailable,
  tooManyRequests,
  network,

  /// The account has two-factor sign-in, which the app cannot finish yet.
  twoFactorRequired,

  /// The account must change its password (or its first credentials) before it can be used.
  passwordChangeRequired,

  /// Any other refusal or server error.
  failed,
}

/// Thrown by an [AuthRepository]; never leaves the auth feature.
class AuthException implements Exception {
  const AuthException(this.failure, {this.passwordRules = const {}});
  final AuthFailure failure;
  final Set<PasswordRule> passwordRules;
}

/// Body of the sign-in call. [identifier] is an email or a username.
class SignInRequest {
  const SignInRequest({required this.identifier, required this.password});
  final String identifier;
  final String password;
}

/// Body of the registration call. Date of birth and gender are not part of
/// sign-up (the register endpoint does not take them); they are optional in
/// Edit profile.
class SignUpRequest {
  const SignUpRequest({
    required this.firstName,
    required this.lastName,
    required this.email,
    required this.username,
    required this.password,
  });

  final String firstName;
  final String lastName;
  final String email;
  final String username;
  final String password;
}

/// Body of the reset call: the code from the email and the password to set.
class ResetPasswordRequest {
  const ResetPasswordRequest({
    required this.email,
    required this.code,
    required this.newPassword,
  });

  final String email;
  final String code;
  final String newPassword;
}

/// What a successful sign-in or registration tells the router.
class AuthResult {
  const AuthResult({required this.membershipStatus, this.gymId});
  final MembershipStatus membershipStatus;

  /// The gym the session is in; null when the member has none.
  final String? gymId;
}
