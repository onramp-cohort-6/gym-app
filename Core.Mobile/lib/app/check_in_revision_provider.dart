import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Goes up by one after every check-in attempt. A check-in can
/// change the points, the history and the badges, so their providers watch
/// it and load again the next time they are read.
final checkInRevisionProvider = NotifierProvider<CheckInRevisionNotifier, int>(
  CheckInRevisionNotifier.new,
);

class CheckInRevisionNotifier extends Notifier<int> {
  @override
  int build() => 0;

  void bump() => state++;
}
