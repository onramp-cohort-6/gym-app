import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Goes up when a post of the gym is deleted. The home feed watches it, so it
/// is read again without the two features importing each other.
final feedRevisionProvider = NotifierProvider<FeedRevisionNotifier, int>(
  FeedRevisionNotifier.new,
);

class FeedRevisionNotifier extends Notifier<int> {
  @override
  int build() => 0;

  void bump() => state++;
}
