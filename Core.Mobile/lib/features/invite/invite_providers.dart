import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/features/invite/invite_models.dart';
import 'package:gymhive/features/invite/invite_repository.dart';

final inviteRepositoryProvider = Provider<InviteRepository>(
  (ref) => const FakeInviteRepository(),
);

final myInviteCodeProvider = FutureProvider.autoDispose<InviteCode?>(
  (ref) => ref.watch(inviteRepositoryProvider).myCode(),
);
