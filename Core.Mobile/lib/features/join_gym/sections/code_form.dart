import 'package:flutter/services.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';

/// The join code field and the Find gym button.
class CodeForm extends StatefulWidget {
  const CodeForm({required this.isLoading, required this.onSubmit, super.key});

  final bool isLoading;
  final ValueChanged<String> onSubmit;

  @override
  State<CodeForm> createState() => _CodeFormState();
}

class _CodeFormState extends State<CodeForm> {
  final _key = GlobalKey<FormState>();
  final _code = TextEditingController();

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  void _submit() {
    if (_key.currentState!.validate()) widget.onSubmit(_code.text.trim());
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
            label: l10n.fieldJoinCode,
            controller: _code,
            textInputAction: TextInputAction.done,
            inputFormatters: [
              FilteringTextInputFormatter.allow(RegExp('[A-Za-z0-9-]')),
              LengthLimitingTextInputFormatter(20),
            ],
            onSubmitted: (_) => _submit(),
            validator: (v) => (v == null || v.trim().isEmpty)
                ? l10n.validationRequired
                : null,
          ),
          const SizedBox(height: AppSpacing.xl),
          AppButton(
            label: l10n.joinFindGym,
            isLoading: widget.isLoading,
            onPressed: _submit,
          ),
        ],
      ),
    );
  }
}
