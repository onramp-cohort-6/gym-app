import 'package:gymhive/features/profile/profile_models.dart';
import 'package:gymhive/infrastructure/api/gyms_api.dart' show GymDate;
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The hour ranges a member can prefer. The same range applies to every
/// chosen day (the API takes a list of day + from + to).
const trainingRanges = [(6, 10), (11, 14), (17, 21)];

/// The edit profile form: it takes the current profile and hands the new
/// values to [onSave]; it never saves itself.
class EditProfileForm extends StatefulWidget {
  const EditProfileForm({
    required this.profile,
    required this.isSaving,
    required this.onSave,
    super.key,
  });

  final MyProfile profile;
  final bool isSaving;
  final void Function(ProfileUpdate update, bool lookingForPartner) onSave;

  @override
  State<EditProfileForm> createState() => _EditProfileFormState();
}

class _EditProfileFormState extends State<EditProfileForm> {
  final _key = GlobalKey<FormState>();
  late final _first = TextEditingController(text: widget.profile.firstName);
  late final _last = TextEditingController(text: widget.profile.lastName);
  late final _bio = TextEditingController(text: widget.profile.bio);
  late final _goals = TextEditingController(text: widget.profile.goals);

  /// The value to save (`ddMMyyyy`); [_dobText] only shows it.
  late String? _dob = widget.profile.dateOfBirth;
  final _dobText = TextEditingController();
  late ExperienceLevel? _experience = widget.profile.experience;
  late Gender? _gender = widget.profile.gender;
  late bool _partner = widget.profile.lookingForPartner;
  late final Set<int> _days = {
    for (final slot in widget.profile.preferredTimes) slot.day,
  };
  late int _range = _initialRange();

  int _initialRange() {
    final slots = widget.profile.preferredTimes;
    if (slots.isEmpty) return 0;
    final i = trainingRanges.indexWhere(
      (r) => r.$1 == slots.first.fromHour && r.$2 == slots.first.toHour,
    );
    return i < 0 ? 0 : i;
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _showDob();
  }

  @override
  void dispose() {
    for (final c in [_first, _last, _bio, _goals, _dobText]) {
      c.dispose();
    }
    super.dispose();
  }

  DateTime? get _dobDate {
    try {
      final date = GymDate.parse(_dob ?? '');
      return DateTime(date.year, date.month, date.day);
    } on FormatException {
      return null;
    }
  }

  /// Writes the date in the app's language; unreadable text is shown as is.
  void _showDob() {
    final date = _dobDate;
    final language = Localizations.localeOf(context).languageCode;
    _dobText.text = date == null
        ? _dob ?? ''
        : DateFormat('d MMMM y', language).format(date);
  }

