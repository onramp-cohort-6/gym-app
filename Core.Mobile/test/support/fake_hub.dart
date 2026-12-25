import 'dart:async';

import 'package:gymhive/infrastructure/api/realtime_api.dart';

/// Replaces the notification hub: counts connections, sends events and drops.
class FakeHub {
  bool isDown = false;
  bool isSignedOut = false;
  bool dropsAtOnce = false;
  int opened = 0;
  int closed = 0;
  void Function(RealtimeEvent event)? onEvent;
  Completer<void> _ended = Completer();

  Future<HubLink?> open(void Function(RealtimeEvent event) onEvent) async {
    opened++;
    if (isDown) throw StateError('offline');
    if (isSignedOut) return null;
    this.onEvent = onEvent;
    final ended = _ended = Completer<void>();
    if (dropsAtOnce) ended.complete();
    return (
      closed: ended.future,
      close: () {
        closed++;
        if (!ended.isCompleted) ended.complete();
      },
    );
  }

  void send(
    RealtimeEventType type, [
    Map<String, Object?> payload = const {},
  ]) => onEvent!(RealtimeEvent(type, payload));

  void drop() => _ended.complete();
}
