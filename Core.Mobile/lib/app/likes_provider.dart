import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/infrastructure/api/social_api.dart';

/// What a like belongs to.
enum LikeKind { post, comment }

/// The like of one post or comment as the member sees it.
///
/// [liked] and [count] are what is shown: they change at the tap, before the
/// server answers, and a fresh read of the post or comment replaces them.
/// [confirmedLiked] and [confirmedCount] are what the server last said, and
/// the state a failed call goes back to.
class LikeEntry {
  const LikeEntry({
    required this.liked,
    required this.count,
    required this.confirmedLiked,
    required this.confirmedCount,
    this.isSending = false,
  });

  final bool liked;
  final int count;
  final bool confirmedLiked;
  final int confirmedCount;

  /// A call for this like is on its way.
  final bool isSending;

  LikeEntry copyWith({
    bool? liked,
    int? count,
    bool? confirmedLiked,
    int? confirmedCount,
    bool? isSending,
  }) => LikeEntry(
    liked: liked ?? this.liked,
    count: count ?? this.count,
    confirmedLiked: confirmedLiked ?? this.confirmedLiked,
    confirmedCount: confirmedCount ?? this.confirmedCount,
    isSending: isSending ?? this.isSending,
  );
}

/// What a like button shows.
typedef LikeView = ({bool liked, int count});

/// The like of every post and comment the app has read or the member changed,
/// found by id, so the feed card, the post detail and the comments show the
/// same heart. Every read (feed, post, comments, replies) updates it with what
/// the server said, except for a like whose call is still on its way.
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

  /// Takes what the server said in a read of posts or comments. A like whose
  /// call is still on its way keeps what the member chose.
  void record(
    LikeKind kind,
    Iterable<({String id, bool liked, int count})> items,
  ) {
    var next = state;
    for (final item in items) {
      final key = _key(kind, item.id);
      final entry = next[key];
      if (entry != null && entry.isSending) continue;
      if (entry != null &&
          entry.liked == item.liked &&
          entry.count == item.count &&
          entry.confirmedLiked == item.liked &&
          entry.confirmedCount == item.count) {
        continue;
      }
      if (identical(next, state)) next = {...state};
      next[key] = LikeEntry(
        liked: item.liked,
        count: item.count,
        confirmedLiked: item.liked,
        confirmedCount: item.count,
      );
    }
    if (!identical(next, state)) state = next;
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
    if (entry == null) return (liked: liked, count: count);
    return (liked: entry.liked, count: entry.count);
  }

  /// Flips the like of a post or comment, whose server values are [liked] and
  /// [count] (used only when nothing was read or changed for it yet). Returns the failure of the calls it started, or null. Taps made
  /// while a call is on its way return null at once.
  Future<ApiException?> toggle(
    LikeKind kind,
    String id, {
    required bool liked,
    required int count,
  }) async {
    final key = _key(kind, id);
    final entry =
        state[key] ??
        LikeEntry(
          liked: liked,
          count: count,
          confirmedLiked: liked,
          confirmedCount: count,
        );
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
