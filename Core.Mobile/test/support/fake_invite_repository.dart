import 'package:gymhive/features/invite/invite_models.dart';
import 'package:gymhive/features/invite/invite_repository.dart';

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
