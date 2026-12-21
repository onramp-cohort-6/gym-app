import 'package:gymhive/app/session_provider.dart';

/// Why an auth call failed. The page maps each value to a message.
enum AuthFailure {
  invalidCredentials,
  emailTaken,
  usernameTaken,
  resetUnavailable,
  network,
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
  const AuthResult({required this.membershipStatus});
  final MembershipStatus membershipStatus;
}
