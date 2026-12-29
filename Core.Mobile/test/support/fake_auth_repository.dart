import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_repository.dart';

/// Stands in for the API in tests only. Rules, so every state can be reached by hand:
/// a password of `wrong-password` fails sign-in, the email `taken@example.com`
/// and the username `taken` fail registration, the code `000000` fails a reset. Everything else succeeds.
/// Sign-in lands in the active gym, registration lands with no gym yet.
class FakeAuthRepository implements AuthRepository {
  const FakeAuthRepository({this.latency = const Duration(milliseconds: 600)});

  final Duration latency;

  @override
  Stream<void> get sessionExpired => const Stream.empty();

  @override
  Stream<void> get gymLost => const Stream.empty();

  @override
  Future<AuthResult> reopenGym() async =>
      const AuthResult(membershipStatus: MembershipStatus.active, gymId: 'g1');

  @override
  Future<AuthResult?> restore() async => null;

  @override
  Future<void> signOut() async {}

  @override
  Future<AuthResult> signIn(SignInRequest request) async {
    await Future<void>.delayed(latency);
    if (request.password == 'wrong-password') {
      throw const AuthException(AuthFailure.invalidCredentials);
    }
    return const AuthResult(
      membershipStatus: MembershipStatus.active,
      gymId: 'g1',
    );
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

  @override
  Future<void> resetPassword(ResetPasswordRequest request) async {
    await Future<void>.delayed(latency);
    if (request.code == '000000') {
      throw const AuthException(AuthFailure.invalidResetCode);
    }
  }
}
