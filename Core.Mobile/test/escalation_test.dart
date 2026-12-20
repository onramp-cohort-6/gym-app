import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/features/assistant/assistant_repository.dart';
import 'package:material_ui/material_ui.dart';

/// Opens the assistant, asks a question the documents do not cover and taps
/// "Ask gym staff", so the escalation page is open for conversation c1.
Future<ProviderContainer> openEscalation(
  WidgetTester tester,
  FakeAssistantRepository repository, {
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [assistantRepositoryProvider.overrideWithValue(repository)],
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
    repository.simulateStaffAnswer('c1', 'Yes, two guest passes per quarter.');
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
    repository.simulateClosed('c1');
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
    container.read(routerProvider).go(AppRoutes.assistantEscalation('c1'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Awaiting their reply'), findsOneWidget);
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
