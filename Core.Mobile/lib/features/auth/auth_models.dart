import 'package:gymhive/app/session_provider.dart';

/// Why an auth call failed. The page maps each value to a message.
enum AuthFailure {
  invalidCredentials,
  emailTaken,
  usernameTaken,
  resetUnavailable,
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
  const AuthException(this.failure);
  final AuthFailure failure;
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

/// What a successful sign-in or registration tells the router.
class AuthResult {
  const AuthResult({required this.membershipStatus, this.gymId});
  final MembershipStatus membershipStatus;

  /// The gym the session is in; null when the member has none.
  final String? gymId;
}
