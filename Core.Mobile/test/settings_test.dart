import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/settings/settings_models.dart';
import 'package:gymhive/features/settings/settings_providers.dart';
import 'package:gymhive/features/settings/settings_repository.dart';
import 'package:gymhive/features/settings/settings_validators.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_settings_repository.dart';

final _now = DateTime(2030, 1, 10, 12);

class _Failing extends FakeSettingsRepository {
  _Failing({this.failSessions = false, this.failRevoke = false})
    : super(latency: Duration.zero, now: _now);
  final bool failSessions;
  final bool failRevoke;

  @override
  Future<List<SessionInfo>> sessions() =>
      failSessions ? throw StateError('offline') : super.sessions();

  @override
  Future<void> revokeSession(String sessionId) =>
      failRevoke ? throw StateError('offline') : super.revokeSession(sessionId);
}

class _Refusing extends FakeSettingsRepository {
  _Refusing() : super(latency: Duration.zero, now: _now);

  @override
  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) => throw const PasswordException(
    PasswordFailure.refused,
    rules: {PasswordRule.special, PasswordRule.uppercase},
  );
}

Future<ProviderContainer> openAt(
  WidgetTester tester,
  String route, {
  SettingsRepository? repository,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      settingsRepositoryProvider.overrideWithValue(
        repository ?? FakeSettingsRepository(latency: Duration.zero, now: _now),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  container.read(routerProvider).go(AppRoutes.profile);
  await tester.pumpAndSettle();
  container.read(routerProvider).push(route);
  await tester.pumpAndSettle();
  return container;
}

/// Scrolls to the sessions list, where several Revoke buttons are built.
Future<void> scrollToSessions(WidgetTester tester) async {
  await tester.scrollUntilVisible(
    find.text('This device'),
    200,
    scrollable: find.byType(Scrollable).first,
  );
}

/// Scrolls the page until [finder] is built, then brings it on screen.
Future<void> reveal(WidgetTester tester, Finder finder) async {
  if (finder.evaluate().isEmpty) {
    await tester.scrollUntilVisible(
      finder,
      200,
      scrollable: find.byType(Scrollable).first,
    );
  }
  await tester.ensureVisible(finder.first);
  await tester.pumpAndSettle();
}

Future<void> tapVisible(WidgetTester tester, Finder finder) async {
  await reveal(tester, finder);
  await tester.pumpAndSettle();
  await tester.tap(finder.first);
  await tester.pumpAndSettle();
}

void main() {
  group('settings hub', () {
    testWidgets('lists the account, preference and gym rows', (tester) async {
      await openAt(tester, AppRoutes.settings);
      expect(find.text('SETTINGS'), findsOneWidget);
      for (final text in [
        'Edit profile',
        'Account and security',
        'App language',
        'Switch gym',
        'Leave gym',
        'Sign out',
      ]) {
        await reveal(tester, find.text(text));
        expect(find.text(text), findsOneWidget, reason: text);
      }
    });

    testWidgets('the language sheet switches the whole app to Arabic', (
      tester,
    ) async {
      await openAt(tester, AppRoutes.settings);
      await tester.tap(find.text('App language'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('العربية'));
      await tester.pumpAndSettle();
      expect(find.text('لغة التطبيق'), findsOneWidget);
      expect(
        Directionality.of(tester.element(find.text('لغة التطبيق'))),
        TextDirection.rtl,
      );
    });

    testWidgets('Sign out asks first, then returns to Welcome', (tester) async {
      final container = await openAt(tester, AppRoutes.settings);
      await tapVisible(tester, find.text('Sign out'));
      expect(find.text('Sign out?'), findsOneWidget);
      await tester.tap(find.text('Cancel'));
      await tester.pumpAndSettle();
      expect(container.read(sessionProvider).signedIn, isTrue);

      await tapVisible(tester, find.text('Sign out'));
      await tester.tap(find.widgetWithText(FilledButton, 'Sign out').last);
      await tester.pumpAndSettle();
      expect(container.read(sessionProvider).signedIn, isFalse);
      expect(
        find.textContaining('Connect with your local gym'),
        findsOneWidget,
      );
    });
  });

  group('account and security', () {
    testWidgets('shows the account and the sessions', (tester) async {
      await openAt(tester, AppRoutes.security);
      expect(find.text('alex.kareem@example.com'), findsOneWidget);
      expect(find.text('Alex Kareem'), findsOneWidget);
      await reveal(tester, find.text('This device'));
      expect(find.text('This device'), findsOneWidget);
      expect(find.text('Active now'), findsOneWidget);
      expect(find.text('Revoke'), findsNWidgets(2));
      expect(find.text('Unusual activity'), findsOneWidget);
    });

    testWidgets('revoking a session asks first, then removes it', (
      tester,
    ) async {
      await openAt(tester, AppRoutes.security);
      await scrollToSessions(tester);
      await tapVisible(tester, find.text('Revoke'));
      expect(find.text('Revoke this session?'), findsOneWidget);
      await tester.tap(find.widgetWithText(FilledButton, 'Revoke').last);
      await tester.pumpAndSettle();
      expect(find.text('Session revoked.'), findsOneWidget);
      expect(find.text('Revoke'), findsOneWidget);
    });

    testWidgets('a failed revoke shows the error', (tester) async {
      await openAt(
        tester,
        AppRoutes.security,
        repository: _Failing(failRevoke: true),
      );
      await scrollToSessions(tester);
      await tapVisible(tester, find.text('Revoke'));
      await tester.tap(find.widgetWithText(FilledButton, 'Revoke').last);
      await tester.pumpAndSettle();
      expect(
        find.text('Could not revoke the session. The list was refreshed.'),
        findsOneWidget,
      );
    });

    testWidgets('a failed sessions load shows Try again', (tester) async {
      await openAt(
        tester,
        AppRoutes.security,
        repository: _Failing(failSessions: true),
      );
      await reveal(tester, find.text('Try again'));
      expect(find.text('Try again'), findsOneWidget);
    });

    testWidgets('the password form checks every field', (tester) async {
      await openAt(tester, AppRoutes.security);
      await tapVisible(tester, find.text('Update password'));
      expect(find.text('This field is required.'), findsNWidgets(3));

      final fields = find.byType(TextFormField);
      await tester.enterText(fields.at(1), 'short');
      await tester.enterText(fields.at(0), 'old-password-1234');
      await tapVisible(tester, find.text('Update password'));
      expect(find.text('Use at least 12 characters.'), findsOneWidget);

      await tester.enterText(fields.at(1), 'old-password-1234');
      await tapVisible(tester, find.text('Update password'));
      expect(
        find.text('Choose a password different from the current one.'),
        findsOneWidget,
      );

      await tester.enterText(fields.at(1), 'new-password-5678');
      await tester.enterText(fields.at(2), 'other-password-5678');
      await tapVisible(tester, find.text('Update password'));
      expect(find.text('The passwords do not match.'), findsOneWidget);
    });

    testWidgets('a wrong current password is shown under the field', (
      tester,
    ) async {
      await openAt(tester, AppRoutes.security);
      final fields = find.byType(TextFormField);
      await tester.enterText(fields.at(0), 'wrong-password');
      await tester.enterText(fields.at(1), 'new-password-5678');
      await tester.enterText(fields.at(2), 'new-password-5678');
      await tapVisible(tester, find.text('Update password'));
      expect(find.text('Your current password is not right.'), findsOneWidget);
    });

    testWidgets('a password the server refuses lists its rules', (
      tester,
    ) async {
      await openAt(tester, AppRoutes.security, repository: _Refusing());
      final fields = find.byType(TextFormField);
      await tester.enterText(fields.at(0), 'old-password-1234');
      await tester.enterText(fields.at(1), 'new-password-5678');
      await tester.enterText(fields.at(2), 'new-password-5678');
      await tapVisible(tester, find.text('Update password'));
      expect(
        find.text('Add an uppercase letter.\nAdd a symbol, such as ! or #.'),
        findsOneWidget,
      );
    });

    testWidgets('a valid change shows the success message', (tester) async {
      final repository = FakeSettingsRepository(
        latency: Duration.zero,
        now: _now,
      );
      await openAt(tester, AppRoutes.security, repository: repository);
      final fields = find.byType(TextFormField);
      await tester.enterText(fields.at(0), 'old-password-1234');
      await tester.enterText(fields.at(1), 'new-password-5678');
      await tester.enterText(fields.at(2), 'new-password-5678');
      await tapVisible(tester, find.text('Update password'));
      expect(find.text('Password updated.'), findsOneWidget);
      expect(repository.lastNewPassword, 'new-password-5678');
    });

    testWidgets('the Arabic page is right-to-left and does not overflow', (
      tester,
    ) async {
      tester.view.devicePixelRatio = 1;
      tester.view.physicalSize = const Size(360, 740);
      addTearDown(tester.view.reset);
      await openAt(tester, AppRoutes.security, language: 'ar');
      expect(find.text('حساب GYMHIVE العام'), findsOneWidget);
      expect(
        Directionality.of(tester.element(find.text('حساب GYMHIVE العام'))),
        TextDirection.rtl,
      );
      expect(tester.takeException(), isNull);
    });
  });

  test('device kinds are read from the user agent', () {
    expect(deviceKindOf('Mozilla/5.0 (Linux; Android 15)'), DeviceKind.android);
    expect(deviceKindOf('Mozilla/5.0 (iPhone; CPU iPhone OS)'), DeviceKind.ios);
    expect(deviceKindOf('Windows NT 10.0'), DeviceKind.windows);
    expect(deviceKindOf(null), DeviceKind.unknown);
  });
}
