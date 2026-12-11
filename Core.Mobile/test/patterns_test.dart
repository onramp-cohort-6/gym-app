import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/kit/theme/app_theme.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

Future<void> pumpPage(
  WidgetTester tester, {
  PreferredSizeWidget? appBar,
  Widget? body,
  String language = 'en',
  bool disableAnimations = false,
}) {
  final locale = Locale(language);
  return tester.pumpWidget(
    MaterialApp(
      theme: buildAppTheme(locale),
      locale: locale,
      supportedLocales: AppLocalizations.supportedLocales,
      localizationsDelegates: const [
        AppLocalizations.delegate,
        ...GlobalMaterialLocalizations.delegates,
      ],
      home: MediaQuery(
        data: MediaQueryData(disableAnimations: disableAnimations),
        child: Scaffold(appBar: appBar, body: body),
      ),
    ),
  );
}

void main() {
  testWidgets('the gym header calls back and shows only wired buttons', (
    tester,
  ) async {
    var switches = 0;
    var opened = 0;
    await pumpPage(
      tester,
      appBar: AppGymHeader(
        gymName: 'Sample Gym',
        onSwitchGym: () => switches++,
        onNotifications: () => opened++,
        unreadNotifications: 2,
      ),
    );
    expect(find.text('SAMPLE GYM'), findsOneWidget);
    expect(find.text('SG'), findsOneWidget);
    expect(find.byTooltip('Search'), findsNothing);

    await tester.tap(find.text('SAMPLE GYM'));
    await tester.tap(find.byTooltip('Notifications, 2 unread'));
    expect((switches, opened), (1, 1));
  });

  for (final language in ['en', 'ar']) {
    testWidgets('the gym header is accessible ($language)', (tester) async {
      final semantics = tester.ensureSemantics();
      await pumpPage(
        tester,
        language: language,
        appBar: AppGymHeader(
          gymName: 'Sample Gym',
          onSwitchGym: () {},
          onSearch: () {},
          onNotifications: () {},
        ),
      );
      await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
      await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
      semantics.dispose();
    });
  }

  testWidgets('the gym header starts on the right in Arabic', (tester) async {
    await pumpPage(
      tester,
      language: 'ar',
      appBar: AppGymHeader(gymName: 'نادي', onSearch: () {}),
    );
    expect(
      tester.getCenter(find.byType(AppAvatar)).dx,
      greaterThan(tester.getCenter(find.byType(AppIconButton)).dx),
    );
  });

  testWidgets('a banner offers its action and can be dismissed', (
    tester,
  ) async {
    var actions = 0;
    var dismissed = 0;
    await pumpPage(
      tester,
      body: AppBanner(
        message: 'Your reservation expires today.',
        status: AppStatus.warning,
        actionLabel: 'View',
        onAction: () => actions++,
        onDismiss: () => dismissed++,
      ),
    );
    await tester.tap(find.text('View'));
    await tester.tap(find.byTooltip('Dismiss'));
    expect((actions, dismissed), (1, 1));
  });

  testWidgets('skeletons stand still when motion is reduced', (tester) async {
    await pumpPage(
      tester,
      disableAnimations: true,
      body: const AppSkeletonCard(),
    );
    // Nothing is animating, so the frame settles at once.
    await tester.pumpAndSettle();
    expect(find.byType(AppSkeleton), findsNWidgets(4));
  });

  testWidgets('permission denied has no retry, in both sizes', (tester) async {
    await pumpPage(
      tester,
      language: 'ar',
      body: const Column(
        children: [
          Expanded(child: AppStateView.permissionDenied()),
          AppStateView.permissionDenied(isCompact: true),
        ],
      ),
    );
    // The compact row shows the title only.
    expect(find.text('ليس لديك صلاحية الوصول'), findsNWidgets(2));
    expect(
      find.text('اطلب ذلك من موظفي ناديك إذا كنت تحتاجه.'),
      findsOneWidget,
    );
    expect(find.byType(AppButton), findsNothing);
  });
}
