/// The member's personal invite code. Shaped like the member code of the
/// ER v4.2 decision (#263): one code per member and gym.
class InviteCode {
  const InviteCode({required this.code, required this.gymName});

  final String code;
  final String gymName;
}
