import 'package:gymhive/features/invite/invite_models.dart';

/// The call the screen needs. The S0.1 stubs have no endpoint for it yet; the
/// code storage was decided in #263.
abstract interface class InviteRepository {
  /// The member's code, or null when this gym does not offer invites.
  Future<InviteCode?> myCode();
}

class FakeInviteRepository implements InviteRepository {
  const FakeInviteRepository({
    this.latency = const Duration(milliseconds: 600),
    this.code = const InviteCode(code: 'ALEX7K2P', gymName: 'Demo Gym One'),
  });

  final Duration latency;
  final InviteCode? code;

  @override
  Future<InviteCode?> myCode() async {
    await Future<void>.delayed(latency);
    return code;
  }
}
