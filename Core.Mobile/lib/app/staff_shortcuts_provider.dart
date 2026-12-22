import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/staff_api.dart';

/// What waits for staff in one gym, by gym id, so another gym's counts are
/// never shown after a switch. Null when the member has no staff permission
/// there: the API decides that, the app never guesses it from a role name.
///
/// Read by the Profile tab (whether to show the entry) and by the staff page.
final staffShortcutsProvider = FutureProvider.autoDispose
    .family<StaffShortcutsDto?, String?>((ref, gymId) async {
      try {
        final counts = await ref.watch(staffApiProvider).shortcuts();
        final none =
            counts.pendingBookings == null &&
            counts.openReservations == null &&
            counts.todaysCheckIns == null;
        return none ? null : counts;
      } on ApiException catch (error) {
        if (error.status == 403) return null;
        rethrow;
      }
      // No automatic retry: the page has a retry button.
    }, retry: (_, _) => null);
