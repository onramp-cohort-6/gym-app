import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Counts the changes this app made to the member's memberships outside the gym
/// switcher (a join request sent or cancelled). The switcher watches it and
/// reads its list again.
final membershipsChangedProvider =
    NotifierProvider<MembershipsChangedNotifier, int>(
      MembershipsChangedNotifier.new,
    );

class MembershipsChangedNotifier extends Notifier<int> {
  @override
  int build() => 0;

  void changed() => state++;
}
