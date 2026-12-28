import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/invite/invite_models.dart';
import 'package:gymhive/features/invite/invite_providers.dart';
import 'package:gymhive/features/invite/invite_repository.dart';
import 'package:gymhive/features/profile/profile_providers.dart';
import 'package:material_ui/material_ui.dart';

import 'support/fake_invite_repository.dart';
import 'support/fake_profile_repository.dart';

class _Failing extends FakeInviteRepository {
  const _Failing() : super(latency: Duration.zero);

  @override
  Future<InviteCode?> myCode() => throw StateError('offline');
}

Future<void> openInvite(
  WidgetTester tester, {
  InviteRepository repository = const FakeInviteRepository(
    latency: Duration.zero,
  ),
  String language = 'en',
  bool fromProfile = false,
}) async {
  final container = ProviderContainer(
    overrides: [
      inviteRepositoryProvider.overrideWithValue(repository),
      profileRepositoryProvider.overrideWithValue(
        FakeProfileRepository(latency: Duration.zero),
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
  if (fromProfile) {
    await tester.scrollUntilVisible(
      find.text('Invite a friend'),
      200,
      scrollable: find.byType(Scrollable).first,
    );
    await tester.ensureVisible(find.text('Invite a friend'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Invite a friend'));
  } else {
    container.read(routerProvider).push(AppRoutes.invite);
  }
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('the profile links to the invite screen', (tester) async {
    await openInvite(tester, fromProfile: true);
    expect(find.text('INVITE A FRIEND'), findsOneWidget);
    expect(find.text('ALEX7K2P'), findsOneWidget);
  });

  testWidgets(
    'shows the code and the coming-later notes, not the points note',
    (tester) async {
      await openInvite(tester);
      expect(find.text('Invite a friend to Demo Gym One'), findsOneWidget);
      expect(find.text('ALEX7K2P'), findsOneWidget);
      expect(
        find.textContaining('Joining with it is coming later'),
        findsOneWidget,
      );
      expect(
        find.textContaining('Joining with a member code is coming later'),
        findsOneWidget,
      );
      // Nothing promises that the friend can enter the code on Join a gym.
      expect(find.textContaining('Join a gym screen'), findsNothing);
      expect(find.textContaining('staff approval'), findsNothing);
      // Referral points are deferred to T3 (see #263).
      expect(find.textContaining('earn points after'), findsNothing);
    },
  );

  testWidgets('Copy code puts the code on the clipboard', (tester) async {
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
    await openInvite(tester);
    await tester.tap(find.widgetWithText(FilledButton, 'Copy code'));
    await tester.pumpAndSettle();
    expect(copied, 'ALEX7K2P');
    expect(find.text('Code copied.'), findsOneWidget);
  });

  testWidgets('a gym without invites shows the empty state', (tester) async {
    await openInvite(
      tester,
      repository: const FakeInviteRepository(
        latency: Duration.zero,
        code: null,
      ),
    );
    expect(find.text('Invites are not available'), findsOneWidget);
  });

  testWidgets('a failed load shows Try again', (tester) async {
    await openInvite(tester, repository: const _Failing());
    expect(find.text('Try again'), findsOneWidget);
  });

  testWidgets('the Arabic page is right-to-left and does not overflow', (
    tester,
  ) async {
    await openInvite(tester, language: 'ar');
    expect(find.text('ادعُ صديقًا إلى Demo Gym One'), findsOneWidget);
    expect(
      Directionality.of(tester.element(find.text('رمز الدعوة الخاص بك'))),
      TextDirection.rtl,
    );
    expect(tester.takeException(), isNull);
  });
}
