import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/push/push_registration.dart';
import 'package:gymhive/app/push/push_token_source.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/assistant/assistant_providers.dart';
import 'package:gymhive/features/report/report_providers.dart';
import 'package:gymhive/features/settings/settings_providers.dart';
import 'package:material_ui/material_ui.dart';

/// What a release build does with the screens that have no real server yet:
/// the tests switch the availability providers off, as `kDebugMode` does in a
/// release build, and read no repository at all (reading one would throw).
class _Tokens implements PushTokenSource {
  int prompts = 0;

  @override
  Future<bool> requestPermission() async {
    prompts++;
    return true;
  }

  @override
  Future<String?> token() async => 'token-aaaaaa111111';

  @override
  Stream<String> get onTokenRefresh => const Stream.empty();

  @override
  Future<void> deleteToken() async {}
}

void main() {
  Future<void> open(WidgetTester tester, String route, String language) async {
    final container = ProviderContainer(
      overrides: [
        reportAvailableProvider.overrideWithValue(false),
        settingsAvailableProvider.overrideWithValue(false),
        assistantAvailableProvider.overrideWithValue(false),
      ],
    );
    addTearDown(container.dispose);
    container.read(localeProvider.notifier).select(Locale(language));
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: const GymhiveApp(),
      ),
    );
    await tester.pumpAndSettle();
    container.read(routerProvider).push(route);
    await tester.pumpAndSettle();
  }

  final routes = {
    'report content': AppRoutes.reportContent(type: 'post', targetId: 'p1'),
    'account settings': AppRoutes.security,
    'assistant': AppRoutes.assistant,
    'assistant sources': AppRoutes.assistantSources('c1', messageId: 'm1'),
    'ask staff': AppRoutes.assistantEscalation('c1', messageId: 'm1'),
  };
  for (final MapEntry(:key, :value) in routes.entries) {
    testWidgets('$key shows coming soon in a release build', (tester) async {
      await open(tester, value, 'en');
      expect(find.text('Coming soon'), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  }

  testWidgets('the Arabic coming soon state does not overflow', (tester) async {
    await open(tester, AppRoutes.assistant, 'ar');
    expect(tester.takeException(), isNull);
    expect(find.text('قريبًا'), findsOneWidget);
  });

  test('push registration does nothing in a release build', () async {
    final tokens = _Tokens();
    final container = ProviderContainer(
      overrides: [
        pushRegistrationEnabledProvider.overrideWithValue(false),
        pushTokenSourceProvider.overrideWithValue(tokens),
      ],
    );
    addTearDown(container.dispose);
    container
        .read(sessionProvider.notifier)
        .set(
          const SessionState(
            signedIn: true,
            membershipStatus: MembershipStatus.active,
          ),
        );
    final registration = container.read(pushRegistrationProvider);
    await registration.register();
    await registration.unregister();
    await Future<void>.delayed(Duration.zero);

    expect(tokens.prompts, 0);
  });
}
