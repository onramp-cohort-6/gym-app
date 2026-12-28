import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:gymhive/infrastructure/api/account_api.dart';

/// Where the verification screen stands.
class VerifyEmailState {
  const VerifyEmailState({
    this.isSending = false,
    this.isVerifying = false,
    this.isSent = false,
    this.isVerified = false,
    this.error,
  });

  final bool isSending;
  final bool isVerifying;

  /// The server accepted a request for a code.
  final bool isSent;
  final bool isVerified;
  final Object? error;

  bool get isBusy => isSending || isVerifying;
}

final verifyEmailProvider =
    NotifierProvider.autoDispose<VerifyEmailNotifier, VerifyEmailState>(
      VerifyEmailNotifier.new,
    );

class VerifyEmailNotifier extends Notifier<VerifyEmailState> {
  @override
  VerifyEmailState build() => const VerifyEmailState();

  /// `POST /account/email/resend-verification`. The server allows one code a
  /// minute and a few an hour.
  Future<void> sendCode() async {
    if (state.isBusy) return;
    final sent = state.isSent;
    state = VerifyEmailState(isSending: true, isSent: sent);
    try {
      await ref.read(accountApiProvider).resendEmailVerification();
      if (ref.mounted) state = const VerifyEmailState(isSent: true);
    } on ApiException catch (error) {
      if (ref.mounted) state = VerifyEmailState(isSent: sent, error: error);
    }
  }

  /// `POST /account/email/verify`.
  Future<void> verify(String code) async {
    if (state.isBusy) return;
    final sent = state.isSent;
    state = VerifyEmailState(isVerifying: true, isSent: sent);
    try {
      await ref.read(accountApiProvider).verifyEmail(code);
      if (ref.mounted) state = const VerifyEmailState(isVerified: true);
    } on ApiException catch (error) {
      if (ref.mounted) state = VerifyEmailState(isSent: sent, error: error);
    }
  }
}
