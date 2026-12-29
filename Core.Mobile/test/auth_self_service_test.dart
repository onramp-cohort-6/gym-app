import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_repository.dart';
import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart';

import 'support/fake_http.dart';
import 'support/session_support.dart';

class _Gyms implements GymsApi {
  _Gyms({this.error});

  final ApiException? error;

  @override
  Future<List<MyGymEntry>> myGymEntries() async {
    if (error != null) throw error!;
    return const [];
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => throw UnimplementedError();
}

/// Sign-up and forgot password against the API, over a fake network (#498).
void main() {
  const signUp = SignUpRequest(
    firstName: 'Alex',
    lastName: 'Kareem',
    email: 'alex@example.com',
    username: 'alex',
    password: 'A-long-enough-pass1',
  );
  const reset = ResetPasswordRequest(
    email: 'alex@example.com',
    code: '123456',
    newPassword: 'A-long-enough-pass1',
  );

  late FakeHttpAdapter adapter;
  late MemoryRefreshStore store;

  RealAuthRepository build(
    ResponseBody Function(RequestOptions) respond, {
    ApiException? gymsError,
  }) {
    adapter = FakeHttpAdapter(respond);
    store = MemoryRefreshStore();
    final api = AuthApi(
      createApiDio(
        baseUrl: 'http://api.test',
        tokens: InMemoryTokenProvider(),
        language: () => 'en',
        adapter: adapter,
        headers: const {'X-Client': 'native'},
      ),
    );
    final tokens = SessionTokens(
      store: store,
      refresh: api.refresh,
      switchWorkspace: api.switchWorkspace,
    );
    addTearDown(tokens.dispose);
    return RealAuthRepository(SessionApi(api, tokens), _Gyms(error: gymsError));
  }

  Map<String, Object?> refusal(
    String? code, [
    Map<String, List<String>>? errors,
  ]) => {'status': false, 'code': code, 'errors': errors};

  Future<AuthException> failureOf(Future<Object?> call) async {
    try {
      await call;
    } on AuthException catch (error) {
      return error;
    }
    fail('No AuthException');
  }

  ResponseBody happy(RequestOptions request) => switch (request.path) {
    '/api/v1/Auth/register' => jsonBody(200, ok('user-1')),
    '/api/v1/Auth/login' => jsonBody(
      200,
      ok({'accessToken': 'access-1', 'refreshToken': 'refresh-1'}),
    ),
    _ => jsonBody(200, ok(null)),
  };

  test('sign-up registers, signs in and has no gym yet', () async {
    final repository = build(happy);
    final result = await repository.signUp(signUp);

    expect(result.gymId, isNull);
    expect(adapter.requests.map((r) => r.path), [
      '/api/v1/Auth/register',
      '/api/v1/Auth/login',
    ]);
    expect(adapter.requests.first.data, {
      'email': 'alex@example.com',
      'password': 'A-long-enough-pass1',
      'firstName': 'Alex',
      'lastName': 'Kareem',
      'username': 'alex',
    });
    expect(adapter.requests.first.headers['X-Client'], 'native');
    expect(store.value, 'refresh-1');
  });

  test('each refusal of sign-up has its own failure', () async {
    for (final (status, code, failure) in [
      (409, 'Auth.EmailAlreadyExists', AuthFailure.emailTaken),
      (409, 'Username.Taken', AuthFailure.usernameTaken),
      (422, 'Username.Reserved', AuthFailure.usernameReserved),
      (403, 'Auth.SignUpClosed', AuthFailure.signUpClosed),
      (429, null, AuthFailure.tooManyRequests),
      (500, null, AuthFailure.failed),
    ]) {
      final repository = build((_) => jsonBody(status, refusal(code)));
      expect((await failureOf(repository.signUp(signUp))).failure, failure);
      expect(adapter.requests, hasLength(1), reason: 'no sign-in after $code');
    }
  });

  test('a refused username or password names what is wrong', () async {
    var repository = build(
      (_) => jsonBody(
        422,
        refusal('Validation.Failed', {
          'Username': ['Username.Invalid: nope'],
        }),
      ),
    );
    expect(
      (await failureOf(repository.signUp(signUp))).failure,
      AuthFailure.usernameInvalid,
    );

    repository = build(
      (_) => jsonBody(
        422,
        refusal('Validation.Failed', {
          'Password': ['Password.NoDigit: x', 'Password.NoSpecial: y'],
        }),
      ),
    );
    final error = await failureOf(repository.signUp(signUp));
    expect(error.failure, AuthFailure.weakPassword);
    expect(error.passwordRules, {PasswordRule.digit, PasswordRule.special});
  });

  test(
    'an account that cannot be opened afterwards is still reported',
    () async {
      var repository = build(
        (r) => r.path == '/api/v1/Auth/login'
            ? jsonBody(500, refusal(null))
            : happy(r),
      );
      expect(
        (await failureOf(repository.signUp(signUp))).failure,
        AuthFailure.accountCreated,
      );

      repository = build(
        happy,
        gymsError: const ApiException(
          kind: ApiFailureKind.response,
          status: 403,
          code: 'Auth.EmailVerificationRequired',
        ),
      );
      expect(
        (await failureOf(repository.signUp(signUp))).failure,
        AuthFailure.emailVerificationRequired,
      );
      expect(store.value, isNull);
    },
  );

  test('forgot and reset send the email, the code and the password', () async {
    final repository = build(happy);
    await repository.requestPasswordReset('alex@example.com');
    await repository.resetPassword(reset);

    expect(adapter.requests.map((r) => r.path), [
      '/api/v1/Auth/forgot-password',
      '/api/v1/Auth/reset-password',
    ]);
    expect(adapter.requests.first.data, {'identifier': 'alex@example.com'});
    expect(adapter.requests.last.data, {
      'identifier': 'alex@example.com',
      'code': '123456',
      'newPassword': 'A-long-enough-pass1',
    });
  });

  test('email switched off and a bad code have their own failure', () async {
    var repository = build((_) => jsonBody(403, refusal('Feature.Disabled')));
    expect(
      (await failureOf(repository.requestPasswordReset('a@b.co'))).failure,
      AuthFailure.resetUnavailable,
    );

    repository = build((_) => jsonBody(401, refusal('Auth.InvalidResetCode')));
    expect(
      (await failureOf(repository.resetPassword(reset))).failure,
      AuthFailure.invalidResetCode,
    );
  });
}
