import 'package:flutter/widgets.dart';

// Values from docs/design/tokens.json. Change them there and here together.

/// The palette. The app has one dark theme, so these are constants.
abstract final class AppColors {
  static const background = Color(0xFF191F28);
  static const surface = Color(0xFF222A35);
  static const surfaceElevated = Color(0xFF2C3542);

  /// Main text and icons on any surface.
  static const onSurface = Color(0xFFFFFFFF);

  /// Secondary text. Also input borders: [outline] is too faint for them.
  static const onSurfaceVariant = Color(0xFFA5AFBD);

  /// Fill of main actions. For text in the brand color use [accent].
  static const primary = Color(0xFFEA0142);
  static const onPrimary = Color(0xFFFFFFFF);
  static const primaryTint = Color(0xFF40000B);
  static const onPrimaryTint = Color(0xFFFFDADA);

  /// Brand-colored text and icons. Not for small text on [surfaceElevated],
  /// where the contrast is too low.
  static const accent = Color(0xFFFF527B);

  static const border = Color(0xFF343D49);
  static const outline = Color(0xFF595F69);

  // Status colors. The plain color is a fill or border, "foreground" is for
  // text and icons on a surface.
  static const success = Color(0xFF15803D);
  static const successForeground = Color(0xFF4ADE80);
  static const warning = Color(0xFFB45309);
  static const warningForeground = Color(0xFFFBBF24);
  static const error = Color(0xFFBA1A1A);
  static const onError = Color(0xFFFFFFFF);
  static const errorForeground = Color(0xFFFF897D);
}

abstract final class AppSpacing {
  static const double xs = 4;
  static const double sm = 8;
  static const double md = 12;
  static const double lg = 16;
  static const double xl = 24;

  /// Between sections of a page.
  static const double section = 28;

  /// Between the screen edge and the content.
  static const double page = 16;
}

abstract final class AppRadii {
  static const sm = BorderRadius.all(Radius.circular(4));

  /// Buttons and inputs.
  static const md = BorderRadius.all(Radius.circular(8));

  /// Cards and dialogs.
  static const lg = BorderRadius.all(Radius.circular(12));

  /// Top of a bottom sheet.
  static const sheet = BorderRadius.vertical(top: Radius.circular(16));
}

abstract final class AppSizes {
  /// Smallest touch target.
  static const double touchTarget = 48;
  static const double iconSm = 16;
  static const double icon = 22;
  static const double iconLg = 40;
}

abstract final class AppMotion {
  /// Presses, selections, tab switches.
  static const stateChange = Duration(milliseconds: 120);
  static const stateChangeCurve = Curves.easeOut;
}
