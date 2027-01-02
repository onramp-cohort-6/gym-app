import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';

import 'support/fake_assistant_repository.dart';

import 'package:material_ui/material_ui.dart';

/// Opens the assistant, asks a question the documents do not cover and taps
/// "Ask gym staff", so the escalation page is open for conversation c1.
Future<ProviderContainer> openEscalation(
  WidgetTester tester,
  FakeAssistantRepository repository, {
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      assistantEscalationAvailableProvider.overrideWithValue(true),
      assistantRepositoryProvider.overrideWithValue(repository),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.assistant);
  await tester.pumpAndSettle();
  await tester.enterText(find.byType(TextField), 'Are guest passes included?');
  await tester.tap(find.byTooltip('Send'));
  await tester.pumpAndSettle();
  await tester.tap(find.text('Ask gym staff'));
  await tester.pumpAndSettle();
  return container;
}

void main() {
  testWidgets('shows the question and sends it to staff', (tester) async {
    await openEscalation(
      tester,
      FakeAssistantRepository(latency: Duration.zero),
    );
    expect(find.text('Are guest passes included?'), findsOneWidget);
    await tester.tap(find.text('Send to gym staff'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Awaiting their reply'), findsOneWidget);
    expect(find.text('Send to gym staff'), findsNothing);
  });

  testWidgets('Awaiting becomes Answered with the staff reply', (tester) async {
    final repository = FakeAssistantRepository(latency: Duration.zero);
    await openEscalation(tester, repository);
    await tester.tap(find.text('Send to gym staff'));
    await tester.pumpAndSettle();
    repository.simulateStaffAnswer('u0', 'Yes, two guest passes per quarter.');
    await tester.tap(find.text('Check for a reply'));
    await tester.pumpAndSettle();
    expect(find.text('Answered by staff'), findsOneWidget);
    expect(find.text('Yes, two guest passes per quarter.'), findsOneWidget);
    expect(find.text('Coach Tariq · Gym staff'), findsOneWidget);
    expect(find.textContaining('Awaiting their reply'), findsNothing);
    expect(find.text('Check for a reply'), findsNothing);
  });

  testWidgets('a closed request says it had no reply', (tester) async {
    final repository = FakeAssistantRepository(latency: Duration.zero);
    await openEscalation(tester, repository);
    await tester.tap(find.text('Send to gym staff'));
    await tester.pumpAndSettle();
    repository.simulateClosed('u0');
    await tester.tap(find.text('Check for a reply'));
    await tester.pumpAndSettle();
    expect(
      find.text('This request was closed without a reply.'),
      findsOneWidget,
    );
  });

  testWidgets('reopening the page shows the request already sent', (
    tester,
  ) async {
    final repository = FakeAssistantRepository(latency: Duration.zero);
    final container = await openEscalation(tester, repository);
    await tester.tap(find.text('Send to gym staff'));
    await tester.pumpAndSettle();
    container.read(routerProvider).go(AppRoutes.explore);
    await tester.pumpAndSettle();
    container
        .read(routerProvider)
        .go(AppRoutes.assistantEscalation('c1', messageId: 'u0'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Awaiting their reply'), findsOneWidget);
  });

  testWidgets(
    'Ask gym staff sends the question of the tapped answer, not the latest',
    (tester) async {
      final repository = FakeAssistantRepository(latency: Duration.zero);
      final container = await openEscalation(tester, repository);
      // Back to the chat and ask a second question the documents do not cover.
      container.read(routerProvider).pop();
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'Is there a sauna?');
      await tester.tap(find.byTooltip('Send'));
      await tester.pumpAndSettle();
      expect(find.text('Ask gym staff'), findsNWidgets(2));
      // The list is newest first: the last button is the first answer's.
      await tester.ensureVisible(find.text('Ask gym staff').last);
      await tester.pumpAndSettle();
      await tester.tap(find.text('Ask gym staff').last);
      await tester.pumpAndSettle();
      expect(find.text('Are guest passes included?'), findsOneWidget);
      expect(find.text('Is there a sauna?'), findsNothing);
      await tester.tap(find.text('Send to gym staff'));
      await tester.pumpAndSettle();
      final sent = await tester.runAsync(
        () => repository.escalation('c1', messageId: 'u0'),
      );
      expect(sent?.question, 'Are guest passes included?');
      final other = await tester.runAsync(
        () => repository.escalation('c1', messageId: 'u2'),
      );
      expect(other, isNull);
    },
  );

  testWidgets('after staff reply a new question is a new request', (
    tester,
  ) async {
    final repository = FakeAssistantRepository(latency: Duration.zero);
    final container = await openEscalation(tester, repository);
    await tester.tap(find.text('Send to gym staff'));
    await tester.pumpAndSettle();
    repository.simulateStaffAnswer('u0', 'Yes, two guest passes per quarter.');
    await tester.tap(find.text('Check for a reply'));
    await tester.pumpAndSettle();
    expect(find.text('Answered by staff'), findsOneWidget);

    // Back in the same chat the member asks another question.
    container.read(routerProvider).pop();
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), 'Is there a sauna?');
    await tester.tap(find.byTooltip('Send'));
    await tester.pumpAndSettle();
    // The newest answer's button is the first one.
    await tester.tap(find.text('Ask gym staff').first);
    await tester.pumpAndSettle();
    expect(find.text('Is there a sauna?'), findsOneWidget);
    expect(find.text('Send to gym staff'), findsOneWidget);
    expect(find.text('Answered by staff'), findsNothing);
    expect(find.text('Yes, two guest passes per quarter.'), findsNothing);
  });

  testWidgets('a failed send shows the error and keeps the button', (
    tester,
  ) async {
    final repository = FakeAssistantRepository(latency: Duration.zero);
    await openEscalation(tester, repository);
    repository.failures = 1;
    await tester.tap(find.text('Send to gym staff'));
    await tester.pumpAndSettle();
    expect(
      find.text('Could not send your question. Try again.'),
      findsOneWidget,
    );
    expect(find.text('Send to gym staff'), findsOneWidget);
  });

  testWidgets('the Arabic page is right-to-left and fits', (tester) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(360, 740);
    addTearDown(tester.view.reset);
    final repository = FakeAssistantRepository(latency: Duration.zero);
    final container = await openEscalation(tester, repository);
    container.read(localeProvider.notifier).select(const Locale('ar'));
    await tester.pumpAndSettle();
    expect(find.text('إرسال إلى طاقم النادي'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('إرسال إلى طاقم النادي'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
