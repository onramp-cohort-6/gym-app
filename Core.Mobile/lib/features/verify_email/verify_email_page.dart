import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:gymhive/app/api_error_messages.dart';
import 'package:gymhive/app/router.dart';
import 'package:gymhive/features/verify_email/verify_email_providers.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Verify the account's email with the 6-digit code from the email.
class VerifyEmailPage extends ConsumerStatefulWidget {
  const VerifyEmailPage({super.key});

  @override
  ConsumerState<VerifyEmailPage> createState() => _VerifyEmailPageState();
}

class _VerifyEmailPageState extends ConsumerState<VerifyEmailPage> {
  final _key = GlobalKey<FormState>();
  final _code = TextEditingController();

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  void _verify() {
    if (_key.currentState!.validate()) {
      ref.read(verifyEmailProvider.notifier).verify(_code.text);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final state = ref.watch(verifyEmailProvider);
    final error = state.error;

    ref.listen(verifyEmailProvider, (_, next) {
      if (!next.isVerified) return;
      showAppSnackBar(context, l10n.verifyEmailDone, status: AppStatus.success);
      context.canPop() ? context.pop() : context.go(AppRoutes.home);
    });

    return Scaffold(
      appBar: AppTopBar(title: l10n.screenVerifyEmail),
      body: SafeArea(
        top: false,
        child: SingleChildScrollView(
          padding: const EdgeInsetsDirectional.all(AppSpacing.lg),
          child: Form(
            key: _key,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              spacing: AppSpacing.lg,
              children: [
                Text(
                  l10n.verifyEmailMessage,
                  style: Theme.of(context).textTheme.bodyMedium,
                ),
                if (error != null)
                  AppBanner(
                    message: apiErrorMessage(l10n, error),
                    status: AppStatus.error,
                  )
                else if (state.isSent)
                  AppBanner(
                    message: l10n.verifyEmailSent,
                    status: AppStatus.success,
                  ),
                AppButton(
                  label: state.isSent
                      ? l10n.verifyEmailSendAgain
                      : l10n.verifyEmailSend,
                  variant: AppButtonVariant.secondary,
                  isLoading: state.isSending,
                  onPressed: ref.read(verifyEmailProvider.notifier).sendCode,
                ),
                AppTextField(
                  label: l10n.verifyEmailCode,
                  controller: _code,
                  keyboardType: TextInputType.number,
                  textInputAction: TextInputAction.done,
                  autofillHints: const [AutofillHints.oneTimeCode],
                  inputFormatters: [
                    FilteringTextInputFormatter.digitsOnly,
                    LengthLimitingTextInputFormatter(6),
                  ],
                  onSubmitted: (_) => _verify(),
                  validator: (value) => (value ?? '').length == 6
                      ? null
                      : l10n.verifyEmailCodeLength,
                ),
                AppButton(
                  label: l10n.verifyEmailSubmit,
                  isLoading: state.isVerifying,
                  onPressed: _verify,
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
