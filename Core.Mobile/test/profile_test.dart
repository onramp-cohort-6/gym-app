import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:gymhive/features/profile/profile_repository.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_profile_repository.dart';

class _Failing extends FakeProfileRepository {
  _Failing() : super(latency: Duration.zero);

  @override
  Future<MyProfile> myProfile() => throw StateError('offline');
}

class _Saved extends FakeProfileRepository {
  _Saved(this.dateOfBirth) : super(latency: Duration.zero);

  final String dateOfBirth;
  ProfileUpdate? saved;

  @override
  Future<MyProfile> myProfile() async =>
      (await super.myProfile()).copyWith(dateOfBirth: dateOfBirth);

  @override
  Future<void> updateProfile(ProfileUpdate update) async => saved = update;
}

class _NoStreak extends FakeProfileRepository {
  _NoStreak() : super(latency: Duration.zero);

  @override
  Future<MyProfile> myProfile() async => const MyProfile(
    firstName: 'Alex',
    lastName: 'Kareem',
    username: 'alex.lifts',
    levelName: 'Level 4',
    currentStreakWeeks: null,
    bestStreakWeeks: null,
    lookingForPartner: false,
    showOnLeaderboard: true,
    pushEnabled: true,
    inAppEnabled: true,
  );
}

class _Recorded extends FakeProfileRepository {
  _Recorded() : super(latency: Duration.zero);

  Preferences? saved;

  @override
  Future<void> updatePreferences(Preferences preferences) async =>
      saved = preferences;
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

    testWidgets('no streak card when the streak cannot be read', (
      tester,
    ) async {
      await openRoute(tester, AppRoutes.profile, repository: _NoStreak());
      expect(find.text('Alex Kareem'), findsOneWidget);
      expect(find.text('Current streak'), findsNothing);
      expect(find.text('Best streak'), findsNothing);
      expect(find.text('0 weeks'), findsNothing);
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

  group('date of birth', () {
    final field = find.widgetWithText(TextFormField, '8 April 1999');

    Future<void> tapField(WidgetTester tester, Finder finder) async {
      await tester.ensureVisible(finder);
      await tester.tap(finder);
      await tester.pumpAndSettle();
    }

    Future<void> save(WidgetTester tester, String label) async {
      await tester.ensureVisible(find.text(label));
      await tester.tap(find.text(label));
      await tester.pumpAndSettle();
    }

    DatePickerDialog dialog(WidgetTester tester) =>
        tester.widget(find.byType(DatePickerDialog));

    testWidgets('opens on the years with the saved date and no keyboard', (
      tester,
    ) async {
      await openRoute(
        tester,
        AppRoutes.editProfile,
        repository: _Saved('08041999'),
      );
      await tapField(tester, field);
      expect(dialog(tester).initialDate, DateTime(1999, 4, 8));
      expect(dialog(tester).firstDate, DateTime(1901));
      expect(dialog(tester).lastDate, DateUtils.dateOnly(DateTime.now()));
      expect(find.byType(YearPicker), findsOneWidget);
      expect(tester.testTextInput.isVisible, isFalse);
    });

    testWidgets('a picked date is shown and saved as ddMMyyyy', (tester) async {
      final repository = _Saved('08041999');
      await openRoute(tester, AppRoutes.editProfile, repository: repository);
      await tapField(tester, field);
      await tester.tap(find.text('2000'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('15'));
      await tester.tap(find.text('OK'));
      await tester.pumpAndSettle();
      expect(find.text('15 April 2000'), findsOneWidget);
      await save(tester, 'Save changes');
      expect(repository.saved?.dateOfBirth, '15042000');
    });

    testWidgets('clearing it saves no date and opens no picker', (
      tester,
    ) async {
      final repository = _Saved('08041999');
      await openRoute(tester, AppRoutes.editProfile, repository: repository);
      await tapField(tester, find.byTooltip('Clear date of birth'));
      expect(find.byType(DatePickerDialog), findsNothing);
      expect(find.text('8 April 1999'), findsNothing);
      expect(find.byTooltip('Clear date of birth'), findsNothing);
      await save(tester, 'Save changes');
      expect(repository.saved, isNotNull);
      expect(repository.saved?.dateOfBirth, isNull);
    });

    testWidgets('Arabic shows digits 0-9 in the field and the picker', (
      tester,
    ) async {
      await openRoute(
        tester,
        AppRoutes.editProfile,
        repository: _Saved('08041999'),
        language: 'ar',
      );
      await tapField(
        tester,
        find.widgetWithText(TextFormField, '8 أبريل 1999'),
      );
      expect(find.text('1999'), findsOneWidget);
      expect(find.textContaining(RegExp('[٠-٩]')), findsNothing);
      expect(tester.takeException(), isNull);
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

    testWidgets('the notification switches can be turned off and are saved', (
      tester,
    ) async {
      final repository = _Recorded();
      await openRoute(tester, AppRoutes.privacy, repository: repository);
      for (final title in ['Push notifications', 'In-app activity alerts']) {
        await tester.ensureVisible(find.text(title));
        await tester.tap(find.text(title));
        await tester.pumpAndSettle();
      }
      await tester.ensureVisible(find.text('Save preferences'));
      await tester.tap(find.text('Save preferences'));
      await tester.pumpAndSettle();
      expect(repository.saved?.pushEnabled, isFalse);
      expect(repository.saved?.inAppEnabled, isFalse);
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
