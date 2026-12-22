import 'dart:math';

final _random = Random.secure();

/// A new `Idempotency-Key` (a random UUID, version 4) for the routes that accept one: check-in, booking request,
/// shop reservation. Make it once per action the member takes and send the same key again when retrying that
/// action, so the API applies it only once.
String newIdempotencyKey() {
  final bytes = List<int>.generate(16, (_) => _random.nextInt(256));
  bytes[6] = (bytes[6] & 0x0f) | 0x40; // version 4
  bytes[8] = (bytes[8] & 0x3f) | 0x80; // RFC 4122 variant
  final hex = [for (final byte in bytes) byte.toRadixString(16).padLeft(2, '0')]
      .join();
  return '${hex.substring(0, 8)}-${hex.substring(8, 12)}-'
      '${hex.substring(12, 16)}-${hex.substring(16, 20)}-${hex.substring(20)}';
}
