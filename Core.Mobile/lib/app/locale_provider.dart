import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// The language chosen in the app. Null follows the device language.
/// Not saved yet: the choice is lost when the app restarts.
final localeProvider = NotifierProvider<LocaleNotifier, Locale?>(
  LocaleNotifier.new,
);

class LocaleNotifier extends Notifier<Locale?> {
  @override
  Locale? build() => null;

  void select(Locale? locale) => state = locale;
}
