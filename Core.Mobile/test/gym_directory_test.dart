import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_directory/gym_directory_models.dart';
import 'package:gymhive/features/gym_directory/gym_directory_providers.dart';
import 'package:gymhive/features/gym_directory/gym_directory_repository.dart';
import 'package:gymhive/features/gym_switcher/gym_switcher_repository.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_gym_switcher_repository.dart';

const _signedOut = SessionState(
  signedIn: false,
  membershipStatus: MembershipStatus.none,
);

const _fake = FakeGymDirectoryRepository(latency: Duration.zero);

/// A fake whose calls fail while the matching flag is set.
class _Failing extends FakeGymDirectoryRepository {
  _Failing() : super(latency: Duration.zero, pageSize: 2);

  bool options = false;
  bool list = false;
  bool gym = false;

  @override
  Future<DirectoryOptions> getOptions() =>
      options ? Future.error(Exception('offline')) : super.getOptions();

  @override
  Future<DirectoryPage> getGyms({
    required int page,
    required DirectoryFilters filters,
  }) => list
      ? Future.error(Exception('offline'))
      : super.getGyms(page: page, filters: filters);

  @override
  Future<DirectoryGym> getGym(String gymId) =>
      gym ? Future.error(Exception('offline')) : super.getGym(gymId);
}

Future<ProviderContainer> _pump(
  WidgetTester tester, {
  GymDirectoryRepository? repository = _fake,
  SessionState session = _signedOut,
  String language = 'en',
  String? location = AppRoutes.directory,
}) async {
  tester.view.physicalSize = const Size(400, 1600);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  final container = ProviderContainer(
    overrides: [
      gymDirectoryRepositoryProvider.overrideWithValue(repository),
      gymSwitcherRepositoryProvider.overrideWithValue(
        FakeGymSwitcherRepository(latency: Duration.zero),
      ),
    ],
  );
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  if (session.membershipStatus != MembershipStatus.active) {
    container.read(activeGymIdProvider.notifier).set(null);
  }
  container.read(sessionProvider.notifier).set(session);
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
  if (location != null) {
    container.read(routerProvider).go(location);
    await tester.pumpAndSettle();
  }
  return container;
}

GoRouter _router(ProviderContainer container) => container.read(routerProvider);

String _path(ProviderContainer container) =>
    _router(container).routerDelegate.currentConfiguration.last.matchedLocation;

/// Types into the field and waits out the pause before a search.
Future<void> _type(WidgetTester tester, int field, String text) async {
  await tester.enterText(find.byType(TextFormField).at(field), text);
  await tester.pump(const Duration(milliseconds: 500));
  await tester.pumpAndSettle();
}

Future<void> _tap(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
  await tester.pumpAndSettle();
}

