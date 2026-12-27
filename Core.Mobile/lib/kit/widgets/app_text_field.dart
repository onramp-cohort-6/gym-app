import 'package:flutter/services.dart';
import 'package:gymhive/kit/theme/app_tokens.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_ui/material_ui.dart';
import 'package:material_symbols_icons/symbols.dart';

/// A text input with its label above it. Works in a [Form] through [validator],
/// or on its own with [errorText].
class AppTextField extends StatefulWidget {
  const AppTextField({
    required this.label,
    this.controller,
    this.hint,
    this.helperText,
    this.errorText,
    this.validator,
    this.onChanged,
    this.onSubmitted,
    this.keyboardType,
    this.textInputAction,
    this.autofillHints,
    this.inputFormatters,
    this.isPassword = false,
    this.isEnabled = true,
    this.isReadOnly = false,
    this.onTap,
    this.suffixIcon,
    this.maxLines = 1,
    super.key,
  });

  final String label;
  final TextEditingController? controller;
  final String? hint;
  final String? helperText;
  final String? errorText;
  final FormFieldValidator<String>? validator;
  final ValueChanged<String>? onChanged;
  final ValueChanged<String>? onSubmitted;
  final TextInputType? keyboardType;
  final TextInputAction? textInputAction;
  final Iterable<String>? autofillHints;
  final List<TextInputFormatter>? inputFormatters;

  /// Hides the text and adds a button to show it.
  final bool isPassword;
  final bool isEnabled;

  /// Shows the value but opens no keyboard; pair with [onTap] to pick it.
  final bool isReadOnly;
  final VoidCallback? onTap;

  /// A button after the text; a password field shows its own instead.
  final Widget? suffixIcon;
  final int maxLines;

  @override
  State<AppTextField> createState() => _AppTextFieldState();
}

class _AppTextFieldState extends State<AppTextField> {
  late bool _isHidden = widget.isPassword;

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      spacing: 6,
      children: [
        // The field itself carries the label for screen readers.
        ExcludeSemantics(
          child: Text(widget.label, style: textTheme.labelMedium),
        ),
        Semantics(
          label: widget.label,
          child: TextFormField(
            controller: widget.controller,
            validator: widget.validator,
            onChanged: widget.onChanged,
            onFieldSubmitted: widget.onSubmitted,
            keyboardType: widget.keyboardType,
            textInputAction: widget.textInputAction,
            autofillHints: widget.autofillHints,
            inputFormatters: widget.inputFormatters,
            enabled: widget.isEnabled,
            readOnly: widget.isReadOnly,
            onTap: widget.onTap,
            maxLines: widget.maxLines,
            obscureText: _isHidden,
            enableSuggestions: !widget.isPassword,
            autocorrect: !widget.isPassword,
            style: textTheme.bodyMedium,
            decoration: InputDecoration(
              hintText: widget.hint,
              helperText: widget.helperText,
              errorText: widget.errorText,
              suffixIcon: widget.isPassword
                  ? IconButton(
                      icon: Icon(
                        _isHidden ? Symbols.visibility : Symbols.visibility_off,
                      ),
                      tooltip: _isHidden
                          ? l10n.showPassword
                          : l10n.hidePassword,
                      color: AppColors.onSurfaceVariant,
                      onPressed: () => setState(() => _isHidden = !_isHidden),
                    )
                  : widget.suffixIcon,
            ),
          ),
        ),
      ],
    );
  }
}
