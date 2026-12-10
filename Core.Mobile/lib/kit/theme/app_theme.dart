import 'package:flutter/services.dart';
import 'package:gymhive/kit/theme/app_text_theme.dart';
import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:material_ui/material_ui.dart';

const _colorScheme = ColorScheme(
  brightness: Brightness.dark,
  primary: AppColors.primary,
  onPrimary: AppColors.onPrimary,
  primaryContainer: AppColors.primaryTint,
  onPrimaryContainer: AppColors.onPrimaryTint,
  secondary: AppColors.accent,
  onSecondary: AppColors.background,
  error: AppColors.error,
  onError: AppColors.onError,
  surface: AppColors.background,
  onSurface: AppColors.onSurface,
  onSurfaceVariant: AppColors.onSurfaceVariant,
  surfaceContainerLow: AppColors.surface,
  surfaceContainer: AppColors.surface,
  surfaceContainerHigh: AppColors.surfaceElevated,
  surfaceContainerHighest: AppColors.surfaceElevated,
  outline: AppColors.outline,
  outlineVariant: AppColors.border,
  surfaceTint: Colors.transparent,
);

/// The app's only theme. It depends on the language because Arabic has its own
/// type scale.
ThemeData buildAppTheme(Locale locale) {
  final text = buildAppTextTheme(locale);

  OutlineInputBorder inputBorder(Color color, [double width = 1]) =>
      OutlineInputBorder(
        borderRadius: AppRadii.md,
        borderSide: BorderSide(color: color, width: width),
      );

  return ThemeData(
    colorScheme: _colorScheme,
    scaffoldBackgroundColor: AppColors.background,
    textTheme: text,
    iconTheme: const IconThemeData(
      color: AppColors.onSurface,
      size: AppSizes.icon,
    ),
    dividerTheme: const DividerThemeData(
      color: AppColors.border,
      thickness: 1,
      space: 1,
    ),
    progressIndicatorTheme: const ProgressIndicatorThemeData(
      color: AppColors.accent,
    ),
    textSelectionTheme: const TextSelectionThemeData(
      cursorColor: AppColors.accent,
      selectionHandleColor: AppColors.accent,
    ),
    appBarTheme: AppBarThemeData(
      backgroundColor: AppColors.background,
      foregroundColor: AppColors.onSurface,
      elevation: 0,
      scrolledUnderElevation: 0,
      centerTitle: false,
      titleTextStyle: text.headlineSmall,
      shape: const Border(bottom: BorderSide(color: AppColors.border)),
      // The app draws behind both system bars (see main.dart), so they are
      // transparent and the page or the bottom navigation shows through.
      systemOverlayStyle: const SystemUiOverlayStyle(
        statusBarColor: Colors.transparent,
        statusBarIconBrightness: Brightness.light,
        statusBarBrightness: Brightness.dark,
        systemNavigationBarColor: Colors.transparent,
        systemNavigationBarDividerColor: Colors.transparent,
        systemNavigationBarIconBrightness: Brightness.light,
        systemNavigationBarContrastEnforced: false,
      ),
    ),
    navigationBarTheme: NavigationBarThemeData(
      backgroundColor: AppColors.surface,
      elevation: 0,
      height: 64,
      indicatorColor: Colors.transparent,
      iconTheme: WidgetStateProperty.resolveWith(
        (states) =>
            IconThemeData(size: AppSizes.icon, color: _tabColor(states)),
      ),
      labelTextStyle: WidgetStateProperty.resolveWith(
        (states) => text.labelSmall!.copyWith(color: _tabColor(states)),
      ),
    ),
    inputDecorationTheme: InputDecorationThemeData(
      filled: true,
      fillColor: AppColors.surface,
      contentPadding: const EdgeInsetsDirectional.symmetric(
        horizontal: 14,
        vertical: 14,
      ),
      hintStyle: text.bodyMedium!.copyWith(color: AppColors.onSurfaceVariant),
      helperStyle: text.bodySmall!.copyWith(color: AppColors.onSurfaceVariant),
      errorStyle: text.bodySmall!.copyWith(color: AppColors.errorForeground),
      errorMaxLines: 3,
      // Helper and error text start at the field's edge, not at its text.
      supportingTextPadding: const EdgeInsetsDirectional.only(top: 6),
      enabledBorder: inputBorder(AppColors.onSurfaceVariant),
      disabledBorder: inputBorder(AppColors.border),
      focusedBorder: inputBorder(AppColors.accent, 2),
      errorBorder: inputBorder(AppColors.errorForeground),
      focusedErrorBorder: inputBorder(AppColors.errorForeground, 2),
    ),
    dialogTheme: DialogThemeData(
      backgroundColor: AppColors.surface,
      shape: const RoundedRectangleBorder(
        borderRadius: AppRadii.lg,
        side: BorderSide(color: AppColors.border),
      ),
      titleTextStyle: text.titleLarge,
      contentTextStyle: text.bodyMedium!.copyWith(
        color: AppColors.onSurfaceVariant,
      ),
    ),
    bottomSheetTheme: const BottomSheetThemeData(
      backgroundColor: AppColors.surface,
      shape: RoundedRectangleBorder(borderRadius: AppRadii.sheet),
      dragHandleColor: AppColors.onSurfaceVariant,
      showDragHandle: true,
    ),
    snackBarTheme: SnackBarThemeData(
      behavior: SnackBarBehavior.floating,
      backgroundColor: AppColors.surfaceElevated,
      contentTextStyle: text.bodyMedium,
      actionTextColor: AppColors.onPrimaryTint,
      shape: const RoundedRectangleBorder(
        borderRadius: AppRadii.lg,
        side: BorderSide(color: AppColors.outline),
      ),
    ),
  );
}

Color _tabColor(Set<WidgetState> states) =>
    states.contains(WidgetState.selected)
    ? AppColors.accent
    : AppColors.onSurfaceVariant;
