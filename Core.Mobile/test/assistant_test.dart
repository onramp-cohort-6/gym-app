import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/assistant/assistant_models.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';

import 'support/fake_assistant_repository.dart';

import 'package:material_ui/material_ui.dart';

Future<ProviderContainer> openAssistant(
  WidgetTester tester, {
  FakeAssistantRepository? repository,
  String language = 'en',
  String? route,
}) async {
  final container = ProviderContainer(
    overrides: [
      assistantEscalationAvailableProvider.overrideWithValue(true),
      assistantRepositoryProvider.overrideWithValue(
        repository ?? FakeAssistantRepository(latency: Duration.zero),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(route ?? AppRoutes.assistant);
  await tester.pumpAndSettle();
  return container;
}

Future<void> ask(WidgetTester tester, String question) async {
  await tester.enterText(find.byType(TextField), question);
  await tester.tap(find.byTooltip('Send'));
  await tester.pumpAndSettle();
}

/// Answers every question with a low-confidence answer that has a source.
class _UnsureWithSource extends FakeAssistantRepository {
  _UnsureWithSource() : super(latency: Duration.zero);

  AssistantConversation? _last;

  @override
  Future<AssistantConversation> ask({
    required String? conversationId,
    required String question,
  }) async => _last = AssistantConversation(
    id: 'c1',
    messages: [
      AssistantMessage(
        id: 'a1',
        role: AssistantRole.assistant,
        content: 'Guest passes may be included [1].',
        createdAt: DateTime.utc(2027),
        citations: const [
          Citation(rank: 1, title: 'Guest rules', kind: 'Faq', excerpt: '-'),
        ],
        isLowConfidence: true,
      ),
    ],
  );

  @override
  Future<AssistantConversation> conversation(String id) async => _last!;
}

void main() {
  testWidgets('an empty chat offers suggested questions', (tester) async {
    await openAssistant(tester);
    expect(find.text('Suggested questions'), findsOneWidget);
    expect(find.text('How do I earn points?'), findsOneWidget);
  });

  testWidgets('a suggestion is asked and answered with numbered sources', (
    tester,
  ) async {
    await openAssistant(tester);
    await tester.tap(find.text("What are the gym's opening hours?"));
    await tester.pumpAndSettle();
    expect(find.textContaining('5:30 AM to 11:00 PM'), findsWidgets);
    expect(find.text('[1] Opening hours'), findsOneWidget);
    expect(find.text('[2] Membership policy'), findsOneWidget);
  });

  testWidgets('a source chip opens the sources with the passage', (
    tester,
  ) async {
    await openAssistant(tester);
    await ask(tester, 'How do I earn points?');
    await tester.tap(find.text('[1] Points and rewards guide'));
    await tester.pumpAndSettle();
    expect(find.text('SOURCES'), findsOneWidget);
    expect(find.text('Guide'), findsOneWidget);
    expect(find.textContaining('weekly attendance milestones'), findsOneWidget);
  });

  testWidgets('a question the documents do not cover offers staff', (
    tester,
  ) async {
    await openAssistant(tester);
    await ask(tester, 'Are guest passes included?');
    expect(
      find.textContaining('could not find enough reliable'),
      findsOneWidget,
    );
    expect(find.text('Ask gym staff'), findsOneWidget);
    expect(find.textContaining('may not be complete'), findsNothing);
    await tester.tap(find.text('Ask gym staff'));
    await tester.pumpAndSettle();
    expect(find.text('ASK STAFF'), findsOneWidget);
  });

  testWidgets('a low-confidence answer with sources says to check them', (
    tester,
  ) async {
    await openAssistant(tester, repository: _UnsureWithSource());
    await ask(tester, 'Are guest passes included?');
    expect(find.text('Guest passes may be included [1].'), findsOneWidget);
    expect(
      find.text('This answer may not be complete. Check the sources.'),
      findsOneWidget,
    );
    expect(find.textContaining('could not find enough reliable'), findsNothing);
  });

  testWidgets('the sources page shows the source type in Arabic', (
    tester,
  ) async {
    await openAssistant(
      tester,
      language: 'ar',
      repository: _UnsureWithSource(),
    );
    await tester.enterText(find.byType(TextField), 'هل توجد تصاريح للضيوف؟');
    await tester.tap(find.byTooltip('إرسال'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('[1] Guest rules'));
    await tester.pumpAndSettle();
    expect(find.text('أسئلة شائعة'), findsOneWidget);
    expect(find.text('Faq'), findsNothing);
  });

  testWidgets('a failed question shows the error and Try again recovers', (
    tester,
  ) async {
    await openAssistant(
      tester,
      repository: FakeAssistantRepository(latency: Duration.zero, failures: 1),
    );
    await ask(tester, 'What are the hours?');
    expect(find.text('Could not get an answer.'), findsOneWidget);
    await tester.tap(find.text('Try again'));
    await tester.pumpAndSettle();
    expect(find.text('Could not get an answer.'), findsNothing);
    expect(find.text('[1] Opening hours'), findsOneWidget);
  });

  testWidgets('a question can be up to 1000 characters', (tester) async {
    expect(questionMaxLength, 1000);
    await openAssistant(tester);
    await tester.enterText(find.byType(TextField), 'a' * 1200);
    await tester.pump();
    final text = tester.widget<TextField>(find.byType(TextField)).controller!;
    expect(text.text.length, 1000);
  });

  // Each failure has its own message; only offline and unavailable retry.
  final failures = <(AssistantFailure, String, String, bool)>[
    (
      AssistantFailure.rateLimited,
      'Try again in a minute.',
      'حاول مرة أخرى بعد دقيقة.',
      false,
    ),
    (
      AssistantFailure.budgetExceeded,
      "You've used today's questions.",
      'لقد استخدمت أسئلة اليوم.',
      false,
    ),
    (
      AssistantFailure.unavailable,
      'The assistant is unavailable right now.',
      'المساعد غير متاح حاليًا.',
      true,
    ),
    (
      AssistantFailure.offline,
      'Could not get an answer.',
      'تعذّر الحصول على إجابة.',
      true,
    ),
  ];
  for (final (failure, en, ar, canRetry) in failures) {
    testWidgets('${failure.name}: its own message, Retry $canRetry', (
      tester,
    ) async {
      await openAssistant(
        tester,
        repository: FakeAssistantRepository(
          latency: Duration.zero,
          failures: 1,
          failWith: failure,
        ),
      );
      await ask(tester, 'What are the hours?');
      expect(find.text(en), findsOneWidget);
      expect(find.text('Try again'), canRetry ? findsOneWidget : findsNothing);
    });

    testWidgets('${failure.name} in Arabic is right-to-left and fits', (
      tester,
    ) async {
      await openAssistant(
        tester,
        language: 'ar',
        repository: FakeAssistantRepository(
          latency: Duration.zero,
          failures: 1,
          failWith: failure,
        ),
      );
      await tester.enterText(find.byType(TextField), 'ما هي ساعات العمل');
      await tester.tap(find.byTooltip('إرسال'));
      await tester.pumpAndSettle();
      expect(find.text(ar), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  }

  testWidgets('switching gym starts the assistant chat again', (tester) async {
    final container = await openAssistant(tester);
    await ask(tester, 'How do I earn points?');
    expect(find.text('[1] Points and rewards guide'), findsOneWidget);
    container.read(activeGymIdProvider.notifier).set('g2');
    await tester.pumpAndSettle();
    expect(find.text('[1] Points and rewards guide'), findsNothing);
    expect(find.text('Suggested questions'), findsOneWidget);
  });

  testWidgets('a blank question is not sent', (tester) async {
    await openAssistant(tester);
    await ask(tester, '   ');
    expect(find.text('Suggested questions'), findsOneWidget);
  });

  testWidgets('the Arabic assistant is right-to-left and fits', (tester) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(360, 740);
    addTearDown(tester.view.reset);
    await openAssistant(tester, language: 'ar');
    expect(find.text('أسئلة مقترحة'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('أسئلة مقترحة'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