void main() {
  group('fake repository', () {
    Future<List<String>> names(DirectoryFilters filters) async => [
      for (final gym in (await _fake.getGyms(page: 1, filters: filters)).items)
        gym.name,
    ];

    test('orders by name and matches name, area and city name', () async {
      expect(await names(const DirectoryFilters()), [
        'Demo Gym',
        'Demo Studio',
        'Demo Women Fitness',
      ]);
      expect(await names(const DirectoryFilters(search: 'studio')), [
        'Demo Studio',
      ]);
      expect(await names(const DirectoryFilters(search: 'hamra')), [
        'Demo Gym',
      ]);
      expect(await names(const DirectoryFilters(search: 'طرابلس')), [
        'Demo Women Fitness',
      ]);
    });

    test('all filters must match; an unknown city finds nothing', () async {
      expect(await names(const DirectoryFilters(city: 'Beirut', area: 'ham')), [
        'Demo Gym',
      ]);
      expect(
        await names(const DirectoryFilters(city: 'Jounieh', area: 'ham')),
        isEmpty,
      );
      expect(await names(const DirectoryFilters(city: 'Nowhere')), isEmpty);
    });
  });

  test('the directory is open to every session', () {
    for (final status in MembershipStatus.values) {
      for (final signedIn in [true, false]) {
        final session = SessionState(
          signedIn: signedIn,
          membershipStatus: status,
        );
        expect(sessionRedirect(session, AppRoutes.directory), isNull);
        expect(sessionRedirect(session, AppRoutes.directoryGym('d1')), isNull);
      }
    }
    expect(sessionRedirect(_signedOut, '/directory-admin'), AppRoutes.welcome);
  });

  testWidgets('signed out: from sign-in to the list, a profile and back', (
    tester,
  ) async {
    final container = await _pump(tester, location: AppRoutes.signIn);
    await _tap(tester, find.widgetWithText(AppButton, 'Browse gyms'));
    expect(find.text('BROWSE GYMS'), findsOneWidget);
    expect(find.text('Beirut · Hamra'), findsOneWidget);

    await _tap(tester, find.text('Demo Gym'));
    expect(find.text('GYM PROFILE'), findsOneWidget);
    expect(find.text('1 Example Street'), findsOneWidget);

    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    await tester.binding.handlePopRoute();
    await tester.pumpAndSettle();
    expect(_path(container), AppRoutes.signIn);
  });

  testWidgets('the sign-in entry works on top of the welcome screen', (
    tester,
  ) async {
    await _pump(tester, location: null);
    await _tap(tester, find.text('Sign in'));
    await _tap(tester, find.widgetWithText(AppButton, 'Browse gyms'));
    expect(find.text('Demo Studio'), findsOneWidget);
  });

  for (final (name, session, location) in [
    (
      'the join-by-code screen with no gym',
      const SessionState(
        signedIn: true,
        membershipStatus: MembershipStatus.none,
      ),
      AppRoutes.joinGym,
    ),
    (
      'the gym switcher',
      const SessionState(
        signedIn: true,
        membershipStatus: MembershipStatus.active,
      ),
      AppRoutes.gymSwitcher,
    ),
  ]) {
    testWidgets('a signed-in member opens the directory from $name', (
      tester,
    ) async {
      await _pump(tester, session: session, location: location);
      await _tap(tester, find.text('Browse gyms'));
      expect(find.text('Demo Studio'), findsOneWidget);
    });
  }

  testWidgets('search, city and area narrow the list, and clear resets', (
    tester,
  ) async {
    await _pump(tester);
    await _tap(tester, find.widgetWithText(FilterChip, 'Jounieh'));
    expect(find.text('Demo Studio'), findsOneWidget);
    expect(find.text('Demo Gym'), findsNothing);

    await _type(tester, 1, 'hamra');
    expect(find.text('No gyms match'), findsOneWidget);

    await _tap(tester, find.text('Clear filters'));
    expect(find.text('Demo Gym'), findsOneWidget);
    expect(find.text('hamra'), findsNothing);

    await _type(tester, 0, 'women');
    expect(find.text('Demo Women Fitness'), findsOneWidget);
    expect(find.text('Demo Gym'), findsNothing);
  });

  testWidgets('an empty directory says so', (tester) async {
    await _pump(
      tester,
      repository: const FakeGymDirectoryRepository(
        latency: Duration.zero,
        gyms: [],
      ),
    );
    expect(find.text('No gyms listed yet'), findsOneWidget);
    expect(find.text('Clear filters'), findsNothing);
  });

  testWidgets('loading shows skeletons', (tester) async {
    final container = await _pump(
      tester,
      repository: const FakeGymDirectoryRepository(
        latency: Duration(seconds: 1),
      ),
      location: null,
    );
    _router(container).go(AppRoutes.directory);
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));
    expect(find.byType(AppSkeletonListTile), findsWidgets);
    await tester.pumpAndSettle(const Duration(seconds: 1));
  });

  testWidgets('the next page is added, and a failure keeps the list', (
    tester,
  ) async {
    final repository = _Failing();
    await _pump(tester, repository: repository);
    expect(find.text('Demo Women Fitness'), findsNothing);

    repository.list = true;
    await _tap(tester, find.text('Load more'));
    expect(find.text('Could not load more gyms.'), findsOneWidget);
    expect(find.text('Demo Gym'), findsOneWidget);

    repository.list = false;
    await _tap(tester, find.text('Load more'));
    expect(find.text('Demo Women Fitness'), findsOneWidget);
    expect(find.text('Load more'), findsNothing);
  });

  testWidgets('a failed list and city list can be retried', (tester) async {
    final repository = _Failing()
      ..list = true
      ..options = true;
    await _pump(tester, repository: repository);
    expect(find.text('Something went wrong'), findsOneWidget);
    expect(find.text('Could not load the city list.'), findsOneWidget);

    repository
      ..list = false
      ..options = false;
    for (var i = 0; i < 2; i++) {
      await _tap(tester, find.text('Try again').first);
    }
    expect(find.text('Demo Gym'), findsOneWidget);
    expect(find.widgetWithText(FilterChip, 'Beirut'), findsOneWidget);
  });

  testWidgets('the profile shows every public field', (tester) async {
    String? copied;
    tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
      SystemChannels.platform,
      (call) async {
        if (call.method == 'Clipboard.setData') {
          copied = (call.arguments as Map)['text'] as String;
        }
        return null;
      },
    );
    addTearDown(
      () => tester.binding.defaultBinaryMessenger.setMockMethodCallHandler(
        SystemChannels.platform,
        null,
      ),
    );
    await _pump(tester, location: AppRoutes.directoryGym('d1'));

    for (final text in [
      'Demo Gym',
      'Beirut · Hamra',
      'A demo gym with a pool and long opening hours.',
      '1 Example Street',
      '33.8959, 35.4784',
      '+961 1 000 000',
      'Monday',
      '06:00 – 12:00',
      '15:00 – 22:00',
      'Open all day',
      'Closed',
      'Parking',
      'Pool',
      'Wi-Fi',
    ]) {
      expect(find.text(text), findsWidgets, reason: text);
    }

    await _tap(tester, find.byTooltip('Copy map location'));
    expect(copied, '33.8959, 35.4784');
    await _tap(tester, find.byTooltip('Copy phone number'));
    expect(copied, '+961 1 000 000');
  });

  testWidgets('a gym that gives no phone, hours or amenities', (tester) async {
    await _pump(tester, location: AppRoutes.directoryGym('d2'));
    expect(find.text('Phone'), findsNothing);
    expect(
      find.text('The gym has not given its opening hours.'),
      findsOneWidget,
    );
    expect(find.text('No amenities listed.'), findsOneWidget);
  });

  testWidgets('an unlisted gym is not found', (tester) async {
    await _pump(tester, location: AppRoutes.directoryGym('nope'));
    expect(find.text('Gym not found'), findsOneWidget);
    expect(find.text('Try again'), findsNothing);
  });

  testWidgets('a failed profile can be retried', (tester) async {
    final repository = _Failing()..gym = true;
    await _pump(
      tester,
      repository: repository,
      location: AppRoutes.directoryGym('d1'),
    );
    repository.gym = false;
    await _tap(tester, find.text('Try again'));
    expect(find.text('1 Example Street'), findsOneWidget);
  });

  testWidgets('Arabic: right to left, Arabic names and 0-9', (tester) async {
    await _pump(tester, language: 'ar', location: AppRoutes.directoryGym('d1'));
    expect(find.text('بيروت · Hamra'), findsOneWidget);
    expect(find.text('موقف سيارات'), findsOneWidget);
    expect(find.text('الاثنين'), findsOneWidget);
    expect(find.text('06:00 – 22:00'), findsWidgets);
    expect(find.textContaining(RegExp('[٠-٩۰-۹]')), findsNothing);
    expect(
      Directionality.of(tester.element(find.text('موقف سيارات'))),
      TextDirection.rtl,
    );
  });

  testWidgets('without a data source the screens say coming soon', (
    tester,
  ) async {
    final container = await _pump(tester, repository: null);
    expect(find.text('Coming soon'), findsOneWidget);
    _router(container).go(AppRoutes.directoryGym('d1'));
    await tester.pumpAndSettle();
    expect(find.text('Coming soon'), findsOneWidget);
  });
}
