import 'package:flutter_test/flutter_test.dart';
import 'package:gymhive/kit/theme/app_theme.dart';
import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

double contrast(Color a, Color b) {
  final light = a.computeLuminance();
  final dark = b.computeLuminance();
  return light > dark
      ? (light + 0.05) / (dark + 0.05)
      : (dark + 0.05) / (light + 0.05);
}

void main() {
  test('text colors are readable on their surfaces', () {
    const pairs = [
      (AppColors.onPrimary, AppColors.primary),
      (AppColors.onPrimaryTint, AppColors.primaryTint),
      (AppColors.onError, AppColors.error),
      (AppColors.accent, AppColors.background),
      (AppColors.accent, AppColors.surface),
      (AppColors.onSurfaceVariant, AppColors.surfaceElevated),
      (AppColors.successForeground, AppColors.surfaceElevated),
      (AppColors.warningForeground, AppColors.surfaceElevated),
      (AppColors.errorForeground, AppColors.surfaceElevated),
    ];
    for (final (text, surface) in pairs) {
      expect(contrast(text, surface), greaterThanOrEqualTo(4.5));
    }
  });

  test('English uses Barlow Condensed and Inter', () {
    final text = buildAppTheme(const Locale('en')).textTheme;
    expect(text.headlineSmall!.fontFamily, 'Barlow Condensed');
    expect(text.bodyMedium!.fontFamily, 'Inter');
  });

  test('Arabic uses one family without letter spacing', () {
    final text = buildAppTheme(const Locale('ar')).textTheme;
    for (final style in [
      text.displayLarge!,
      text.headlineSmall!,
      text.bodyMedium!,
      text.labelSmall!,
    ]) {
      expect(style.fontFamily, 'IBM Plex Sans Arabic');
      expect(style.letterSpacing, 0);
      expect(style.height, greaterThanOrEqualTo(1.4));
    }
  });

  test('helper and error text start at the input edge', () {
    final input = buildAppTheme(const Locale('en')).inputDecorationTheme;
    expect(
      input.supportingTextPadding,
      const EdgeInsetsDirectional.only(top: 6),
    );
  });
}
