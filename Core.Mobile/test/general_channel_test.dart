import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/channel_providers.dart';
import 'package:gymhive/features/chats/channel_repository.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_chat_repositories.dart';

Future<ProviderContainer> openChannel(
  WidgetTester tester,
  FakeChannelRepository repository, {
  String language = 'en',
  FakeChatStore? store,
}) async {
  final container = ProviderContainer(
    overrides: [
      channelRepositoryProvider.overrideWithValue(repository),
      chatsRepositoryProvider.overrideWithValue(
        FakeChatsRepository(latency: Duration.zero, store: store),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.chats);
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.generalChannel);
  await tester.pumpAndSettle();
  return container;
}

void main() {
  testWidgets('shows the history, mine marked as You', (tester) async {
    await openChannel(tester, FakeChannelRepository());
    expect(find.text('Nadia Khoury'), findsOneWidget);
    expect(find.textContaining('Count me in'), findsOneWidget);
    expect(find.text('You'), findsWidgets);
  });

  testWidgets('a sent message appears and the box clears', (tester) async {
    await openChannel(tester, FakeChannelRepository());
    await tester.enterText(find.byType(TextField), 'See you at 7');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();
    expect(find.text('See you at 7'), findsOneWidget);
    expect(
      tester.widget<TextField>(find.byType(TextField)).controller!.text,
      isEmpty,
    );
  });

  testWidgets('a blank message is not sent', (tester) async {
    final repository = FakeChannelRepository();
    await openChannel(tester, repository);
    await tester.enterText(find.byType(TextField), '   ');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();
    final state = await tester.runAsync(() => repository.load());
    expect(state!.messages, hasLength(3));
  });

  testWidgets('the box stops at 2000 characters', (tester) async {
    await openChannel(tester, FakeChannelRepository());
    await tester.enterText(find.byType(TextField), 'a' * 2100);
    expect(
      tester.widget<TextField>(find.byType(TextField)).controller!.text.length,
      2000,
    );
  });

  testWidgets('a failed send keeps the text and shows the error', (
    tester,
  ) async {
    await openChannel(tester, FakeChannelRepository(failSend: true));
    await tester.enterText(find.byType(TextField), 'Hello');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();
    expect(find.text('Your message was not sent. Try again.'), findsOneWidget);
    expect(
      tester.widget<TextField>(find.byType(TextField)).controller!.text,
      'Hello',
    );
  });

  testWidgets('a message from another member shows up live', (tester) async {
    final repository = FakeChannelRepository();
    await openChannel(tester, repository);
    repository.simulateIncoming('Doors open early today');
    await tester.pumpAndSettle();
    expect(find.text('Doors open early today'), findsOneWidget);
  });

  testWidgets('the stub echo answers a sent message within 2 seconds', (
    tester,
  ) async {
    await openChannel(
      tester,
      FakeChannelRepository(echoAfter: const Duration(seconds: 1)),
    );
    await tester.enterText(find.byType(TextField), 'Ping');
    await tester.tap(find.byTooltip('Send'));
    await tester.pump(const Duration(milliseconds: 10));
    await tester.pump(const Duration(seconds: 2));
    await tester.pump();
    expect(find.text('Got it: Ping'), findsOneWidget);
  });

  testWidgets('deleting an own message asks first and leaves a marker', (
    tester,
  ) async {
    await openChannel(tester, FakeChannelRepository());
    await tester.tap(find.byTooltip('Delete message'));
    await tester.pumpAndSettle();
    expect(find.text('Delete this message?'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Delete'));
    await tester.pumpAndSettle();
    expect(find.text('This message was deleted.'), findsOneWidget);
    expect(find.textContaining('Count me in'), findsNothing);
  });

  testWidgets('mute switches the bell', (tester) async {
    await openChannel(tester, FakeChannelRepository());
    await tester.tap(find.byTooltip('Mute channel'));
    await tester.pumpAndSettle();
    expect(find.byTooltip('Unmute channel'), findsOneWidget);
  });

  testWidgets('muting the channel updates the chats list', (tester) async {
    final store = FakeChatStore();
    await openChannel(
      tester,
      FakeChannelRepository(store: store),
      store: store,
    );
    await tester.tap(find.byTooltip('Mute channel'));
    await tester.pumpAndSettle();
    expect(store.muted, {'general'});
    await tester.pageBack();
    await tester.pumpAndSettle();
    expect(find.byIcon(Symbols.notifications_off), findsOneWidget);

    await tester.tap(find.text('# General'));
    await tester.pumpAndSettle();
    await tester.tap(find.byTooltip('Unmute channel'));
    await tester.pumpAndSettle();
    expect(store.muted, isEmpty);
    await tester.pageBack();
    await tester.pumpAndSettle();
    expect(find.byIcon(Symbols.notifications_off), findsNothing);
  });

  testWidgets('a muted conversation shows the icon and no unread badge', (
    tester,
  ) async {
    final store = FakeChatStore()..muted.add('general');
    final container = ProviderContainer(
      overrides: [
        chatsRepositoryProvider.overrideWithValue(
          FakeChatsRepository(latency: Duration.zero, store: store),
        ),
      ],
    );
    addTearDown(container.dispose);
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.chats);
    await tester.pumpAndSettle();
    expect(find.byIcon(Symbols.notifications_off), findsOneWidget);
    // General has 2 unread, but is muted: only Marcus's 1 unread counts.
    expect(find.text('2'), findsNothing);
    expect(container.read(totalUnreadProvider), 1);
  });

  testWidgets('opening the channel clears its unread count', (tester) async {
    final container = await openChannel(tester, FakeChannelRepository());
    container.invalidate(conversationsProvider);
    final list = await tester.runAsync(
      () => container.read(chatsRepositoryProvider).conversations(),
    );
    expect(list!.firstWhere((c) => c.id == 'general').unreadCount, 0);
  });

  testWidgets('the Arabic channel is right-to-left and does not overflow', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(360, 740);
    addTearDown(tester.view.reset);
    await openChannel(tester, FakeChannelRepository(), language: 'ar');
    expect(find.text('الرسالة'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('الرسالة'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });

  test('a read still running during a gym switch is dropped', () async {
    final gymA = _Held('a');
    final gymB = _Held('b');
    final container = ProviderContainer(
      overrides: [
        channelRepositoryProvider.overrideWith(
          (ref) => ref.watch(activeGymIdProvider) == 'gym-b' ? gymB : gymA,
        ),
        chatsRepositoryProvider.overrideWithValue(
          FakeChatsRepository(latency: Duration.zero),
        ),
      ],
    );
    addTearDown(container.dispose);
    container.read(activeGymIdProvider.notifier).set('gym-a');
    container.listen(channelProvider, (_, _) {});
    await container.read(channelProvider.future);

    gymA.answer = Completer<ChannelPage>();
    gymA.simulateIncoming('from gym A');
    await pumpEventQueue();
    container.read(activeGymIdProvider.notifier).set('gym-b');
    await container.read(channelProvider.future);
    gymA.answer!.complete(ChannelPage(messages: [_said('late')]));
    await pumpEventQueue();

    final messages = container.read(channelProvider).value!.messages;
    expect(messages.map((m) => m.id), ['b']);
  });
}

ChatMessage _said(String id) => ChatMessage(
  id: id,
  senderId: 'u-1',
  senderName: 'Sara',
  body: id,
  sentAt: DateTime(2026, 12, 20),
  isMine: false,
);

/// A channel of one message whose next read can be held back.
class _Held extends FakeChannelRepository {
  _Held(this.id);

  final String id;
  Completer<ChannelPage>? answer;

  @override
  Future<ChannelState> load() async =>
      ChannelState(conversationId: id, messages: [_said(id)], isMuted: false);

  @override
  Future<ChannelPage> latest(String conversationId) =>
      answer?.future ?? Future.value(ChannelPage(messages: [_said(id)]));
}
