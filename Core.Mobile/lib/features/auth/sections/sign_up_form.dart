import 'package:gymhive/app/password_rules.dart';
import 'package:gymhive/features/auth/auth_models.dart';
import 'package:gymhive/features/auth/auth_validators.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

class SignUpForm extends StatefulWidget {
  const SignUpForm({
    required this.isLoading,
    required this.onSubmit,
    super.key,
  });

  final bool isLoading;
  final ValueChanged<SignUpRequest> onSubmit;

  @override
  State<SignUpForm> createState() => _SignUpFormState();
}

class _SignUpFormState extends State<SignUpForm> {
  final _key = GlobalKey<FormState>();
  final _firstName = TextEditingController();
  final _lastName = TextEditingController();
  final _email = TextEditingController();
  final _username = TextEditingController();
  final _password = TextEditingController();

  @override
  void dispose() {
    for (final c in [_firstName, _lastName, _email, _username, _password]) {
      c.dispose();
    }
    super.dispose();
  }

  void _submit() {
    if (!_key.currentState!.validate()) return;
    widget.onSubmit(
      SignUpRequest(
        firstName: _firstName.text.trim(),
        lastName: _lastName.text.trim(),
        email: _email.text.trim(),
        username: _username.text.trim(),
        password: _password.text,
      ),
    );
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
            label: l10n.fieldFirstName,
            controller: _firstName,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.givenName],
            validator: (v) => requiredField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.fieldLastName,
            controller: _lastName,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.familyName],
            validator: (v) => requiredField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.fieldEmail,
            controller: _email,
            keyboardType: TextInputType.emailAddress,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.email],
            validator: (v) => emailField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.fieldUsername,
            controller: _username,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.newUsername],
            validator: (v) => usernameField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.fieldPassword,
            controller: _password,
            isPassword: true,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.newPassword],
            helperText: l10n.passwordPolicyHint(passwordMinLength),
            validator: (v) => passwordField(l10n, v),
          ),
          const SizedBox(height: AppSpacing.xl),
          AppButton(
            label: l10n.authCreateAccount,
            isLoading: widget.isLoading,
            onPressed: _submit,
          ),
        ],
      ),
    );
  }
}
