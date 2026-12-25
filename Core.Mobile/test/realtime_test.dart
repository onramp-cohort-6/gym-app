import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/realtime_connection_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/realtime_api.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_hub.dart';

void main() {
  late FakeHub hub;
  late RealtimeClient client;
  late List<RealtimeEventType> seen;

  void create() {
    hub = FakeHub();
    client = RealtimeClient(hub.open);
    seen = [];
    client.events.listen((e) => seen.add(e.type));
    addTearDown(client.dispose);
  }

  group('the connection', () {
    testWidgets('passes events on and polls nothing while it is open', (
      tester,
    ) async {
      create();
      client.start();
      await tester.pump();
      hub.send(RealtimeEventType.messageCreated);
      await tester.pump(const Duration(minutes: 5));

      expect(hub.opened, 1);
      expect(seen, [RealtimeEventType.messageCreated]);
      client.stop();
    });

    testWidgets('a drop connects again and asks screens to read again', (
      tester,
    ) async {
      create();
      client.start();
      await tester.pump();
      hub.drop();
      await tester.pump();
      expect(hub.opened, 1);
      await tester.pump(const Duration(milliseconds: 1300));

      expect(hub.opened, 2);
      expect(seen, [RealtimeEventType.refresh]);
      client.stop();
    });

    testWidgets('without a connection it polls and never gives up', (
      tester,
    ) async {
      create();
      hub.isDown = true;
      client.start();
      await tester.pump();
      for (var i = 0; i < 600; i++) {
        await tester.pump(const Duration(seconds: 1));
      }

      // 1, 2, 5 and 10 seconds, then every 30 to 36.
      expect(hub.opened, inInclusiveRange(18, 25));
      expect(seen, List.filled(20, RealtimeEventType.refresh));

      hub.isDown = false;
      await tester.pump(const Duration(seconds: 37));
      seen.clear();
      await tester.pump(const Duration(minutes: 5));
      expect(seen, isEmpty);
      client.stop();
    });

    testWidgets('a server that drops every connection is not hammered', (
      tester,
    ) async {
      create();
      hub.dropsAtOnce = true;
      client.start();
      for (var i = 0; i < 120; i++) {
        await tester.pump(const Duration(seconds: 1));
      }

      expect(hub.opened, lessThan(10));
      client.stop();
    });

    testWidgets('after stop nothing arrives and nothing is retried', (
      tester,
    ) async {
      create();
      client.start();
      await tester.pump();
      client.stop();
      hub.send(RealtimeEventType.messageCreated);
      await tester.pump(const Duration(minutes: 5));

      expect(hub.closed, 1);
      expect(hub.opened, 1);
      expect(seen, isEmpty);
    });

    testWidgets('signed out there is no connection and no polling', (
      tester,
    ) async {
      create();
      hub.isSignedOut = true;
      client.start();
      await tester.pump(const Duration(minutes: 5));

      expect(hub.opened, 1);
      expect(seen, isEmpty);
    });

    test('without a token the real hub is not called', () async {
      final open = signalRHub(
        baseUrl: 'http://api.test',
        tokens: InMemoryTokenProvider(),
      );
      expect(await open((_) {}), isNull);
    });
  });

  group('the session', () {
    Future<ProviderContainer> connect(WidgetTester tester) async {
      hub = FakeHub();
      final container = ProviderContainer(
        overrides: [openHubProvider.overrideWithValue(hub.open)],
      );
      addTearDown(container.dispose);
      container.listen(realtimeConnectionProvider, (_, _) {});
      await tester.pump();
      return container;
    }

    testWidgets('a gym switch closes the old connection and opens a new one', (
      tester,
    ) async {
      final container = await connect(tester);
      final old = hub.onEvent;
      seen = [];
      container
          .read(realtimeClientProvider)
          .events
          .listen((e) => seen.add(e.type));
      container.read(activeGymIdProvider.notifier).set('g2');
      await tester.pump(const Duration(milliseconds: 1));

      expect((hub.opened, hub.closed), (2, 1));
      // What the old gym's connection still sends goes nowhere.
      old!(const RealtimeEvent(RealtimeEventType.messageCreated));
      await tester.pump();
      expect(seen, isEmpty);
      container.dispose();
    });

    testWidgets('signing out closes it', (tester) async {
      final container = await connect(tester);
      container
          .read(sessionProvider.notifier)
          .set(
            const SessionState(
              signedIn: false,
              membershipStatus: MembershipStatus.none,
            ),
          );
      await tester.pump();

      expect((hub.opened, hub.closed), (1, 1));
    });

    testWidgets('the background closes it; coming back reads again', (
      tester,
    ) async {
      final container = await connect(tester);
      seen = [];
      container
          .read(realtimeClientProvider)
          .events
          .listen((e) => seen.add(e.type));
      for (final state in [
        AppLifecycleState.inactive,
        AppLifecycleState.hidden,
        AppLifecycleState.paused,
      ]) {
        tester.binding.handleAppLifecycleStateChanged(state);
      }
      await tester.pump(const Duration(minutes: 5));
      expect((hub.opened, hub.closed), (1, 1));

      for (final state in [
        AppLifecycleState.hidden,
        AppLifecycleState.inactive,
        AppLifecycleState.resumed,
      ]) {
        tester.binding.handleAppLifecycleStateChanged(state);
      }
      await tester.pump();
      expect(hub.opened, 2);
      expect(seen, [RealtimeEventType.refresh]);
      container.dispose();
    });
  });
}
