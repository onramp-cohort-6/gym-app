import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:gymhive/infrastructure/api/core/api_dates.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

const _row = {
  'userId': 'u1',
  'displayName': 'Marcus Vance',
  'avatarUrl': null,
  'goals': null,
  'experienceLevel': null,
  'preferredTimes': <Object?>[],
  'requestState': 'None',
  'canRequestFrom': null,
};

const _created = {
  'id': 'r1',
  'status': 'Pending',
  'expiresAt': '28122026 08:00:00',
};

ResponseBody _search() => jsonBody(
  200,
  ok({
    'items': [_row],
    'nextCursor': null,
  }),
);

/// Opens the list, then the sheet for its only member.
Future<(ProviderContainer, FakeHttpAdapter)> _openSheet(
  WidgetTester tester, {
  ResponseBody Function()? send,
  String locale = 'en',
}) async {
  tester.view.physicalSize = const Size(400, 1400);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final adapter = FakeHttpAdapter(
    // A GET on the same path reads the requests for the list's count.
    (request) =>
        request.path == '/api/v1/partner-requests' && request.method == 'POST'
        ? (send?.call() ?? jsonBody(200, ok(_created)))
        : _search(),
  );
  final container = ProviderContainer(
    overrides: [
      dioProvider.overrideWithValue(
        createApiDio(
          baseUrl: 'http://api.test',
          tokens: InMemoryTokenProvider(),
          language: () => locale,
          adapter: adapter,
        ),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(locale));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.partners);
  await tester.pumpAndSettle();
  await tester.tap(
    find.text(locale == 'ar' ? 'لنتمرّن معًا' : 'Train together'),
  );
  await tester.pumpAndSettle();
  return (container, adapter);
}

Map<String, Object?> _sent(FakeHttpAdapter adapter) {
  final data = adapter.requests
      .singleWhere(
        (RequestOptions r) =>
            r.path == '/api/v1/partner-requests' && r.method == 'POST',
      )
      .data;
  return (data is String ? jsonDecode(data) : jsonDecode(jsonEncode(data)))
      as Map<String, Object?>;
}

void main() {
  testWidgets('opens over the list with the member name', (tester) async {
    await _openSheet(tester);

    expect(find.byType(BottomSheet), findsOneWidget);
    expect(find.text('Request to Marcus Vance'), findsOneWidget);
    // The list stays underneath.
    expect(find.text('Marcus Vance'), findsOneWidget);
  });

  testWidgets('sends with own times and marks the member as asked', (
    tester,
  ) async {
    final (container, adapter) = await _openSheet(tester);

    await tester.enterText(find.byType(TextFormField).last, '  Leg day?  ');
    await tester.tap(find.text('Send request'));
    await tester.pumpAndSettle();

    expect(_sent(adapter), {
      'targetUserId': 'u1',
      'suggestedTime': null,
      'message': 'Leg day?',
    });
    expect(find.byType(BottomSheet), findsNothing);
    expect(find.text('Request sent'), findsOneWidget);
    expect(find.textContaining('It expires on Dec 28'), findsOneWidget);
    expect(container.read(routerProvider).state.uri.path, AppRoutes.partners);
  });

  testWidgets('a suggested time needs a date and time, then is sent in UTC', (
    tester,
  ) async {
    final (_, adapter) = await _openSheet(tester);
    await tester.tap(find.text('Suggest a time'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Send request'));
    await tester.pumpAndSettle();
    expect(find.text('Choose a date and a time.'), findsOneWidget);

    await tester.tap(find.text('Choose date'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('OK'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Choose time'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('OK'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Send request'));
    await tester.pumpAndSettle();

    // Both pickers start on tomorrow at 18:00.
    final now = DateTime.now();
    expect(
      _sent(adapter)['suggestedTime'],
      formatApiTimestamp(DateTime(now.year, now.month, now.day + 1, 18)),
    );
  });

  for (final (code, text) in [
    ('Partner.RequestPending', 'There is already a pending request'),
    ('Partner.DeclineWaitActive', 'You need to wait'),
    ('Partner.AlreadyPartners', 'You are already training partners'),
    ('Partner.NotLooking', 'no longer looking'),
    ('Other.Problem', 'Could not send the request'),
  ]) {
    testWidgets('$code keeps the sheet and says why', (tester) async {
      await _openSheet(
        tester,
        send: () => jsonBody(409, {'status': false, 'code': code}),
      );

      await tester.tap(find.text('Send request'));
      await tester.pumpAndSettle();

      expect(find.byType(BottomSheet), findsOneWidget);
      expect(find.textContaining(text), findsOneWidget);
    });
  }

  testWidgets('works in Arabic', (tester) async {
    await _openSheet(tester, locale: 'ar');

    expect(find.byType(BottomSheet), findsOneWidget);
    expect(find.text('إرسال الطلب'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  for (final locale in ['en', 'ar']) {
    testWidgets('fits a small phone with large text in $locale', (
      tester,
    ) async {
      await _openSheet(tester, locale: locale);
      tester.view.physicalSize = const Size(320, 640);
      tester.platformDispatcher.textScaleFactorTestValue = 1.5;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await tester.pumpAndSettle();

      expect(find.byType(BottomSheet), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  }
}
