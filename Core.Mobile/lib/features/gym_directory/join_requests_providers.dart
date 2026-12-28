import 'package:flutter/foundation.dart' show kDebugMode;
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_directory/join_requests_repository.dart';

/// The join request data source. Null until the real one is connected (#615):
/// a release build then says "coming soon" and sends nothing.
final joinRequestRepositoryProvider = Provider<JoinRequestRepository?>((ref) {
  // Another account must not see the last one's requests.
  ref.watch(sessionProvider.select((session) => session.signedIn));
  return kDebugMode
      ? FakeJoinRequestRepository(
          requests: [FakeJoinRequestRepository.sampleCodeRequest],
        )
      : null;
});

/// The member's waiting requests. Read only while a repository exists.
final myJoinRequestsProvider = FutureProvider.autoDispose<List<JoinRequest>>(
  (ref) => ref.watch(joinRequestRepositoryProvider)!.mine(),
  retry: (_, _) => null,
);

/// Where sending a request to one gym stands.
class SendRequestState {
  const SendRequestState({this.isSending = false, this.error});

  final bool isSending;

  /// Why the last attempt was refused.
  final Object? error;
}

final sendJoinRequestProvider = NotifierProvider.autoDispose
    .family<SendJoinRequestNotifier, SendRequestState, String>(
      SendJoinRequestNotifier.new,
    );

class SendJoinRequestNotifier extends Notifier<SendRequestState> {
  SendJoinRequestNotifier(this.gymId);

  final String gymId;

  @override
  SendRequestState build() => const SendRequestState();

  Future<void> send() async {
    final repository = ref.read(joinRequestRepositoryProvider);
    if (repository == null || state.isSending) return;
    state = const SendRequestState(isSending: true);
    try {
      await repository.send(gymId);
      if (!ref.mounted) return;
      ref.invalidate(myJoinRequestsProvider);
      await ref.read(myJoinRequestsProvider.future);
      if (ref.mounted) state = const SendRequestState();
    } on Exception catch (error) {
      if (ref.mounted) state = SendRequestState(error: error);
    }
  }

  /// Forgets the last refusal, for example after the email was verified.
  void clear() => state = const SendRequestState();
}

/// The ids of the requests being cancelled.
final cancellingRequestsProvider =
    NotifierProvider.autoDispose<CancellingRequestsNotifier, Set<String>>(
      CancellingRequestsNotifier.new,
    );

class CancellingRequestsNotifier extends Notifier<Set<String>> {
  @override
  Set<String> build() => const {};

  /// Cancels one request and reads the list again, also after a refusal: the
  /// request may already be decided. Answers why it was refused.
  Future<Exception?> cancel(String id) async {
    final repository = ref.read(joinRequestRepositoryProvider);
    if (repository == null || state.contains(id)) return null;
    state = {...state, id};
    Exception? failure;
    try {
      await repository.cancel(id);
    } on Exception catch (error) {
      failure = error;
    }
    if (!ref.mounted) return failure;
    ref.invalidate(myJoinRequestsProvider);
    state = {...state}..remove(id);
    return failure;
  }
}
