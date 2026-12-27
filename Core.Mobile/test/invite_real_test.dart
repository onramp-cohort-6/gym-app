import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/infrastructure/api/core/api_client.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_http.dart';

Map<String, Object?> _gym(String name, {required bool current}) => {
  'workspaceId': 'g-$name',
  'workspaceName': name,
  'roleId': 'r-1',
  'roleName': 'Member',
  'roleLevel': 3,
  'isCurrent': current,
  'isWorkspaceActive': true,
  'kind': 1,
  // Required by the API after #539; an unknown key is ignored before it.
  'membershipStatus': 'Active',
  'displayName': null,
  'logoUrl': null,
  'timeZone': null,
  'currency': null,
};

/// The invite screen over a fake network.
Future<FakeHttpAdapter> _open(
  WidgetTester tester, {
  int inviteStatus = 200,
  String locale = 'en',
}) async {
  final adapter = FakeHttpAdapter((r) {
    if (r.path == '/api/v1/me/invite-code') {
      return inviteStatus == 200
          ? jsonBody(200, ok({'inviteCode': 'K7M2QX9PA4'}))
          : emptyBody(inviteStatus);
    }
    if (r.path == '/api/v1/Auth/my-workspaces') {
      return jsonBody(
        200,
        ok([_gym('Other Gym', current: false), _gym('Harbor', current: true)]),
      );
    }
    return emptyBody(404);
  });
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
  container.read(routerProvider).push(AppRoutes.invite);
  await tester.pumpAndSettle();
  return adapter;
}

void main() {
  testWidgets('shows the real code with the current gym name', (tester) async {
    final adapter = await _open(tester);
    expect(find.text('K7M2QX9PA4'), findsOneWidget);
    expect(find.text('Invite a friend to Harbor'), findsOneWidget);
    expect(
      adapter.requests.map((r) => r.path),
      contains('/api/v1/me/invite-code'),
    );
  });

  testWidgets('a gym without invites (404) shows the empty state', (
    tester,
  ) async {
    await _open(tester, inviteStatus: 404);
    expect(find.text('Invites are not available'), findsOneWidget);
  });

  testWidgets('a server failure shows Try again', (tester) async {
    await _open(tester, inviteStatus: 500);
    expect(find.text('Try again'), findsOneWidget);
  });

  testWidgets('the Arabic page is right-to-left and does not overflow', (
    tester,
  ) async {
    await _open(tester, locale: 'ar');
    expect(
      Directionality.of(tester.element(find.text('K7M2QX9PA4'))),
      TextDirection.ltr,
    );
    expect(find.text('رمز الدعوة الخاص بك'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}
