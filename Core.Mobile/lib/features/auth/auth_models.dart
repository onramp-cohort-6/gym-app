import 'package:gymhive/app/session_provider.dart';

/// The starter's gender enum: only Male and Female (the mock also showed
/// "Prefer not to say"; the ER and the API do not have it).
enum Gender { male, female }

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

/// Body of the registration call. [dateOfBirth] is `ddMMyyyy` like the API.
class SignUpRequest {
  const SignUpRequest({
    required this.firstName,
    required this.lastName,
    required this.email,
    required this.username,
    required this.password,
    required this.dateOfBirth,
    required this.gender,
  });

  final String firstName;
  final String lastName;
  final String email;
  final String username;
  final String password;
  final String dateOfBirth;
  final Gender gender;
}

/// What a successful sign-in or registration tells the router.
class AuthResult {
  const AuthResult({required this.membershipStatus});
  final MembershipStatus membershipStatus;
}
