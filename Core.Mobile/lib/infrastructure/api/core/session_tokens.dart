import 'dart:async';
import 'dart:convert';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_result.dart';

/// What a native sign-in, refresh or gym switch answers (`X-Client: native`). The generated client cannot
/// describe it: the API declares no response body for these routes. [toString] never shows the tokens.
class NativeSession {
  const NativeSession({
    required this.accessToken,
    required this.refreshToken,
    this.mustChangeCredentials = false,
    this.mustChangePassword = false,
  });

  final String accessToken;
  final String refreshToken;
  final bool mustChangeCredentials;
  final bool mustChangePassword;

  @override
  String toString() => 'NativeSession(tokens hidden)';
}

/// Keeps the refresh token across restarts. It is the only secret the app stores.
abstract interface class RefreshTokenStore {
  Future<String?> read();
  Future<void> write(String refreshToken);
  Future<void> clear();
}

/// Android Keystore and iOS Keychain through `flutter_secure_storage`.
class SecureRefreshTokenStore implements RefreshTokenStore {
  const SecureRefreshTokenStore([this._storage = const FlutterSecureStorage()]);

  static const _key = 'refresh_token';
  final FlutterSecureStorage _storage;

  @override
  Future<String?> read() => _storage.read(key: _key);

  @override
  Future<void> write(String refreshToken) =>
      _storage.write(key: _key, value: refreshToken);

  @override
  Future<void> clear() => _storage.delete(key: _key);
}

/// A token provider that can renew a token the API refused.
abstract interface class RefreshableTokenProvider implements TokenProvider {
  /// Renews the session after the API refused [rejected]. True when there is a usable token to send again. Throws
  /// [ApiException] when the renewal could not be tried (no network).
  Future<bool> refreshAfterRejection(String? rejected);
}

/// The expiry (`exp`) of a JWT, or null when it cannot be read. The signature is not checked: the server does that.
DateTime? accessTokenExpiry(String token) {
  try {
    final parts = token.split('.');
    if (parts.length != 3) return null;
    final claims = jsonDecode(
      utf8.decode(base64Url.decode(base64Url.normalize(parts[1]))),
    );
    final exp = claims is Map ? claims['exp'] : null;
    return exp is int
        ? DateTime.fromMillisecondsSinceEpoch(exp * 1000, isUtc: true)
        : null;
  } on Object {
    return null;
  }
}

/// The session's tokens. The access token lives in memory; the refresh token also goes to the [RefreshTokenStore].
///
/// - The access token is renewed [leeway] before it ends, and once after the API refuses it.
/// - Any number of requests that need a renewal at the same time cause ONE refresh call.
/// - Refreshing and switching gym run one at a time in one queue, because each call replaces the refresh token and
///   the server treats a replay of the old one as theft and ends every session of the member.
/// - A refresh the API refuses (401) ends the session: [expired] fires and the tokens are gone. A refresh that
///   cannot be sent (no network, timeout, 5xx, 429) keeps the session.
class SessionTokens implements RefreshableTokenProvider {
  SessionTokens({
    required this.store,
    required this.refresh,
    required this.switchWorkspace,
    this.leeway = const Duration(seconds: 60),
    DateTime Function()? now,
  }) : _now = now ?? DateTime.now;

  final RefreshTokenStore store;
  final Future<NativeSession> Function(String refreshToken) refresh;
  final Future<NativeSession> Function(String refreshToken, String workspaceId)
  switchWorkspace;
  final Duration leeway;
  final DateTime Function() _now;

  final _expired = StreamController<void>.broadcast();
  String? _access;
  String? _refresh;
  Future<void>? _refreshing;
  Future<void> _queue = Future<void>.value();

  /// Fires when the API refused the refresh token: the member must sign in again.
  Stream<void> get expired => _expired.stream;

  bool get hasSession => _refresh != null;

  /// Starts the session after a sign-in (or an MFA verify).
  Future<void> start(NativeSession session) => _enqueue(() => _apply(session));

  /// Opens the session kept from the last run. False when there is none or the API refused it; throws
  /// [ApiException] when it could not be tried (no network): the stored token stays.
  Future<bool> restore() async {
    final stored = await store.read();
    if (stored == null || stored.isEmpty) return false;
    _refresh = stored;
    await _refreshShared();
    return _access != null;
  }

  /// Ends the session on this device. The caller tells the API first (logout) when it can.
  Future<void> clear() => _enqueue(_forget);

  /// The refresh token, for the logout call only.
  String? get refreshTokenForLogout => _refresh;

  /// Moves the session to another gym. Rotates the refresh token, so it waits for a running refresh and holds
  /// every other one back.
  Future<void> switchTo(String workspaceId) => _enqueue(() async {
    final token = _refresh;
    if (token == null) {
      throw const ApiException(kind: ApiFailureKind.client);
    }
    await _guarded(
      () async => _apply(await switchWorkspace(token, workspaceId)),
    );
  });

  @override
  Future<String?> accessToken() async {
    if (_access == null) {
      // Signed out, or opened offline: only the refresh token is known, so ask for an access token now.
      if (_refresh == null) return null;
      await _refreshShared();
      return _access;
    }
    final token = _access!;
    final expiry = accessTokenExpiry(token);
    if (expiry == null || expiry.isAfter(_now().add(leeway))) return token;
    try {
      await _refreshShared();
    } on ApiException {
      // The API refused the refresh: the session is over, so nothing is sent with the old token.
      if (_refresh == null) return null;
      // Not sent: use the token while it still lives, else the request itself fails as offline.
      if (expiry.isAfter(_now())) return token;
      rethrow;
    }
    return _access;
  }

  @override
  Future<bool> refreshAfterRejection(String? rejected) async {
    // Another request already renewed it while this one was on its way.
    if (_access != null && _access != rejected) return true;
    await _refreshShared();
    return _access != null;
  }

  Future<void> _refreshShared() =>
      _refreshing ??= _enqueue(_refreshNow)
          .whenComplete(() => _refreshing = null);

  Future<void> _refreshNow() async {
    final token = _refresh;
    if (token == null) return;
    await _guarded(() async => _apply(await refresh(token)));
  }

  /// Runs a call that replaces the tokens. A 401 ends the session; anything else is left to the caller.
  Future<void> _guarded(Future<void> Function() call) async {
    try {
      await call();
    } on ApiException catch (error) {
      if (error.kind == ApiFailureKind.response && error.status == 401) {
        await _forget();
        _expired.add(null);
      }
      rethrow;
    }
  }

  Future<void> _apply(NativeSession session) async {
    // Stored first: if the app dies now, the next start holds the token the server expects.
    await store.write(session.refreshToken);
    _refresh = session.refreshToken;
    _access = session.accessToken;
  }

  Future<void> _forget() async {
    _access = null;
    _refresh = null;
    await store.clear();
  }

  Future<T> _enqueue<T>(Future<T> Function() job) {
    final run = _queue.then((_) => job());
    _queue = run.then<void>((_) {}, onError: (Object _) {});
    return run;
  }

  void dispose() => unawaited(_expired.close());
}
