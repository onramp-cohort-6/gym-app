/// One registered phone, as `GET /account/push-devices` lists it. The API
/// never returns the token, only its last six characters.
class PushDevice {
  const PushDevice({required this.id, required this.tokenHint});

  final String id;
  final String tokenHint;
}

/// The last six characters of a token, matched against [PushDevice.tokenHint].
String tokenHintOf(String token) =>
    token.length <= 6 ? token : token.substring(token.length - 6);

/// The member's own push devices (`/account/push-devices`). The real one will
/// call the API; until the API client exists the app uses
/// [FakePushDevicesRepository].
abstract interface class PushDevicesRepository {
  /// `POST /account/push-devices`. Registering the same token again only
  /// refreshes it.
  Future<PushDevice> register({
    required String token,
    required String platform,
  });

  /// `GET /account/push-devices`.
  Future<List<PushDevice>> list();

  /// `DELETE /account/push-devices/{deviceId}`.
  Future<void> remove(String deviceId);
}

/// Stands in for the API. Keeps the devices in memory, one per token.
class FakePushDevicesRepository implements PushDevicesRepository {
  final Map<String, PushDevice> _byToken = {};
  int _next = 1;

  /// The tokens registered now, for tests.
  Iterable<String> get tokens => _byToken.keys;

  @override
  Future<PushDevice> register({
    required String token,
    required String platform,
  }) async => _byToken.putIfAbsent(
    token,
    () => PushDevice(id: 'device-${_next++}', tokenHint: tokenHintOf(token)),
  );

  @override
  Future<List<PushDevice>> list() async => _byToken.values.toList();

  @override
  Future<void> remove(String deviceId) async =>
      _byToken.removeWhere((_, device) => device.id == deviceId);
}
