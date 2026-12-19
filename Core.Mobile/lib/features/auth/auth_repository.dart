import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';

/// The auth calls the screens need. The real one will call the API; until it
/// exists the app uses [FakeAuthRepository].
abstract interface class AuthRepository {
  Future<AuthResult> signIn(SignInRequest request);

  /// Asks for a reset email. The API answers success for any account.
  Future<void> requestPasswordReset(String email);
}

/// Stands in for the API. Rules, so every state can be reached by hand:
/// a password of `wrong-password` fails sign-in. Everything else succeeds.
/// Sign-in lands in the active gym.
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
  Future<void> requestPasswordReset(String email) async {
    await Future<void>.delayed(latency);
  }
}
