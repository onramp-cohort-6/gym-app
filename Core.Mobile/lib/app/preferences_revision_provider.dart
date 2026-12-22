import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Goes up each time the member saves their privacy and preference switches.
/// A provider whose data depends on one of them watches it, so it is read
/// again without the two features importing each other.
final preferencesRevisionProvider =
    NotifierProvider<PreferencesRevisionNotifier, int>(
      PreferencesRevisionNotifier.new,
    );

class PreferencesRevisionNotifier extends Notifier<int> {
  @override
  int build() => 0;

  void bump() => state++;
}
