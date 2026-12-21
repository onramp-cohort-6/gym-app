import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:gymhive/features/profile/profile_repository.dart';
import 'package:gymhive/features/profile/profile_validators.dart';
import 'package:material_ui/material_ui.dart';

class _Failing extends FakeProfileRepository {
  _Failing() : super(latency: Duration.zero);

  @override
  Future<MyProfile> myProfile() => throw StateError('offline');
}

Future<void> openRoute(
  WidgetTester tester,
  String route, {
  ProfileRepository? repository,
  String language = 'en',
}) async {
  final container = ProviderContainer(
    overrides: [
      profileRepositoryProvider.overrideWithValue(
        repository ?? FakeProfileRepository(latency: Duration.zero),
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
  if (route != AppRoutes.profile) {
    container.read(routerProvider).push(route);
    await tester.pumpAndSettle();
  }
}

void main() {
  group('date of birth', () {
    test('accepts a real past date', () {
      expect(isValidDateOfBirth('15061990'), isTrue);
    });
    test('refuses nonsense', () {
      expect(isValidDateOfBirth('31022000'), isFalse);
      expect(isValidDateOfBirth('1506199'), isFalse);
      expect(isValidDateOfBirth('15062999'), isFalse);
    });
  });

  group('profile tab', () {
    testWidgets('shows the member, the streaks and the shortcuts', (
      tester,
    ) async {
      await openRoute(tester, AppRoutes.profile);
      expect(find.text('Alex Kareem'), findsOneWidget);
      expect(find.text('@alex.lifts'), findsOneWidget);
      expect(find.text('Current streak'), findsOneWidget);
      expect(find.text('4 weeks'), findsOneWidget);
      expect(find.text('Best streak'), findsOneWidget);
      expect(find.text('9 weeks'), findsOneWidget);
      await tester.scrollUntilVisible(
        find.text('Privacy and preferences'),
        200,
        scrollable: find.byType(Scrollable).last,
      );
      expect(find.text('Privacy and preferences'), findsOneWidget);
    });

    testWidgets('a failed load shows the error view', (tester) async {
      await openRoute(tester, AppRoutes.profile, repository: _Failing());
      expect(find.text('Alex Kareem'), findsNothing);
      expect(find.byType(FilledButton), findsOneWidget);
    });

    testWidgets('Edit profile opens the form with the current values', (
      tester,
    ) async {
      await openRoute(tester, AppRoutes.profile);
      await tester.tap(find.text('Edit profile'));
      await tester.pumpAndSettle();
      expect(find.text('EDIT PROFILE'), findsOneWidget);
      expect(find.text('Alex'), findsOneWidget);
    });
  });

  group('edit profile', () {
    testWidgets('an empty first name is refused', (tester) async {
      await openRoute(tester, AppRoutes.editProfile);
      await tester.enterText(find.widgetWithText(TextFormField, 'Alex'), '');
      await tester.ensureVisible(find.text('Save changes'));
      await tester.tap(find.text('Save changes'));
      await tester.pumpAndSettle();
      expect(find.text('This field is required.'), findsOneWidget);
      expect(find.text('EDIT PROFILE'), findsOneWidget);
    });

    testWidgets('a bad date of birth is refused', (tester) async {
      await openRoute(tester, AppRoutes.editProfile);
      await tester.enterText(find.byType(TextFormField).at(4), '31022000');
      await tester.ensureVisible(find.text('Save changes'));
      await tester.tap(find.text('Save changes'));
      await tester.pumpAndSettle();
      expect(find.text('Enter a real date as DDMMYYYY.'), findsOneWidget);
    });

    testWidgets('saving shows the new name on the profile', (tester) async {
      await openRoute(tester, AppRoutes.profile);
      await tester.tap(find.text('Edit profile'));
      await tester.pumpAndSettle();
      await tester.enterText(find.widgetWithText(TextFormField, 'Alex'), 'Sam');
      await tester.ensureVisible(find.text('Beginner'));
      await tester.tap(find.text('Beginner'));
      await tester.ensureVisible(find.text('Mon'));
      await tester.tap(find.text('Mon'));
      await tester.pumpAndSettle();
      await tester.ensureVisible(find.text('Save changes'));
      await tester.tap(find.text('Save changes'));
      await tester.pumpAndSettle();
      expect(find.text('Profile saved.'), findsOneWidget);
      expect(find.text('Sam Kareem'), findsOneWidget);
    });

    testWidgets('a failed save shows the banner and stays', (tester) async {
      await openRoute(tester, AppRoutes.editProfile);
      await tester.enterText(
        find.widgetWithText(TextFormField, 'Alex'),
        'Fail',
      );
      await tester.ensureVisible(find.text('Save changes'));
      await tester.tap(find.text('Save changes'));
      await tester.pumpAndSettle();
      expect(
        find.text('Could not save your profile. Try again.'),
        findsOneWidget,
      );
      expect(find.text('EDIT PROFILE'), findsOneWidget);
    });
  });

  group('privacy and preferences', () {
    testWidgets('has the four switches and no direct messages switch', (
      tester,
    ) async {
      await openRoute(tester, AppRoutes.privacy);
      expect(find.byType(Switch), findsNWidgets(4));
      expect(find.text('Show me on the leaderboard'), findsOneWidget);
      expect(find.text('Push notifications'), findsOneWidget);
      expect(find.textContaining('Direct messages'), findsNothing);
    });

    testWidgets('saving a switch persists it', (tester) async {
      await openRoute(tester, AppRoutes.privacy);
      await tester.tap(find.text('Looking for a training partner'));
      await tester.pumpAndSettle();
      await tester.ensureVisible(find.text('Save preferences'));
      await tester.tap(find.text('Save preferences'));
      await tester.pumpAndSettle();
      expect(find.text('Preferences saved.'), findsOneWidget);
    });

    testWidgets('a failed load shows the error view', (tester) async {
      await openRoute(tester, AppRoutes.privacy, repository: _Failing());
      expect(find.byType(Switch), findsNothing);
      expect(find.byType(FilledButton), findsOneWidget);
    });
  });

  testWidgets('the Arabic profile is right-to-left and does not overflow', (
    tester,
  ) async {
    await openRoute(tester, AppRoutes.profile, language: 'ar');
    expect(find.text('السلسلة الحالية'), findsOneWidget);
    expect(find.text('4 أسابيع'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('السلسلة الحالية'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets('the Arabic edit form does not overflow', (tester) async {
    await openRoute(tester, AppRoutes.editProfile, language: 'ar');
    expect(tester.takeException(), isNull);
  });
}
