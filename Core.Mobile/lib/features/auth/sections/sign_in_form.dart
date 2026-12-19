import 'package:gymhive/features/auth/auth_validators.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

class SignInForm extends StatefulWidget {
  const SignInForm({
    required this.isLoading,
    required this.onSubmit,
    required this.onForgotPassword,
    super.key,
  });

  final bool isLoading;
  final void Function(String identifier, String password) onSubmit;
  final VoidCallback onForgotPassword;

  @override
  State<SignInForm> createState() => _SignInFormState();
}

class _SignInFormState extends State<SignInForm> {
  final _key = GlobalKey<FormState>();
  final _identifier = TextEditingController();
  final _password = TextEditingController();

  @override
  void dispose() {
    _identifier.dispose();
    _password.dispose();
    super.dispose();
  }

  void _submit() {
    if (_key.currentState!.validate()) {
      widget.onSubmit(_identifier.text.trim(), _password.text);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    return Form(
      key: _key,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          AppTextField(
            label: l10n.fieldIdentifier,
            controller: _identifier,
            keyboardType: TextInputType.emailAddress,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.username],
            validator: (v) => requiredField(l10n, v),
          ),
          const SizedBox(height: AppSpacing.lg),
          AppTextField(
            label: l10n.fieldPassword,
            controller: _password,
            isPassword: true,
            textInputAction: TextInputAction.done,
            autofillHints: const [AutofillHints.password],
            onSubmitted: (_) => _submit(),
            validator: (v) => requiredField(l10n, v),
          ),
          Align(
            alignment: AlignmentDirectional.centerEnd,
            child: TextButton(
              onPressed: widget.onForgotPassword,
              child: Text(l10n.signInForgotLink),
            ),
          ),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: l10n.authSignIn,
            isLoading: widget.isLoading,
            onPressed: _submit,
          ),
        ],
      ),
    );
  }
}
