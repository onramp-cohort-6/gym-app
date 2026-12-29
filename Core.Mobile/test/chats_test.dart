import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/chats_models.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/features/chats/chats_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_chat_repositories.dart';

class _Failing extends FakeChatsRepository {
  _Failing() : super(latency: Duration.zero);
  @override
  Future<List<ConversationSummary>> conversations() =>
      throw StateError('offline');
}

Future<ProviderContainer> openChats(
  WidgetTester tester, {
  ChatsRepository? repository,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      chatsRepositoryProvider.overrideWithValue(
        repository ?? FakeChatsRepository(latency: Duration.zero),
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
  return container;
}

void main() {
  testWidgets('switching gym reloads the chats and drops the old gym', (
    tester,
  ) async {
    // One set of chats per gym, like the API reading the session gym.
    final container = ProviderContainer(
      overrides: [
        chatsRepositoryProvider.overrideWith(
          (ref) => FakeChatsRepository(
            latency: Duration.zero,
            gymId: ref.watch(activeGymIdProvider),
          ),
        ),
      ],
    );
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(const Locale('en'));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.chats);
    await tester.pumpAndSettle();
    expect(container.read(activeGymIdProvider), 'g1');
    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('Layla Haddad'), findsNothing);

    container.read(activeGymIdProvider.notifier).set('g2');
    await tester.pumpAndSettle();
    expect(find.text('Layla Haddad'), findsOneWidget);
    expect(find.text('Marcus Vance'), findsNothing);
    expect(find.text('Nadia Khoury'), findsNothing);
    expect(find.text('Sara Al-Mansoor'), findsNothing);
    final chats = container.read(conversationsProvider).requireValue;
    expect(chats.map((c) => c.title), ['General', 'Layla Haddad']);
  });

  testWidgets('lists the General channel and the partner chats', (
    tester,
  ) async {
    await openChats(tester);
    expect(find.text('# General'), findsOneWidget);
    expect(find.text('Marcus Vance'), findsOneWidget);
    expect(find.text('Nadia Khoury'), findsOneWidget);
    expect(find.text('Club channel'), findsOneWidget);
    expect(find.text('Partner chats'), findsOneWidget);
  });

  testWidgets('unread counts show on rows and as the tab badge', (
    tester,
  ) async {
    final container = await openChats(tester);
    expect(find.text('2'), findsWidgets);
    expect(container.read(totalUnreadProvider), 3);
  });

  testWidgets('the filters narrow the list', (tester) async {
    await openChats(tester);
    await tester.tap(find.text('Channels'));
    await tester.pumpAndSettle();
    expect(find.text('# General'), findsOneWidget);
    expect(find.text('Marcus Vance'), findsNothing);

    await tester.tap(find.text('Partners'));
    await tester.pumpAndSettle();
    expect(find.text('# General'), findsNothing);
    expect(find.text('Marcus Vance'), findsOneWidget);
  });

  testWidgets('opening a conversation clears its unread count', (tester) async {
    final container = await openChats(tester);
    await tester.tap(find.text('Marcus Vance'));
    await tester.pumpAndSettle();
    // Back on the list after the read call, the count is 2 (General only).
    container.read(routerProvider).go(AppRoutes.chats);
    await tester.pumpAndSettle();
    expect(container.read(totalUnreadProvider), 2);
  });

  testWidgets('no partner chats shows the empty state', (tester) async {
    await openChats(
      tester,
      repository: FakeChatsRepository(
        latency: Duration.zero,
        conversations: const [
          ConversationSummary(
            id: 'general',
            type: ConversationType.gymChannel,
            title: 'General',
            unreadCount: 0,
          ),
        ],
      ),
    );
    expect(
      find.text(
        'Chats with your training partners appear here.',
        skipOffstage: false,
      ),
      findsOneWidget,
    );
    expect(find.text('# General'), findsOneWidget);
  });

  testWidgets('a failed load shows Try again', (tester) async {
    await openChats(tester, repository: _Failing());
    expect(find.text('Try again'), findsOneWidget);
  });

  testWidgets('the Arabic tab is right-to-left and does not overflow', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(360, 740);
    addTearDown(tester.view.reset);
    await openChats(tester, language: 'ar');
    expect(find.text('قناة النادي'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('قناة النادي'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
