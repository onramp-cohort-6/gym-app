import 'dart:async';
import 'dart:math';

import 'package:flutter/foundation.dart' show visibleForTesting;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:signalr_netcore/iretry_policy.dart';
import 'package:signalr_netcore/signalr_client.dart';

/// The events of the notification hub (`docs/gym/api-contract.md`, "SignalR events").
enum RealtimeEventType {
  notificationNew('notification.new'),
  notificationDeleted('notification.deleted'),
  postCreated('post.created'),
  postHidden('post.hidden'),
  mediaReady('media.ready'),
  commentCreated('comment.created'),
  messageCreated('message.created'),
  messageDeleted('message.deleted'),
  conversationRead('conversation.read'),

  /// Not from the server: events may have been missed, so read again. Sent after a reconnect, and every
  /// [RealtimeClient.pollEvery] while there is no connection.
  refresh(null);

  const RealtimeEventType(this.wire);

  final String? wire;
}

/// A hint that something changed. The screen reads the change through the API.
class RealtimeEvent {
  const RealtimeEvent(this.type, [this.payload = const {}]);

  static const refresh = RealtimeEvent(RealtimeEventType.refresh);

  final RealtimeEventType type;
  final Map<String, Object?> payload;

  /// Of the message and conversation events.
  String? get conversationId => payload['conversationId'] as String?;
}

/// One open connection. [closed] completes when it ends, for whatever reason.
typedef HubLink = ({Future<void> closed, void Function() close});

/// Opens one connection and throws when it cannot. Null when signed out: there is nothing to connect with.
typedef OpenHub = Future<HubLink?> Function(
  void Function(RealtimeEvent event) onEvent,
);

/// Keeps one connection to the notification hub while started, and connects again without limit.
class RealtimeClient {
  RealtimeClient(this._open);

  static const pollEvery = Duration(seconds: 30);

  /// A connection that lived this long was a good one, so the next wait is short again.
  static const _steadyAfter = Duration(seconds: 30);
  static const _waits = [1, 2, 5, 10, 30];

  final OpenHub _open;
  final _events = StreamController<RealtimeEvent>.broadcast();
  final _random = Random();

  /// Changes on every start and stop, so what an earlier connection still sends is ignored.
  int _run = 0;
  int _failures = 0;
  HubLink? _link;
  Timer? _retry;
  Timer? _poll;
  Timer? _steady;

  Stream<RealtimeEvent> get events => _events.stream;

  /// Connects, in place of any earlier connection. [missed]: events may have been missed until now.
  void start({bool missed = false}) {
    stop();
    _failures = 0;
    unawaited(_connect(_run, missed: missed));
  }

  void stop() {
    _run++;
    _retry?.cancel();
    _poll?.cancel();
    _poll = null;
    _steady?.cancel();
    _link?.close();
    _link = null;
  }

  void dispose() {
    stop();
    unawaited(_events.close());
  }

  Future<void> _connect(int run, {required bool missed}) async {
    try {
      final link = await _open((event) {
        if (run == _run) _events.add(event);
      });
      if (run != _run) {
        link?.close();
        return;
      }
      if (link == null) return stop();
      _link = link;
      _poll?.cancel();
      _poll = null;
      _steady = Timer(_steadyAfter, () => _failures = 0);
      if (missed) _events.add(RealtimeEvent.refresh);
      await link.closed;
    } on Object {
      // No network, a refused token or a server restart: all are tried again.
    }
    if (run != _run) return;
    _link = null;
    _steady?.cancel();
    _poll ??= Timer.periodic(
      pollEvery,
      (_) => _events.add(RealtimeEvent.refresh),
    );
    _retry = Timer(_nextWait(), () => _connect(run, missed: true));
  }

  /// Up to 20% extra, so a server restart does not bring every phone back in the same second.
  Duration _nextWait() {
    final seconds = _waits[min(_failures++, _waits.length - 1)];
    return Duration(
      milliseconds: (seconds * 1000 * (1 + _random.nextDouble() * 0.2)).round(),
    );
  }
}

/// Opens WebSocket connections to the hub at [baseUrl]. WebSocket only: the package's server-sent events put
/// the access token in the URL. Where WebSocket is blocked, [RealtimeClient] polls. The package's own
/// reconnect gives up after four tries, so it is off. The token is asked for each time and sent as a header.
OpenHub signalRHub({required String baseUrl, required TokenProvider tokens}) =>
    (onEvent) async {
      final first = await tokens.accessToken();
      if (first == null || first.isEmpty) return null;
      final hub = HubConnectionBuilder()
          .withUrl(
            '$baseUrl/api/v1/hubs/notifications',
            options: HttpConnectionOptions(
              transport: HttpTransportType.WebSockets,
              accessTokenFactory: hubAccessToken(tokens),
              requestTimeout: const Duration(seconds: 15).inMilliseconds,
            ),
          )
          .withAutomaticReconnect(reconnectPolicy: _NeverRetry())
          .build();
      for (final type in RealtimeEventType.values) {
        final wire = type.wire;
        if (wire == null) continue;
        hub.on(wire, (arguments) {
          final first = arguments?.firstOrNull;
          onEvent(RealtimeEvent(type, first is Map ? first.cast() : const {}));
        });
      }
      final closed = Completer<void>();
      hub.onclose(({error}) {
        if (!closed.isCompleted) closed.complete();
      });
      void close() => unawaited(hub.stop().catchError((Object _) {}));
      try {
        await hub.start()!.timeout(const Duration(seconds: 30));
      } on Object {
        close();
        rethrow;
      }
      return (closed: closed.future, close: close);
    };

/// The token the hub connection sends. It is asked for every time the connection needs one, so it is the renewed
/// token and never the one from the first connect.
@visibleForTesting
Future<String> Function() hubAccessToken(TokenProvider tokens) =>
    () async => await tokens.accessToken() ?? '';

class _NeverRetry implements IRetryPolicy {
  @override
  int? nextRetryDelayInMilliseconds(RetryContext retryContext) => null;
}

final openHubProvider = Provider<OpenHub>(
  (ref) => signalRHub(
    baseUrl: checkApiBaseUrl(apiBaseUrl),
    tokens: ref.watch(tokenProviderProvider),
  ),
);

/// Live events for open screens: listen to [RealtimeClient.events] and read again through the API.
final realtimeClientProvider = Provider<RealtimeClient>((ref) {
  final client = RealtimeClient(ref.watch(openHubProvider));
  ref.onDispose(client.dispose);
  return client;
});
