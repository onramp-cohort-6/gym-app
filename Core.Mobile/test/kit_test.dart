import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/kit/theme/app_theme.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

Future<void> pumpKit(
  WidgetTester tester,
  Widget child, {
  String language = 'en',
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
      home: Scaffold(body: Center(child: child)),
    ),
  );
}

void main() {
  testWidgets('AppButton ignores taps while disabled or loading', (
    tester,
  ) async {
    var taps = 0;
    await pumpKit(tester, AppButton(label: 'Save', onPressed: () => taps++));
    await tester.tap(find.text('Save'));
    expect(taps, 1);

    await pumpKit(
      tester,
      AppButton(label: 'Save', isLoading: true, onPressed: () => taps++),
    );
    await tester.tap(find.text('Save'));
    expect(taps, 1);

    await pumpKit(tester, const AppButton(label: 'Save', onPressed: null));
    await tester.tap(find.text('Save'));
    expect(taps, 1);
  });

  testWidgets('AppButton link variant is plain text that still taps', (
    tester,
  ) async {
    var taps = 0;
    await pumpKit(
      tester,
      AppButton(
        label: 'Forgot password?',
        variant: AppButtonVariant.link,
        expand: false,
        onPressed: () => taps++,
      ),
    );
    await tester.tap(find.text('Forgot password?'));
    expect(taps, 1);
    expect(tester.getSize(find.byType(FilledButton)).height, 48);
  });

  testWidgets('AppSpinner has the size it is given', (tester) async {
    await pumpKit(tester, const AppSpinner(size: 24));
    expect(tester.getSize(find.byType(AppSpinner)), const Size.square(24));
  });

  for (final language in ['en', 'ar']) {
    testWidgets('controls are large enough and labelled ($language)', (
      tester,
    ) async {
      final semantics = tester.ensureSemantics();
      await pumpKit(
        tester,
        language: language,
        Column(
          children: [
            AppButton(label: 'Save', expand: false, onPressed: () {}),
            AppIconButton(icon: Symbols.send, label: 'Send', onPressed: () {}),
            const AppTextField(label: 'Password', isPassword: true),
            AppFilterChip(
              label: 'Morning',
              isSelected: true,
              onSelected: (_) {},
            ),
            AppTabs(
              labels: const ['One', 'Two'],
              selectedIndex: 0,
              onSelected: (_) {},
            ),
            AppListTile(title: 'Language', onTap: () {}),
          ],
        ),
      );
      await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
      await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
      await expectLater(tester, meetsGuideline(textContrastGuideline));
      semantics.dispose();
    });
  }

  testWidgets('AppTextField shows and hides a password', (tester) async {
    await pumpKit(
      tester,
      const AppTextField(label: 'Password', isPassword: true),
    );
    bool isHidden() =>
        tester.widget<EditableText>(find.byType(EditableText)).obscureText;

    expect(isHidden(), isTrue);
    await tester.tap(find.byTooltip('Show password'));
    await tester.pump();
    expect(isHidden(), isFalse);
    expect(find.byTooltip('Hide password'), findsOneWidget);
  });

  testWidgets('AppListTile starts on the right in Arabic', (tester) async {
    await pumpKit(
      tester,
      language: 'ar',
      const AppListTile(
        leading: AppAvatar(name: 'أليكس كريم'),
        title: 'أليكس كريم',
      ),
    );
    expect(
      tester.getCenter(find.byType(AppAvatar)).dx,
      greaterThan(tester.getCenter(find.text('أليكس كريم')).dx),
    );
  });

  testWidgets('AppAvatar shows initials', (tester) async {
    await pumpKit(tester, const AppAvatar(name: 'alex van kareem'));
    expect(find.text('AK'), findsOneWidget);
    await pumpKit(tester, const AppAvatar(name: ''));
    expect(tester.takeException(), isNull);
  });

  testWidgets('AppStateView.error retries', (tester) async {
    var retries = 0;
    await pumpKit(tester, AppStateView.error(onRetry: () => retries++));
    await tester.tap(find.text('Try again'));
    expect(retries, 1);
  });

  testWidgets('a compact state is one row with its retry button', (
    tester,
  ) async {
    var retries = 0;
    await pumpKit(
      tester,
      AppStateView.offline(isCompact: true, onRetry: () => retries++),
    );
    expect(find.text('You are offline'), findsOneWidget);
    expect(find.text('Check your connection and try again.'), findsNothing);
    await tester.tap(find.text('Try again'));
    expect(retries, 1);
  });

  testWidgets('a compact state fits a small phone with large text', (
    tester,
  ) async {
    tester.view.devicePixelRatio = 1;
    tester.view.physicalSize = const Size(320, 640);
    addTearDown(tester.view.reset);
    await pumpKit(
      tester,
      MediaQuery(
        data: const MediaQueryData(
          size: Size(320, 640),
          textScaler: TextScaler.linear(2),
        ),
        child: AppStateView.error(isCompact: true, onRetry: () {}),
      ),
    );
    expect(tester.takeException(), isNull);
  });

  testWidgets('showAppConfirmDialog is true only when confirmed', (
    tester,
  ) async {
    final results = <bool>[];
    await pumpKit(
      tester,
      Builder(
        builder: (context) => AppButton(
          label: 'Open',
          onPressed: () async => results.add(
            await showAppConfirmDialog(
              context,
              title: 'Leave?',
              message: 'You can join again.',
              confirmLabel: 'Leave gym',
            ),
          ),
        ),
      ),
    );

    Future<void> openAnd(Future<void> Function() close) async {
      await tester.tap(find.text('Open'));
      await tester.pumpAndSettle();
      await close();
      await tester.pumpAndSettle();
    }

    await openAnd(() => tester.tap(find.text('Leave gym')));
    await openAnd(() => tester.tap(find.text('Cancel')));
    await openAnd(() => tester.tapAt(const Offset(5, 5)));
    expect(results, [true, false, false]);
  });
}
