import 'package:gymhive/kit/kit.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// A date picked with [showDatePicker], shown in a field that looks like
/// [AppTextField] (label above, theme decoration). The member cannot type in it.
class DateField extends StatelessWidget {
  const DateField({
    required this.label,
    required this.hint,
    required this.value,
    required this.onChanged,
    required this.firstDate,
    required this.lastDate,
    required this.initialDate,
    this.validator,
    super.key,
  });

  final String label;
  final String hint;
  final DateTime? value;
  final ValueChanged<DateTime> onChanged;
  final DateTime firstDate;
  final DateTime lastDate;

  /// Where the picker opens when nothing is chosen yet.
  final DateTime initialDate;
  final FormFieldValidator<DateTime>? validator;

  Future<void> _pick(BuildContext context) async {
    final picked = await showDatePicker(
      context: context,
      initialDate: value ?? initialDate,
      firstDate: firstDate,
      lastDate: lastDate,
      initialEntryMode: DatePickerEntryMode.calendarOnly,
    );
    if (picked != null) onChanged(picked);
  }

  @override
  Widget build(BuildContext context) {
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    return FormField<DateTime>(
      // A new key per value so the field shows the date it was given.
      key: ValueKey(value),
      initialValue: value,
      validator: validator,
      builder: (state) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        spacing: 6,
        children: [
          ExcludeSemantics(child: Text(label, style: textTheme.labelMedium)),
          Semantics(
            label: label,
            button: true,
            child: InkWell(
              borderRadius: AppRadii.md,
              onTap: () => _pick(context),
              child: InputDecorator(
                isEmpty: value == null,
                decoration: InputDecoration(
                  hintText: hint,
                  errorText: state.errorText,
                  suffixIcon: const Icon(Symbols.calendar_month),
                ),
                child: ConstrainedBox(
                  constraints: const BoxConstraints(minHeight: 24),
                  child: Text(
                    value == null
                        ? ''
                        : DateFormat.yMMMMd(language).format(value!),
                    style: textTheme.bodyMedium,
                  ),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

/// The API format of a date of birth: `ddMMyyyy`.
String apiDate(DateTime date) => DateFormat('ddMMyyyy').format(date);
