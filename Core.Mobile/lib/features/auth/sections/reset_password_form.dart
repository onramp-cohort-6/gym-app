import 'package:flutter/services.dart';
import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/features/auth/auth_validators.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The emailed code and the new password, twice.
class ResetPasswordForm extends StatefulWidget {
  const ResetPasswordForm({
    required this.isLoading,
    required this.onSubmit,
    super.key,
  });

  final bool isLoading;
  final void Function(String code, String newPassword) onSubmit;

  @override
  State<ResetPasswordForm> createState() => _ResetPasswordFormState();
}

class _ResetPasswordFormState extends State<ResetPasswordForm> {
  final _key = GlobalKey<FormState>();
  final _code = TextEditingController();
  final _password = TextEditingController();
  final _repeat = TextEditingController();

  @override
  void dispose() {
    for (final c in [_code, _password, _repeat]) {
      c.dispose();
    }
    super.dispose();
  }

  void _submit() {
    if (_key.currentState!.validate()) {
      widget.onSubmit(_code.text, _password.text);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    const gap = SizedBox(height: AppSpacing.lg);
    return Form(
      key: _key,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          AppTextField(
            label: l10n.fieldResetCode,
            controller: _code,
            keyboardType: TextInputType.number,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.oneTimeCode],
            inputFormatters: [
              const _WesternDigits(),
              FilteringTextInputFormatter.digitsOnly,
              LengthLimitingTextInputFormatter(resetCodeLength),
            ],
            validator: (v) => resetCodeField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.passwordNew,
            controller: _password,
            isPassword: true,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.newPassword],
            helperText: l10n.passwordPolicyHint(passwordMinLength),
            validator: (v) => passwordField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.passwordConfirm,
            controller: _repeat,
            isPassword: true,
            textInputAction: TextInputAction.done,
            autofillHints: const [AutofillHints.newPassword],
            onSubmitted: (_) => _submit(),
            validator: (v) =>
                repeatPasswordField(l10n, v, password: _password.text),
          ),
          const SizedBox(height: AppSpacing.xl),
          AppButton(
            label: l10n.resetSubmit,
            isLoading: widget.isLoading,
            onPressed: _submit,
          ),
        ],
      ),
    );
  }
}

/// An Arabic keyboard may type Arabic-Indic digits; the app and the API use 0-9.
class _WesternDigits extends TextInputFormatter {
  const _WesternDigits();

  @override
  TextEditingValue formatEditUpdate(
    TextEditingValue oldValue,
    TextEditingValue newValue,
  ) => newValue.copyWith(
    // Arabic-Indic (U+0660) and Persian (U+06F0) digits, one for one, so the cursor stays put.
    text: newValue.text.replaceAllMapped(
      RegExp('[\u0660-\u0669\u06F0-\u06F9]'),
      (m) => '${m[0]!.codeUnitAt(0) & 0xF}',
    ),
  );
}
