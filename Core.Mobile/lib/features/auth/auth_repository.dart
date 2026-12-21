import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';

/// The auth calls the screens need. The real one will call the API; until it
/// exists the app uses [FakeAuthRepository].
abstract interface class AuthRepository {
  Future<AuthResult> signIn(SignInRequest request);
  Future<AuthResult> signUp(SignUpRequest request);

  /// Asks for a reset email. The API answers success for any account.
  Future<void> requestPasswordReset(String email);
}

/// Stands in for the API. Rules, so every state can be reached by hand:
/// a password of `wrong-password` fails sign-in, the email `taken@example.com`
/// and the username `taken` fail registration. Everything else succeeds.
/// Sign-in lands in the active gym, registration lands with no gym yet.
class FakeAuthRepository implements AuthRepository {
  const FakeAuthRepository({this.latency = const Duration(milliseconds: 600)});

  final Duration latency;

  @override
  Future<AuthResult> signIn(SignInRequest request) async {
    await Future<void>.delayed(latency);
    if (request.password == 'wrong-password') {
      throw const AuthException(AuthFailure.invalidCredentials);
    }
    return const AuthResult(membershipStatus: MembershipStatus.active);
  }

  @override
  Future<AuthResult> signUp(SignUpRequest request) async {
    await Future<void>.delayed(latency);
    if (request.email.toLowerCase() == 'taken@example.com') {
      throw const AuthException(AuthFailure.emailTaken);
    }
    if (request.username.toLowerCase() == 'taken') {
      throw const AuthException(AuthFailure.usernameTaken);
    }
    return const AuthResult(membershipStatus: MembershipStatus.none);
  }

  @override
  Future<void> requestPasswordReset(String email) async {
    await Future<void>.delayed(latency);
  }
}
