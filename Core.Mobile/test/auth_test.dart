import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/auth/auth_providers.dart';
import 'package:gymhive/features/auth/auth_repository.dart';
import 'package:gymhive/features/auth/sections/date_field.dart';
import 'package:material_ui/material_ui.dart';

/// Pumps the app signed out, with an instant fake repository.
Future<ProviderContainer> pumpSignedOut(
  WidgetTester tester, {
  String language = 'en',
  AuthRepository repository = const FakeAuthRepository(latency: Duration.zero),
}) async {
  final container = ProviderContainer(
    overrides: [authRepositoryProvider.overrideWithValue(repository)],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  container
      .read(sessionProvider.notifier)
      .set(
        const SessionState(
          signedIn: false,
          membershipStatus: MembershipStatus.none,
        ),
      );
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  return container;
}

Finder field(int index) => find.byType(TextFormField).at(index);

Future<void> tapText(WidgetTester tester, String text) async {
  final finder = find.text(text);
  await tester.ensureVisible(finder.first);
  await tester.tap(finder.first);
  await tester.pumpAndSettle();
}

class _FailingRepository extends FakeAuthRepository {
  const _FailingRepository() : super(latency: Duration.zero);

  @override
  Future<void> requestPasswordReset(String email) =>
      throw StateError('no network');
}

void main() {
  testWidgets('a signed-out member lands on Welcome', (tester) async {
    await pumpSignedOut(tester);
    expect(find.text('Train with your club'), findsOneWidget);
    expect(find.text('Create account'), findsOneWidget);
    expect(find.text('Sign in'), findsOneWidget);
  });

  testWidgets('Welcome switches the language to Arabic and back', (
    tester,
  ) async {
    final container = await pumpSignedOut(tester);
    await tapText(tester, 'العربية');
    expect(container.read(localeProvider), const Locale('ar'));
    expect(find.text('تدرّب مع ناديك'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('تدرّب مع ناديك'))),
      TextDirection.rtl,
    );
    await tapText(tester, 'English');
    expect(find.text('Train with your club'), findsOneWidget);
  });

  group('sign in', () {
    testWidgets('empty fields show the required message', (tester) async {
      await pumpSignedOut(tester);
      await tapText(tester, 'Sign in');
      await tapText(tester, 'Sign in');
      expect(find.text('This field is required.'), findsNWidgets(2));
    });

    testWidgets('a wrong password shows the error banner', (tester) async {
      final container = await pumpSignedOut(tester);
      await tapText(tester, 'Sign in');
      await tester.enterText(field(0), 'alex');
      await tester.enterText(field(1), 'wrong-password');
      await tester.tap(find.widgetWithText(FilledButton, 'Sign in'));
      await tester.pumpAndSettle();
      expect(find.textContaining('Incorrect email, username'), findsOneWidget);
      expect(container.read(sessionProvider).signedIn, isFalse);
    });

    testWidgets('a correct sign-in opens Home', (tester) async {
      final container = await pumpSignedOut(tester);
      await tapText(tester, 'Sign in');
      await tester.enterText(field(0), 'alex@example.com');
      await tester.enterText(field(1), 'a-long-enough-password');
      await tester.tap(find.widgetWithText(FilledButton, 'Sign in'));
      await tester.pumpAndSettle();
      expect(container.read(sessionProvider).signedIn, isTrue);
      expect(find.byType(NavigationBar), findsOneWidget);
    });

    testWidgets('the button shows a spinner while it works', (tester) async {
      await pumpSignedOut(
        tester,
        repository: const FakeAuthRepository(
          latency: Duration(milliseconds: 500),
        ),
      );
      await tapText(tester, 'Sign in');
      await tester.enterText(field(0), 'alex');
      await tester.enterText(field(1), 'a-long-enough-password');
      await tester.tap(find.widgetWithText(FilledButton, 'Sign in'));
      await tester.pump(const Duration(milliseconds: 100));
      expect(find.byType(CircularProgressIndicator), findsOneWidget);
      await tester.pumpAndSettle();
    });

    testWidgets('the Arabic page is right-to-left and does not overflow', (
      tester,
    ) async {
      await pumpSignedOut(tester, language: 'ar');
      await tapText(tester, 'تسجيل الدخول');
      expect(find.text('نسيت كلمة المرور؟'), findsOneWidget);
      expect(
        Directionality.of(tester.element(find.text('نسيت كلمة المرور؟'))),
        TextDirection.rtl,
      );
      expect(tester.takeException(), isNull);
    });
  });

  group('create account', () {
    Future<void> fill(WidgetTester tester, {String username = 'alex'}) async {
      await tester.enterText(field(0), 'Alex');
      await tester.enterText(field(1), 'Kareem');
      await tester.enterText(field(2), 'alex@example.com');
      await tester.enterText(field(3), username);
      await tester.enterText(field(4), 'a-long-enough-password');
      await tester.ensureVisible(find.byType(DateField));
      await tester.tap(find.byType(DateField));
      await tester.pumpAndSettle();
      await tester.tap(find.text('OK'));
      await tester.pumpAndSettle();
    }

    testWidgets('the date of birth is picked, not typed', (tester) async {
      await pumpSignedOut(tester);
      await tapText(tester, 'Create account');
      await tester.ensureVisible(find.byType(DateField));
      expect(find.text('Select your date of birth'), findsOneWidget);
      await tester.tap(find.byType(DateField));
      await tester.pumpAndSettle();
      expect(find.byType(DatePickerDialog), findsOneWidget);
      await tester.tap(find.text('OK'));
      await tester.pumpAndSettle();
      // The picker opens on 1 January, 25 years ago.
      expect(
        find.text('January 1, ${DateTime.now().year - 25}'),
        findsOneWidget,
      );
    });

    testWidgets('a missing date of birth stops the form', (tester) async {
      await pumpSignedOut(tester);
      await tapText(tester, 'Create account');
      await tester.ensureVisible(find.byType(FilledButton).last);
      await tester.tap(find.byType(FilledButton).last);
      await tester.pumpAndSettle();
      expect(find.text('This field is required.'), findsWidgets);
    });

    testWidgets('a missing gender stops the form', (tester) async {
      await pumpSignedOut(tester);
      await tapText(tester, 'Create account');
      await fill(tester);
      await tester.ensureVisible(find.byType(FilledButton).last);
      await tester.tap(find.byType(FilledButton).last);
      await tester.pumpAndSettle();
      expect(find.text('Choose a gender.'), findsOneWidget);
    });

    testWidgets('a taken username shows the error banner', (tester) async {
      await pumpSignedOut(tester);
      await tapText(tester, 'Create account');
      await fill(tester, username: 'taken');
      await tapText(tester, 'Male');
      await tester.ensureVisible(find.byType(FilledButton).last);
      await tester.tap(find.byType(FilledButton).last);
      await tester.pumpAndSettle();
      expect(find.text('This username is taken. Try another one.'), findsOne);
    });

    testWidgets('a valid form creates the account and asks for a gym', (
      tester,
    ) async {
      final container = await pumpSignedOut(tester);
      await tapText(tester, 'Create account');
      await fill(tester);
      await tapText(tester, 'Female');
      await tester.ensureVisible(find.byType(FilledButton).last);
      await tester.tap(find.byType(FilledButton).last);
      await tester.pumpAndSettle();
      final session = container.read(sessionProvider);
      expect(session.signedIn, isTrue);
      expect(session.membershipStatus, MembershipStatus.none);
      expect(find.text('JOIN A GYM'), findsOneWidget);
    });
  });

  group('forgot password', () {
    Future<void> open(WidgetTester tester) async {
      await tapText(tester, 'Sign in');
      await tapText(tester, 'Forgot password?');
    }

    testWidgets('a bad email is refused before any call', (tester) async {
      await pumpSignedOut(tester);
      await open(tester);
      await tester.enterText(field(0), 'not-an-email');
      await tapText(tester, 'Send reset instructions');
      expect(find.text('Enter a valid email address.'), findsOneWidget);
    });

    testWidgets('success shows the inbox message and goes back to sign in', (
      tester,
    ) async {
      await pumpSignedOut(tester);
      await open(tester);
      await tester.enterText(field(0), 'alex@example.com');
      await tapText(tester, 'Send reset instructions');
      expect(find.text('Check your inbox'), findsOneWidget);
      expect(find.textContaining('alex@example.com'), findsOneWidget);
      await tapText(tester, 'Back to sign in');
      expect(find.text('Forgot password?'), findsOneWidget);
    });

    testWidgets('a failed call shows the network error', (tester) async {
      await pumpSignedOut(tester, repository: const _FailingRepository());
      await open(tester);
      await tester.enterText(field(0), 'alex@example.com');
      await tapText(tester, 'Send reset instructions');
      expect(find.textContaining('Could not reach the server'), findsOneWidget);
    });
  });
}
