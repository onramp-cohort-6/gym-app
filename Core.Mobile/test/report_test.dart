import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/chats/channel_providers.dart';
import 'package:gymhive/features/chats/channel_repository.dart';
import 'package:gymhive/features/chats/chats_providers.dart';
import 'package:gymhive/features/report/report_models.dart';
import 'package:gymhive/features/report/report_providers.dart';
import 'package:gymhive/features/report/report_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_chat_repositories.dart';

Future<ProviderContainer> openReport(
  WidgetTester tester,
  String type,
  String id, {
  FakeReportRepository? repository,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      reportRepositoryProvider.overrideWithValue(
        repository ?? FakeReportRepository(latency: Duration.zero),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container
      .read(routerProvider)
      .push(AppRoutes.reportContent(type: type, targetId: id));
  await tester.pumpAndSettle();
  return container;
}

Future<void> reveal(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder.first);
  await tester.pumpAndSettle();
}

void main() {
  test('every content type maps to a target', () {
    expect(reportTargetOf('post'), ReportTarget.post);
    expect(reportTargetOf('reel'), ReportTarget.post);
    expect(reportTargetOf('story'), ReportTarget.post);
    expect(reportTargetOf('comment'), ReportTarget.comment);
    expect(reportTargetOf('message'), ReportTarget.message);
    expect(reportTargetOf('video'), isNull);
    expect(reportTargetOf(null), isNull);
  });

  testWidgets('Submit stays off until a reason is chosen', (tester) async {
    await openReport(tester, 'post', 'p1');
    await reveal(tester, find.text('Submit report'));
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton).first).onPressed,
      isNull,
    );
    await tester.tap(find.text('Spam'));
    await tester.pumpAndSettle();
    await reveal(tester, find.text('Submit report'));
    expect(
      tester.widget<FilledButton>(find.byType(FilledButton).first).onPressed,
      isNotNull,
    );
  });

  testWidgets('a report is sent with the reason and details, then closes', (
    tester,
  ) async {
    final repository = FakeReportRepository(latency: Duration.zero);
    await openReport(tester, 'comment', 'c9', repository: repository);
    await tester.tap(find.text('Harassment'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), '  rude words  ');
    await reveal(tester, find.text('Submit report'));
    await tester.tap(find.text('Submit report'));
    await tester.pumpAndSettle();
    expect(repository.last?.target, ReportTarget.comment);
    expect(repository.last?.id, 'c9');
    expect(repository.last?.reason, ReportReason.harassment);
    expect(repository.last?.details, 'rude words');
    expect(find.text('Report'.toUpperCase()), findsNothing);
  });

  testWidgets('an item reported before shows the already-reported note', (
    tester,
  ) async {
    await openReport(
      tester,
      'post',
      'p1',
      repository: FakeReportRepository(
        latency: Duration.zero,
        alreadyReported: {'p1'},
      ),
    );
    await tester.tap(find.text('Spam'));
    await tester.pumpAndSettle();
    await reveal(tester, find.text('Submit report'));
    await tester.tap(find.text('Submit report'));
    await tester.pumpAndSettle();
    expect(
      find.text('You already reported this. Staff will review it.'),
      findsOneWidget,
    );
  });

  testWidgets('a failed send shows the error and keeps the form', (
    tester,
  ) async {
    await openReport(
      tester,
      'story',
      's1',
      repository: FakeReportRepository(latency: Duration.zero, fail: true),
    );
    await tester.tap(find.text('Other'));
    await tester.pumpAndSettle();
    await reveal(tester, find.text('Submit report'));
    await tester.tap(find.text('Submit report'));
    await tester.pumpAndSettle();
    expect(find.text('Could not send your report. Try again.'), findsOneWidget);
    expect(find.text('Submit report'), findsOneWidget);
  });

  testWidgets('an unknown type shows a clear message', (tester) async {
    await openReport(tester, 'video', 'v1');
    expect(find.text('Nothing to report'), findsOneWidget);
  });

  testWidgets('another member message can be reported from the channel', (
    tester,
  ) async {
    final container = ProviderContainer(
      overrides: [
        channelRepositoryProvider.overrideWithValue(FakeChannelRepository()),
        chatsRepositoryProvider.overrideWithValue(
          FakeChatsRepository(latency: Duration.zero),
        ),
        reportRepositoryProvider.overrideWithValue(
          FakeReportRepository(latency: Duration.zero),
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
    container.read(routerProvider).go(AppRoutes.generalChannel);
    await tester.pumpAndSettle();
    expect(find.byTooltip('Report message'), findsWidgets);
    await tester.tap(find.byTooltip('Report message').first);
    await tester.pumpAndSettle();
    expect(find.text('Why are you reporting this?'), findsOneWidget);
  });

  testWidgets('the Arabic form is right-to-left and does not overflow', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(360, 740);
    addTearDown(tester.view.reset);
    await openReport(tester, 'post', 'p1', language: 'ar');
    expect(find.text('لماذا تبلّغ عن هذا؟'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('لماذا تبلّغ عن هذا؟'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
