import 'package:gymhive/features/settings/settings_validators.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// Current password, new password, and the new one again.
class PasswordForm extends StatefulWidget {
  const PasswordForm({
    required this.isSaving,
    required this.onSubmit,
    this.currentPasswordError,
    this.newPasswordError,
    super.key,
  });

  final bool isSaving;

  /// Shown under the current password when the API refused it.
  final String? currentPasswordError;

  /// Shown under the new password when the API's policy refused it.
  final String? newPasswordError;
  final void Function(String current, String next) onSubmit;

  @override
  State<PasswordForm> createState() => _PasswordFormState();
}

class _PasswordFormState extends State<PasswordForm> {
  final _key = GlobalKey<FormState>();
  final _current = TextEditingController();
  final _next = TextEditingController();
  final _confirm = TextEditingController();

  @override
  void dispose() {
    _current.dispose();
    _next.dispose();
    _confirm.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_key.currentState!.validate()) return;
    widget.onSubmit(_current.text, _next.text);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    const gap = SizedBox(height: AppSpacing.md);
    return Form(
      key: _key,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          AppTextField(
            label: l10n.passwordCurrent,
            controller: _current,
            isPassword: true,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.password],
            errorText: widget.currentPasswordError,
            validator: (v) => currentPasswordField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.passwordNew,
            controller: _next,
            isPassword: true,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.newPassword],
            helperText: l10n.validationPasswordMin(newPasswordMinLength),
            errorText: widget.newPasswordError,
            validator: (v) => newPasswordField(l10n, v, current: _current.text),
          ),
          gap,
          AppTextField(
            label: l10n.passwordConfirm,
            controller: _confirm,
            isPassword: true,
            textInputAction: TextInputAction.done,
            autofillHints: const [AutofillHints.newPassword],
            onSubmitted: (_) => _submit(),
            validator: (v) => confirmPasswordField(l10n, v, next: _next.text),
          ),
          gap,
          AppButton(
            label: l10n.passwordUpdate,
            isLoading: widget.isSaving,
            onPressed: _submit,
          ),
        ],
      ),
    );
  }
}
