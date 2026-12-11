import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

const _display = 'Barlow Condensed';
const _body = 'Inter';
const _arabic = 'IBM Plex Sans Arabic';

/// The type scale for one language.
///
/// Arabic uses IBM Plex Sans Arabic for every role, without letter spacing
/// (it breaks joined letters) and with taller lines.
TextTheme buildAppTextTheme(Locale locale) {
  final isArabic = locale.languageCode == 'ar';

  TextStyle style(
    String family,
    double size,
    double lineHeight,
    FontWeight weight, [
    double letterSpacing = 0,
  ]) {
    final height = lineHeight / size;
    return TextStyle(
      fontFamily: isArabic ? _arabic : family,
      // Names and posts can mix both scripts in either language.
      fontFamilyFallback: [isArabic ? _body : _arabic],
      fontSize: size,
      height: isArabic && height < 1.4 ? 1.4 : height,
      fontWeight: weight,
      letterSpacing: isArabic ? 0 : letterSpacing,
      color: AppColors.onSurface,
    );
  }

  const regular = FontWeight.w400;
  const semiBold = FontWeight.w600;
  const bold = FontWeight.w700;
  const extraBold = FontWeight.w800;

  return TextTheme(
    displayLarge: style(_display, 44, 48, extraBold, -0.5),
    displayMedium: style(_display, 32, 36, extraBold, -0.25),
    displaySmall: style(_display, 36, 40, bold),
    headlineLarge: style(_display, 28, 32, bold),
    headlineMedium: style(_display, 24, 28, bold, 0.2),
    headlineSmall: style(_display, 20, 24, bold, 0.3),
    titleLarge: style(_body, 18, 24, semiBold, -0.1),
    titleMedium: style(_body, 15, 20, semiBold),
    titleSmall: style(_body, 14, 18, semiBold, 0.2),
    bodyLarge: style(_body, 15, 22, regular),
    bodyMedium: style(_body, 14, 20, regular),
    bodySmall: style(_body, 12, 16, regular, 0.1),
    labelLarge: style(_body, 14, 18, semiBold, 0.2),
    labelMedium: style(_body, 12, 16, semiBold, 0.3),
    labelSmall: style(_body, 11, 14, semiBold, 0.4),
  );
}

extension AppTextStyles on TextStyle {
  /// Digits of equal width, for points, ranks and times.
  TextStyle get tabular =>
      copyWith(fontFeatures: const [FontFeature.tabularFigures()]);
}
