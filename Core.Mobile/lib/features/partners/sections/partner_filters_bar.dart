import 'dart:async';

import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/infrastructure/api/partners_api.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_ui/material_ui.dart';

/// The search field and the level and time chips.
class PartnerFiltersBar extends StatefulWidget {
  const PartnerFiltersBar({
    required this.filters,
    required this.onSearch,
    required this.onLevel,
    required this.onTime,
    super.key,
  });

  final PartnerFilters filters;
  final ValueChanged<String> onSearch;
  final ValueChanged<ExperienceLevel> onLevel;
  final ValueChanged<TrainingTime> onTime;

  @override
  State<PartnerFiltersBar> createState() => _PartnerFiltersBarState();
}

class _PartnerFiltersBarState extends State<PartnerFiltersBar> {
  late final _controller = TextEditingController(text: widget.filters.search);
  Timer? _debounce;

  @override
  void dispose() {
    _debounce?.cancel();
    _controller.dispose();
    super.dispose();
  }

  /// Waits for a pause in typing, so each letter is not its own request.
  void _type(String text) {
    _debounce?.cancel();
    _debounce = Timer(
      const Duration(milliseconds: 400),
      () => widget.onSearch(text),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final clock = DateFormat.jm(Localizations.localeOf(context).languageCode);
    // The search matches one exact time, so each chip says which.
    String at(TrainingTime choice) => clock.format(
      DateTime.utc(2026, 1, 5, choice.time.hour, choice.time.minute),
    );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.sm,
      children: [
        AppTextField(
          label: l10n.partnersSearchLabel,
          hint: l10n.partnersSearchHint,
          controller: _controller,
          textInputAction: TextInputAction.search,
          onChanged: _type,
          onSubmitted: (text) {
            _debounce?.cancel();
            widget.onSearch(text);
          },
        ),
        Wrap(
          spacing: AppSpacing.sm,
          children: [
            for (final level in const [
              ExperienceLevel.beginner,
              ExperienceLevel.intermediate,
              ExperienceLevel.advanced,
            ])
              AppFilterChip(
                label: levelLabel(l10n, level)!,
                isSelected: widget.filters.level == level,
                onSelected: (_) => widget.onLevel(level),
              ),
          ],
        ),
        Wrap(
          spacing: AppSpacing.sm,
          children: [
            for (final (time, label) in [
              (TrainingTime.morning, l10n.partnersMorning),
              (TrainingTime.afternoon, l10n.partnersAfternoon),
              (TrainingTime.evening, l10n.partnersEvening),
            ])
              AppFilterChip(
                label: '$label · ${at(time)}',
                isSelected: widget.filters.time == time,
                onSelected: (_) => widget.onTime(time),
              ),
          ],
        ),
      ],
    );
  }
}
