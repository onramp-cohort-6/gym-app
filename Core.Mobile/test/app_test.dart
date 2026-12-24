import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/app/app.dart';
import 'package:gymhive/app/locale_provider.dart';
import 'package:gymhive/app/router.dart';
import 'package:material_ui/material_ui.dart';

Future<void> pumpApp(WidgetTester tester, {required String language}) async {
  final container = ProviderContainer();
  addTearDown(container.dispose);
  container.read(localeProvider.notifier).select(Locale(language));
  await tester.pumpWidget(
    UncontrolledProviderScope(container: container, child: const GymhiveApp()),
  );
  await tester.pumpAndSettle();
}

Finder tab(String label) =>
    find.descendant(of: find.byType(NavigationBar), matching: find.text(label));

// AppTopBar shows its title in capitals.
Finder title(String label) => find.descendant(
  of: find.byType(AppBar),
  matching: find.text(label.toUpperCase()),
);

void main() {
  testWidgets('each tab opens its own page', (tester) async {
    await pumpApp(tester, language: 'en');
    expect(title('Home'), findsOneWidget);

    for (final label in ['Explore', 'Check-in', 'Chats', 'Profile', 'Home']) {
      await tester.tap(tab(label));
      await tester.pumpAndSettle();
      expect(title(label), findsOneWidget);
    }
  });

  testWidgets('tabs run left to right in English', (tester) async {
    await pumpApp(tester, language: 'en');
    expect(
      tester.getCenter(tab('Home')).dx,
      lessThan(tester.getCenter(tab('Profile')).dx),
    );
  });

  testWidgets('tabs run right to left in Arabic', (tester) async {
    await pumpApp(tester, language: 'ar');
    expect(
      tester.getCenter(tab('الرئيسية')).dx,
      greaterThan(tester.getCenter(tab('الملف الشخصي')).dx),
    );
  });

  testWidgets('the language button switches both ways', (tester) async {
    await pumpApp(tester, language: 'en');
    // The button is on screens that are not built yet.
    ProviderScope.containerOf(tester.element(find.byType(GymhiveApp)))
        .read(routerProvider)
        .go(AppRoutes.createContent);
    await tester.pumpAndSettle();
    await tester.tap(find.byTooltip('Switch to Arabic'));
    await tester.pumpAndSettle();
    expect(title('إنشاء محتوى'), findsOneWidget);

    await tester.tap(find.byTooltip('التبديل إلى الإنجليزية'));
    await tester.pumpAndSettle();
    expect(title('Create'), findsOneWidget);
  });
}
