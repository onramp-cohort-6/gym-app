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

/// The claims of a JWT, or null when it cannot be read. The signature is not checked: the server does that.
Map<String, Object?>? accessTokenClaims(String token) {
  try {
    final parts = token.split('.');
    if (parts.length != 3) return null;
    final claims = jsonDecode(
      utf8.decode(base64Url.decode(base64Url.normalize(parts[1]))),
    );
    return claims is Map ? claims.cast<String, Object?>() : null;
  } on Object {
    return null;
  }
}

DateTime? _seconds(Object? value) => value is int
    ? DateTime.fromMillisecondsSinceEpoch(value * 1000, isUtc: true)
    : null;

/// The expiry (`exp`) of a JWT, or null when it cannot be read.
DateTime? accessTokenExpiry(String token) =>
    _seconds(accessTokenClaims(token)?['exp']);

/// The gym (`workspace_id`) a JWT is for, or null when it has none.
String? accessTokenWorkspace(String token) {
  final id = accessTokenClaims(token)?['workspace_id'];
  return id is String && id.isNotEmpty ? id : null;
}

/// How long a JWT lives (`exp` minus `iat`), or null when either is missing. Both come from the server clock, so
/// the difference is right even when the phone's clock is not.
Duration? accessTokenLifetime(String token) {
  final claims = accessTokenClaims(token);
  final exp = _seconds(claims?['exp']);
  final iat = _seconds(claims?['iat']);
  if (exp == null || iat == null || !exp.isAfter(iat)) return null;
  return exp.difference(iat);
}

/// The session's tokens. The access token lives in memory; the refresh token also goes to the [RefreshTokenStore].
///
/// - The access token is renewed [leeway] before it ends, and once after the API refuses it.
/// - Any number of requests that need a renewal at the same time cause ONE refresh call.
/// - Refreshing and switching gym run one at a time in one queue, because each call replaces the refresh token and
///   the server treats a replay of the old one as theft and ends every session of the member.
/// - The expiry is worked out on the phone's own clock from the token's lifetime, so a wrong phone clock does not
///   cause a refresh on every request.
/// - A refresh (not a gym switch) that lands in another gym than before means the member lost the gym: the new
///   tokens are kept, the request is NOT sent there, and [gymLost] fires so the app drops the gym's data and
///   picks a gym again.
/// - A request still waiting for its token when a gym switch finishes was made for the gym before: it is
///   cancelled, never sent with the new gym's token.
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
  final _gymLost = StreamController<String?>.broadcast();
  String? _access;
  DateTime? _accessExpiry;
  String? _workspaceId;
  String? _refresh;

  /// How many switches have moved the session to another gym.
  int _gymSwitches = 0;
  Future<void>? _refreshing;
  Future<void> _queue = Future<void>.value();

  /// Fires when the API refused the refresh token: the member must sign in again.
  Stream<void> get expired => _expired.stream;

  /// Fires when a renewal (not a switch) moved the session to another gym, the member's own gym having been lost
  /// (removed, or the gym suspended). Carries the gym the API put the session in (null when it has none). The
  /// request that triggered it is not sent again.
  Stream<String?> get gymLost => _gymLost.stream;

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
    final before = _workspaceId;
    await _guarded(
      () async => _apply(await switchWorkspace(token, workspaceId)),
    );
    // An unknown gym counts as another one. Counted inside the queue, so a request waiting behind this switch
    // sees it.
    if (before == null || _workspaceId != before) _gymSwitches++;
  });

  /// Throws [ApiException] (`client`) when a gym switch finished while the request waited, so it is not sent.
  @override
  Future<String?> accessToken() async {
    final switches = _gymSwitches;
    final token = await _currentToken();
    if (_gymSwitches != switches) {
      throw const ApiException(
        kind: ApiFailureKind.client,
        message: 'Cancelled: the gym was switched while the request waited.',
      );
    }
    return token;
  }

  Future<String?> _currentToken() async {
    if (_access == null) {
      // Signed out, or opened offline: only the refresh token is known, so ask for an access token now.
      if (_refresh == null) return null;
      await _refreshShared();
      return _access;
    }
    final token = _access!;
    final expiry = _accessExpiry;
    if (expiry == null || expiry.isAfter(_now().add(leeway))) return token;
    try {
      await _refreshShared();
    } on ApiException catch (error) {
      // The session moved to another gym: nothing is sent, with either token.
      if (error.code == _gymLostCode) rethrow;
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
    final from = rejected == null ? null : accessTokenWorkspace(rejected);
    // A request made for one gym is never sent again for another: not after a renewal or a switch that already
    // moved the session, and not when one is still queued ahead of this one.
    bool movedAway() {
      final now = _workspaceId;
      return from != null && now != null && from != now;
    }

    if (movedAway()) return false;
    // Another request already renewed it while this one was on its way.
    if (_access != null && _access != rejected) return true;
    try {
      await _refreshShared();
    } on ApiException catch (error) {
      // The renewal put the session in another gym: the request is not sent again.
      if (error.code == _gymLostCode) return false;
      rethrow;
    }
    return _access != null && !movedAway();
  }

  Future<void> _refreshShared() =>
      _refreshing ??= _enqueue(_refreshNow)
          .whenComplete(() => _refreshing = null);

  Future<void> _refreshNow() async {
    final token = _refresh;
    if (token == null) return;
    final before = _workspaceId;
    await _guarded(() async => _apply(await refresh(token)));
    final after = _workspaceId;
    // Outside the guarded call: the refresh worked, so this must not end the session.
    if (before != null && after != before) {
      _gymLost.add(after);
      throw const ApiException(
        kind: ApiFailureKind.response,
        status: 401,
        code: _gymLostCode,
      );
    }
  }

  /// The API's own code for a member who lost the gym of the session.
  static const _gymLostCode = 'Auth.WorkspaceAccessRevoked';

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
    // Memory first: the new refresh token must be the one used next, even if saving it fails. Sending the old one
    // again would look like theft to the server and end every session of the member.
    _refresh = session.refreshToken;
    _access = session.accessToken;
    _workspaceId = accessTokenWorkspace(session.accessToken);
    final lifetime = accessTokenLifetime(session.accessToken);
    // Without iat, fall back to exp against the phone's clock.
    _accessExpiry = lifetime != null
        ? _now().add(lifetime)
        : accessTokenExpiry(session.accessToken);
    try {
      await store.write(session.refreshToken);
    } on Object {
      // The session goes on in memory, but the stored token is now one the server has replaced: sending it after a
      // restart would look like theft and end every session. Remove it, so a restart asks for a sign-in instead.
      try {
        await store.clear();
      } on Object {
        // Storage is broken both ways; nothing more can be done here.
      }
    }
  }

  Future<void> _forget() async {
    _access = null;
    _accessExpiry = null;
    _workspaceId = null;
    _refresh = null;
    try {
      await store.clear();
    } on Object {
      // Nothing more to do: the session is over in memory, and `expired` still fires.
    }
  }

  Future<T> _enqueue<T>(Future<T> Function() job) {
    final run = _queue.then((_) => job());
    _queue = run.then<void>((_) {}, onError: (Object _) {});
    return run;
  }

  void dispose() {
    unawaited(_expired.close());
    unawaited(_gymLost.close());
  }
}
