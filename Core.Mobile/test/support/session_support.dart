import 'dart:convert';

import 'package:gymhive/infrastructure/api/auth_api.dart';
import 'package:gymhive/infrastructure/api/core/session_tokens.dart';

/// A refresh-token store in memory that records what was written, for tests.
class MemoryRefreshStore implements RefreshTokenStore {
  MemoryRefreshStore([this.value]);

  String? value;
  final writes = <String>[];

  /// Makes the next writes and clears fail, like a broken Keystore or Keychain.
  bool failWrites = false;
  bool failClears = false;

  @override
  Future<String?> read() async => value;

  @override
  Future<void> write(String refreshToken) async {
    if (failWrites) throw StateError('secure storage failed');
    writes.add(refreshToken);
    value = refreshToken;
  }

  @override
  Future<void> clear() async {
    if (failClears) throw StateError('secure storage failed');
    value = null;
  }
}

/// A JWT-shaped access token that ends at [expires]. Not signed: only the app reads the expiry.
String fakeJwt(
  DateTime expires, [
  String tag = 'a',
  String? workspaceId,
  DateTime? issuedAt,
]) {
  String part(Object json) =>
      base64Url.encode(utf8.encode(jsonEncode(json))).replaceAll('=', '');
  return '${part({'alg': 'none'})}.${part({'exp': expires.millisecondsSinceEpoch ~/ 1000, 'tag': tag, 'workspace_id': ?workspaceId, 'iat': ?(issuedAt == null ? null : issuedAt.millisecondsSinceEpoch ~/ 1000)})}.sig';
}

NativeSession sessionOf(String access, String refresh) =>
    NativeSession(accessToken: access, refreshToken: refresh);

const unauthorized = ApiException(
  kind: ApiFailureKind.response,
  status: 401,
  code: 'Auth.InvalidRefreshToken',
);

const offline = ApiException(kind: ApiFailureKind.network);
