import 'package:flutter/services.dart';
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
  final _dateOfBirth = TextEditingController();
  Gender? _gender;
  bool _genderMissing = false;

  @override
  void dispose() {
    for (final c in [
      _firstName,
      _lastName,
      _email,
      _username,
      _password,
      _dateOfBirth,
    ]) {
      c.dispose();
    }
    super.dispose();
  }

  void _submit() {
    final valid = _key.currentState!.validate();
    setState(() => _genderMissing = _gender == null);
    if (!valid || _gender == null) return;
    widget.onSubmit(
      SignUpRequest(
        firstName: _firstName.text.trim(),
        lastName: _lastName.text.trim(),
        email: _email.text.trim(),
        username: _username.text.trim(),
        password: _password.text,
        dateOfBirth: _dateOfBirth.text.trim(),
        gender: _gender!,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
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
            validator: (v) => requiredField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.fieldPassword,
            controller: _password,
            isPassword: true,
            textInputAction: TextInputAction.next,
            autofillHints: const [AutofillHints.newPassword],
            helperText: l10n.validationPasswordMin(passwordMinLength),
            validator: (v) => passwordField(l10n, v),
          ),
          gap,
          AppTextField(
            label: l10n.fieldDateOfBirth,
            hint: l10n.fieldDateOfBirthHint,
            controller: _dateOfBirth,
            keyboardType: TextInputType.number,
            textInputAction: TextInputAction.done,
            inputFormatters: [
              FilteringTextInputFormatter.digitsOnly,
              LengthLimitingTextInputFormatter(8),
            ],
            validator: (v) => dateOfBirthField(l10n, v),
          ),
          gap,
          Text(l10n.fieldGender, style: textTheme.labelLarge),
          const SizedBox(height: AppSpacing.sm),
          Wrap(
            spacing: AppSpacing.sm,
            children: [
              for (final (gender, label) in [
                (Gender.male, l10n.genderMale),
                (Gender.female, l10n.genderFemale),
              ])
                AppFilterChip(
                  label: label,
                  isSelected: _gender == gender,
                  onSelected: (_) => setState(() {
                    _gender = gender;
                    _genderMissing = false;
                  }),
                ),
            ],
          ),
          if (_genderMissing)
            Padding(
              padding: const EdgeInsetsDirectional.only(top: AppSpacing.xs),
              child: Text(
                l10n.validationGender,
                style: textTheme.bodySmall!.copyWith(color: AppColors.error),
              ),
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
