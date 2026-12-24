import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/app/active_gym_provider.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart' show gymsApiProvider;
import 'package:gymhive/infrastructure/api/partners_api.dart';

/// The member's own name, for the "A & B" heading. Null when it cannot be read;
/// the page then names only the partner.
final myNameProvider = FutureProvider.autoDispose<String?>((ref) async {
  ref.watch(activeGymIdProvider);
  try {
    return (await ref.read(gymsApiProvider).profile()).displayName;
  } on ApiException {
    return null;
  }
}, retry: (_, _) => null);

/// The member's partnerships. There is no route for a single one, so a page
/// finds its own in this list.
final partnershipsProvider =
    AsyncNotifierProvider.autoDispose<PartnershipsNotifier, Partnerships>(
      PartnershipsNotifier.new,
      // The page has its own "Try again".
      retry: (_, _) => null,
    );

class PartnershipsNotifier extends AsyncNotifier<Partnerships> {
  @override
  Future<Partnerships> build() async {
    ref.watch(activeGymIdProvider);
    return Partnerships(
      items: await ref.read(partnersApiProvider).partnerships(),
    );
  }

  Future<RequestActionResult> end(String partnershipId) async {
    final current = state.value;
    if (current == null || current.endingId != null) {
      return RequestActionResult.ignored;
    }
    state = AsyncData(
      Partnerships(items: current.items, endingId: partnershipId),
    );
    // The page may be closed before the answer arrives.
    final keepAlive = ref.keepAlive();
    try {
      final ended = await ref
          .read(partnersApiProvider)
          .endPartnership(partnershipId);
      state = AsyncData(
        Partnerships(
          items: [
            for (final p in current.items)
              p.id == partnershipId
                  ? PartnershipDto(
                      id: p.id,
                      partner: p.partner,
                      status: ended.status,
                      startedAt: p.startedAt,
                      endedAt: ended.endedAt,
                      conversationId: p.conversationId,
                    )
                  : p,
          ],
        ),
      );
      return RequestActionResult.done;
    } on ApiException catch (error) {
      if (error.code == 'Partner.AlreadyEnded' ||
          error.code == 'Partner.PartnershipNotFound') {
        ref.invalidateSelf();
        return RequestActionResult.gone;
      }
      state = AsyncData(Partnerships(items: current.items));
      return RequestActionResult.failed;
    } finally {
      keepAlive.close();
    }
  }
}
