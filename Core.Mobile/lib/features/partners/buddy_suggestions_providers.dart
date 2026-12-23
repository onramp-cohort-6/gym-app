import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/buddy_api.dart';

final buddySuggestionsProvider =
    AsyncNotifierProvider.autoDispose<
      BuddySuggestionsNotifier,
      List<BuddySuggestionDto>
    >(
      BuddySuggestionsNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

class BuddySuggestionsNotifier extends AsyncNotifier<List<BuddySuggestionDto>> {
  final _dismissing = <String>{};

  @override
  Future<List<BuddySuggestionDto>> build() {
    ref.watch(activeGymIdProvider);
    return ref.read(buddyApiProvider).suggestions();
  }

  /// Removes a suggestion. False when the server could not be told.
  Future<bool> dismiss(String id) async {
    if (!_dismissing.add(id)) return true;
    // The page may be closed before the answer arrives.
    final keepAlive = ref.keepAlive();
    try {
      await ref.read(buddyApiProvider).dismiss(id);
    } on ApiException catch (error) {
      // Already gone on the server: drop it here too.
      if (error.code != 'Buddy.NotFound') return false;
    } finally {
      _dismissing.remove(id);
      keepAlive.close();
    }
    final current = state.value;
    if (current != null) {
      state = AsyncData([
        for (final s in current)
          if (s.id != id) s,
      ]);
    }
    return true;
  }
}