  Future<void> _pickDob() async {
    final first = DateTime(1901);
    final today = DateUtils.dateOnly(DateTime.now());
    var initial = _dobDate ?? DateTime(today.year - 25);
    if (initial.isBefore(first)) initial = first;
    if (initial.isAfter(today)) initial = today;
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: first,
      lastDate: today,
      initialDatePickerMode: DatePickerMode.year,
      // The typed entry mode would bring the keyboard back.
      initialEntryMode: DatePickerEntryMode.calendarOnly,
    );
    if (picked != null && mounted) {
      setState(() {
        _dob = GymDate(picked.year, picked.month, picked.day).toWire();
        _showDob();
      });
    }
  }

  void _clearDob() => setState(() {
    _dob = null;
    _showDob();
  });

  String? _nullIfBlank(String text) => text.trim().isEmpty ? null : text.trim();

  void _submit() {
    if (!_key.currentState!.validate()) return;
    final (from, to) = trainingRanges[_range];
    widget.onSave(
      ProfileUpdate(
        firstName: _first.text.trim(),
        lastName: _last.text.trim(),
        bio: _nullIfBlank(_bio.text),
        goals: _nullIfBlank(_goals.text),
        experience: _experience,
        preferredTimes: [
          for (final day in (_days.toList()..sort()))
            TrainingSlot(day: day, fromHour: from, toHour: to),
        ],
        dateOfBirth: _dob,
        gender: _gender,
      ),
      _partner,
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final language = Localizations.localeOf(context).languageCode;
    final dayFormat = DateFormat.E(language);
    String? required(String? v) =>
        (v == null || v.trim().isEmpty) ? l10n.validationRequired : null;
    return Form(
      key: _key,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          AppTextField(
            label: l10n.fieldFirstName,
            controller: _first,
            validator: required,
          ),
          const SizedBox(height: AppSpacing.md),
          AppTextField(
            label: l10n.fieldLastName,
            controller: _last,
            validator: required,
          ),
          const SizedBox(height: AppSpacing.md),
          AppTextField(
            label: l10n.fieldBio,
            controller: _bio,
            maxLines: 3,
            helperText: l10n.fieldBioHelper,
          ),
          const SizedBox(height: AppSpacing.md),
          AppTextField(label: l10n.fieldGoals, controller: _goals, maxLines: 2),
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.fieldExperience, style: textTheme.titleSmall),
          const SizedBox(height: AppSpacing.sm),
          Wrap(
            spacing: AppSpacing.sm,
            children: [
              for (final level in ExperienceLevel.values)
                AppFilterChip(
                  label: switch (level) {
                    ExperienceLevel.beginner => l10n.experienceBeginner,
                    ExperienceLevel.intermediate => l10n.experienceIntermediate,
                    ExperienceLevel.advanced => l10n.experienceAdvanced,
                  },
                  isSelected: _experience == level,
                  onSelected: (on) =>
                      setState(() => _experience = on ? level : null),
                ),
            ],
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.fieldTrainingDays, style: textTheme.titleSmall),
          const SizedBox(height: AppSpacing.sm),
          Wrap(
            spacing: AppSpacing.sm,
            children: [
              for (var day = 1; day <= 7; day++)
                AppFilterChip(
                  // 2024-01-01 was a Monday.
                  label: dayFormat.format(DateTime(2024, 1, day)),
                  isSelected: _days.contains(day),
                  onSelected: (on) =>
                      setState(() => on ? _days.add(day) : _days.remove(day)),
                ),
            ],
          ),
          if (_days.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.sm),
            Wrap(
              spacing: AppSpacing.sm,
              children: [
                for (var i = 0; i < trainingRanges.length; i++)
                  AppFilterChip(
                    label: l10n.trainingRange(
                      trainingRanges[i].$1,
                      trainingRanges[i].$2,
                    ),
                    isSelected: _range == i,
                    onSelected: (_) => setState(() => _range = i),
                  ),
              ],
            ),
          ],
          const SizedBox(height: AppSpacing.lg),
          AppTextField(
            label: l10n.fieldDateOfBirthOptional,
            controller: _dobText,
            isReadOnly: true,
            onTap: _pickDob,
            suffixIcon: _dob == null
                ? null
                : AppIconButton(
                    icon: Symbols.close,
                    label: l10n.fieldDateOfBirthClear,
                    onPressed: _clearDob,
                  ),
          ),
          const SizedBox(height: AppSpacing.lg),
          Text(l10n.fieldGender, style: textTheme.titleSmall),
          const SizedBox(height: AppSpacing.sm),
          Wrap(
            spacing: AppSpacing.sm,
            children: [
              for (final gender in Gender.values)
                AppFilterChip(
                  label: gender == Gender.male
                      ? l10n.genderMale
                      : l10n.genderFemale,
                  isSelected: _gender == gender,
                  onSelected: (on) =>
                      setState(() => _gender = on ? gender : null),
                ),
            ],
          ),
          const SizedBox(height: AppSpacing.md),
          SwitchListTile(
            contentPadding: EdgeInsetsDirectional.zero,
            title: Text(l10n.prefLookingForPartner),
            subtitle: Text(l10n.prefLookingForPartnerHelper),
            value: _partner,
            onChanged: (v) => setState(() => _partner = v),
          ),
          const SizedBox(height: AppSpacing.lg),
          AppButton(
            label: l10n.profileSave,
            isLoading: widget.isSaving,
            onPressed: _submit,
          ),
        ],
      ),
    );
  }
}
