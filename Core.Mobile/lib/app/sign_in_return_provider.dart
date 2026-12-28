import 'package:flutter_riverpod/flutter_riverpod.dart';

/// The page to come back to once the member signs in, for a page that is open
/// to signed-out people (a gym profile). The router reads and forgets it.
class SignInReturn {
  String? path;
}

/// Nothing watches it, so it is a plain holder.
final signInReturnProvider = Provider<SignInReturn>((ref) => SignInReturn());
