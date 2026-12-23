import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/features/partners/partners_providers.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';

/// The requests the member received (incoming) or sent (outgoing).
final partnerRequestsProvider = AsyncNotifierProvider.autoDispose
    .family<PartnerRequestsNotifier, PartnerRequests, PartnerRequestDirection>(
      PartnerRequestsNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

class PartnerRequestsNotifier extends AsyncNotifier<PartnerRequests> {
  PartnerRequestsNotifier(this.direction);

  final PartnerRequestDirection direction;

  @override
  Future<PartnerRequests> build() async {
    ref.watch(activeGymIdProvider);
    final page = await _page(null);
    return PartnerRequests(items: page.items, nextCursor: page.nextCursor);
  }

  Future<CursorPage<PartnerRequestDto>> _page(String? cursor) =>
      ref.read(partnersApiProvider).requests(direction, cursor: cursor);

  /// Adds the next page. Answers false when it could not be read; the requests
  /// already shown stay.
  Future<bool> loadMore() async {
    final current = state.value;
    if (current == null ||
        current.nextCursor == null ||
        current.isLoadingMore) {
      return true;
    }
    state = AsyncData(current.copyWith(isLoadingMore: true));
    try {
      final page = await _page(current.nextCursor);
      if (!ref.mounted) return true;
      final latest = state.value ?? current;
      state = AsyncData(
        latest.copyWith(
          items: [...latest.items, ...page.items],
          nextCursor: () => page.nextCursor,
          isLoadingMore: false,
        ),
      );
      return true;
    } on ApiException {
      if (!ref.mounted) return true;
      state = AsyncData(
        (state.value ?? current).copyWith(isLoadingMore: false),
      );
      return false;
    }
  }

  /// With the id of the new partnership when it went through.
  Future<(RequestActionResult, String?)> accept(String requestId) async {
    String? partnershipId;
    final result = await _act(requestId, PartnerRequestStatus.accepted, (
      api,
    ) async {
      final accepted = await api.accept(requestId);
      partnershipId = accepted.partnershipId;
      return accepted;
    });
    return (result, partnershipId);
  }

  Future<RequestActionResult> decline(String requestId) => _act(
    requestId,
    PartnerRequestStatus.declined,
    (api) => api.decline(requestId),
  );

  Future<RequestActionResult> cancel(String requestId) => _act(
    requestId,
    PartnerRequestStatus.cancelled,
    (api) => api.cancel(requestId),
  );

  Future<RequestActionResult> _act(
    String requestId,
    PartnerRequestStatus result,
    Future<Object> Function(PartnersApi api) call,
  ) async {
    final current = state.value;
    if (current == null || current.busyIds.contains(requestId)) {
      return RequestActionResult.ignored;
    }
    state = AsyncData(
      current.copyWith(busyIds: {...current.busyIds, requestId}),
    );
    // The page may be closed before the answer arrives.
    final keepAlive = ref.keepAlive();
    try {
      await call(ref.read(partnersApiProvider));
      _finish(requestId, result);
      // The search cards show the request state.
      ref.invalidate(partnerSearchProvider);
      return RequestActionResult.done;
    } on ApiException catch (error) {
      if (error.code == 'Partner.RequestNotPending' ||
          error.code == 'Partner.RequestNotFound') {
        ref.invalidateSelf();
        return RequestActionResult.gone;
      }
      _finish(requestId, null);
      return RequestActionResult.failed;
    } finally {
      keepAlive.close();
    }
  }

  /// Frees the request's buttons and, when it went through, shows its new
  /// status without reading the pages again.
  void _finish(String requestId, PartnerRequestStatus? status) {
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(
        busyIds: {...current.busyIds}..remove(requestId),
        items: [
          for (final r in current.items)
            r.id == requestId && status != null ? _withStatus(r, status) : r,
        ],
      ),
    );
  }

  static PartnerRequestDto _withStatus(
    PartnerRequestDto r,
    PartnerRequestStatus status,
  ) => PartnerRequestDto(
    id: r.id,
    userId: r.userId,
    displayName: r.displayName,
    avatarUrl: r.avatarUrl,
    message: r.message,
    suggestedTime: r.suggestedTime,
    status: status,
    createdAt: r.createdAt,
    expiresAt: r.expiresAt,
    canRequestFrom: r.canRequestFrom,
  );
}
