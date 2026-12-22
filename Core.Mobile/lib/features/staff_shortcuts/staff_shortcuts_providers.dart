import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/staff_api.dart';

/// Join requests waiting in one gym. Only read for staff with check-in
/// permission, which the list also needs. Null when there is nothing to show:
/// no permission, or a server without the route.
final joinRequestCountProvider = FutureProvider.autoDispose
    .family<int?, String?>((ref, gymId) async {
      try {
        return await ref.watch(staffApiProvider).pendingJoinRequests();
      } on ApiException catch (error) {
        if (error.status == 403 || error.isNotBuilt) return null;
        rethrow;
      }
      // No automatic retry: the row has a retry button.
    }, retry: (_, _) => null);
