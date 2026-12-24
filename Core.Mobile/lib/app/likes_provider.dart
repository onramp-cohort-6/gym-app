import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// What a like belongs to.
enum LikeKind { post, comment }

/// The like of one post or comment as the member sees it.
///
/// [liked] and [count] are what is shown: they change at the tap, before the
/// server answers. [confirmedLiked] is what the server last said, and the
/// state a failed call goes back to. [baseLiked] and [baseCount] are the
/// values of the post or comment when the first tap was made; when a fresh
/// read of it brings other values, the fresh read wins.
class LikeEntry {
  const LikeEntry({
    required this.baseLiked,
    required this.baseCount,
    required this.liked,
    required this.count,
    required this.confirmedLiked,
    required this.confirmedCount,
    this.isSending = false,
  });

  final bool baseLiked;
  final int baseCount;
  final bool liked;
  final int count;
  final bool confirmedLiked;
  final int confirmedCount;

  /// A call for this like is on its way.
  final bool isSending;

  bool isFor(bool liked, int count) => baseLiked == liked && baseCount == count;

  LikeEntry copyWith({
    bool? liked,
    int? count,
    bool? confirmedLiked,
    int? confirmedCount,
    bool? isSending,
  }) => LikeEntry(
    baseLiked: baseLiked,
    baseCount: baseCount,
    liked: liked ?? this.liked,
    count: count ?? this.count,
    confirmedLiked: confirmedLiked ?? this.confirmedLiked,
    confirmedCount: confirmedCount ?? this.confirmedCount,
    isSending: isSending ?? this.isSending,
  );
}

/// What a like button shows.
typedef LikeView = ({bool liked, int count});

/// The likes the member changed in this session, for posts and comments alike,
/// so the feed card and the post detail show the same heart.
///
/// A tap is shown at once (optimistic). Only one call per like is on its way:
/// a second tap meanwhile only changes what is wanted, and when the answer
/// comes back, one more call follows if it differs. The like routes can be
/// repeated safely, so a double tap never counts twice.
final likesProvider = NotifierProvider<LikesNotifier, Map<String, LikeEntry>>(
  LikesNotifier.new,
);

class LikesNotifier extends Notifier<Map<String, LikeEntry>> {
  @override
  Map<String, LikeEntry> build() {
    // Likes belong to the active gym: a switch drops them.
    ref.watch(activeGymIdProvider);
    return const {};
  }

  /// Drops the saved likes of posts or comments that were just read again
  /// from the server, so the fresh values are what the member sees. A like
  /// whose call is still on its way is kept.
  void discardSettled(LikeKind kind, Iterable<String> ids) {
    final keys = {for (final id in ids) _key(kind, id)};
    final kept = {
      for (final MapEntry(:key, :value) in state.entries)
        if (!keys.contains(key) || value.isSending) key: value,
    };
    if (kept.length != state.length) state = kept;
  }

  static String _key(LikeKind kind, String id) => '${kind.name}:$id';

  /// What to show for a post or comment that arrived with [liked] and
  /// [count] from the server.
  static LikeView view(
    Map<String, LikeEntry> entries,
    LikeKind kind,
    String id, {
    required bool liked,
    required int count,
  }) {
    final entry = entries[_key(kind, id)];
    if (entry == null || !entry.isFor(liked, count)) {
      return (liked: liked, count: count);
    }
    return (liked: entry.liked, count: entry.count);
  }

  /// Flips the like of a post or comment, whose server values are [liked] and
  /// [count]. Returns the failure of the calls it started, or null. Taps made
  /// while a call is on its way return null at once.
  Future<ApiException?> toggle(
    LikeKind kind,
    String id, {
    required bool liked,
    required int count,
  }) async {
    final key = _key(kind, id);
    var entry = state[key];
    if (entry == null || !entry.isFor(liked, count)) {
      entry = LikeEntry(
        baseLiked: liked,
        baseCount: count,
        liked: liked,
        count: count,
        confirmedLiked: liked,
        confirmedCount: count,
        // A call for this like may still be on its way after a fresh read:
        // it stays the only one.
        isSending: entry?.isSending ?? false,
      );
    }
    final next = !entry.liked;
    final wasSending = entry.isSending;
    _put(
      key,
      entry.copyWith(
        liked: next,
        count: _step(entry.count, next),
        isSending: true,
      ),
    );
    if (wasSending) return null;
    return _send(kind, id, key);
  }

  void _put(String key, LikeEntry entry) {
    state = {...state, key: entry};
  }

  static int _step(int count, bool liked) =>
      liked ? count + 1 : (count > 0 ? count - 1 : 0);

  Future<ApiException?> _send(LikeKind kind, String id, String key) async {
    final api = ref.read(socialApiProvider);
    while (true) {
      final wanted = state[key]?.liked;
      if (wanted == null) return null; // dropped by a gym switch
      final LikeStateDto result;
      try {
        result = switch (kind) {
          LikeKind.post => await api.setPostLike(id, liked: wanted),
          LikeKind.comment => await api.setCommentLike(id, liked: wanted),
        };
      } on ApiException catch (error) {
        final current = ref.mounted ? state[key] : null;
        if (current != null) {
          _put(
            key,
            current.copyWith(
              liked: current.confirmedLiked,
              count: current.confirmedCount,
              isSending: false,
            ),
          );
        }
        return error;
      }
      if (!ref.mounted) return null;
      final current = state[key];
      if (current == null) return null;
      if (current.liked == result.liked) {
        _put(
          key,
          current.copyWith(
            count: result.likeCount,
            confirmedLiked: result.liked,
            confirmedCount: result.likeCount,
            isSending: false,
          ),
        );
        return null;
      }
      // The member tapped again meanwhile: show that on the server's count
      // and send it.
      _put(
        key,
        current.copyWith(
          count: _step(result.likeCount, current.liked),
          confirmedLiked: result.liked,
          confirmedCount: result.likeCount,
        ),
      );
    }
  }
}
