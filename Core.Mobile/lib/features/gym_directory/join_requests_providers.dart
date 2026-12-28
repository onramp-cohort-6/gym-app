import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/memberships_changed_provider.dart';
import 'package:gymhive/app/pending_gym_provider.dart';
import 'package:gymhive/app/session_provider.dart';
import 'package:gymhive/features/gym_directory/join_requests_repository.dart';
import 'package:gymhive/infrastructure/api/join_requests_api.dart'
    show joinRequestsApiProvider;

final joinRequestRepositoryProvider = Provider<JoinRequestRepository>((ref) {
  // Another account must not see the last one's requests.
  ref.watch(sessionProvider.select((session) => session.signedIn));
  return RealJoinRequestRepository(ref.watch(joinRequestsApiProvider));
});

/// The member's waiting requests.
final myJoinRequestsProvider = FutureProvider.autoDispose<List<JoinRequest>>(
  (ref) => ref.watch(joinRequestRepositoryProvider).mine(),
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
    if (state.isSending) return;
    state = const SendRequestState(isSending: true);
    // Held before the call: the member may leave the page while it runs.
    final memberships = ref.read(membershipsChangedProvider.notifier);
    try {
      await repository.send(gymId);
      memberships.changed();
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
  Future<Exception?> cancel(JoinRequest request) async {
    final repository = ref.read(joinRequestRepositoryProvider);
    if (state.contains(request.id)) return null;
    state = {...state, request.id};
    // Held before the call: the member may leave the page while it runs.
    final memberships = ref.read(membershipsChangedProvider.notifier);
    final waiting = ref.read(pendingGymProvider.notifier);
    final session = ref.read(sessionProvider.notifier);
    Exception? failure;
    try {
      await repository.cancel(request.id);
      waiting.withdraw(request.gymId, session);
    } on Exception catch (error) {
      failure = error;
    }
    memberships.changed();
    if (!ref.mounted) return failure;
    ref.invalidate(myJoinRequestsProvider);
    state = {...state}..remove(request.id);
    return failure;
  }
}
