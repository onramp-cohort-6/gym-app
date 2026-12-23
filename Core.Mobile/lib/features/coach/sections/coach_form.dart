import 'package:flutter/services.dart';
import 'package:gymhive/features/coach/coach_format.dart';
import 'package:gymhive/features/coach/coach_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

const _notesMaxLength = 500;

class CoachForm extends StatefulWidget {
  const CoachForm({
    required this.profile,
    required this.showSampleNotice,
    required this.isGenerating,
    required this.failure,
    required this.onGenerate,
    super.key,
  });

  final CoachProfile profile;
  final bool showSampleNotice;
  final bool isGenerating;
  final CoachFailure? failure;
  final ValueChanged<CoachPlanRequest> onGenerate;

  @override
  State<CoachForm> createState() => _CoachFormState();
}

class _CoachFormState extends State<CoachForm> {
  final _notes = TextEditingController();
  CoachGoal _goal = CoachGoal.buildStrength;
  late CoachExperience _experience =
      widget.profile.experience ?? CoachExperience.beginner;

  @override
  void dispose() {
    _notes.dispose();
    super.dispose();
  }

  void _submit() {
    final notes = _notes.text.trim();
    widget.onGenerate(
      CoachPlanRequest(
        goal: _goal,
        experience: _experience,
        preferredTimes: widget.profile.preferredTimes,
        notes: notes.isEmpty ? null : notes,
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final textTheme = Theme.of(context).textTheme;
    final times = widget.profile.preferredTimes;
    final failure = widget.failure;

    Widget heading(String text) => Padding(
      padding: const EdgeInsetsDirectional.only(
        top: AppSpacing.lg,
        bottom: AppSpacing.sm,
      ),
      child: Text(text, style: textTheme.titleMedium),
    );

    return SafeArea(
      top: false,
      child: SingleChildScrollView(
        padding: const EdgeInsetsDirectional.all(AppSpacing.page),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (widget.showSampleNotice) ...[
              AppBanner(message: l10n.sampleDataMessage),
              const SizedBox(height: AppSpacing.md),
            ],
            Text(l10n.coachHeading, style: textTheme.headlineSmall),
            const SizedBox(height: AppSpacing.sm),
            Text(l10n.coachIntro, style: textTheme.bodyMedium),
            heading(l10n.coachGoal),
            Wrap(
              spacing: AppSpacing.sm,
              children: [
                for (final goal in CoachGoal.values)
                  AppFilterChip(
                    label: goalText(l10n, goal),
                    isSelected: goal == _goal,
                    onSelected: (_) => setState(() => _goal = goal),
                  ),
              ],
            ),
            heading(l10n.coachExperience),
            Wrap(
              spacing: AppSpacing.sm,
              children: [
                for (final level in CoachExperience.values)
                  AppFilterChip(
                    label: experienceText(l10n, level),
                    isSelected: level == _experience,
                    onSelected: (_) => setState(() => _experience = level),
                  ),
              ],
            ),
            heading(l10n.coachSchedule),
            AppCard(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                spacing: AppSpacing.xs,
                children: [
                  if (times.isEmpty)
                    Text(l10n.coachScheduleEmpty, style: textTheme.bodyMedium)
                  else ...[
                    Text(l10n.coachScheduleFrom, style: textTheme.labelMedium),
                    for (final slot in times)
                      Text(
                        slotText(context, slot),
                        style: textTheme.bodyMedium,
                      ),
                  ],
                ],
              ),
            ),
            const SizedBox(height: AppSpacing.lg),
            AppTextField(
              label: l10n.coachNotes,
              controller: _notes,
              maxLines: 3,
              inputFormatters: [
                LengthLimitingTextInputFormatter(_notesMaxLength),
              ],
            ),
            if (failure != null) ...[
              const SizedBox(height: AppSpacing.md),
              AppBanner(
                message: coachFailureText(l10n, failure),
                status: AppStatus.error,
              ),
            ],
            const SizedBox(height: AppSpacing.lg),
            AppButton(
              label: l10n.coachGenerate,
              icon: Symbols.auto_awesome,
              isLoading: widget.isGenerating,
              onPressed: _submit,
            ),
          ],
        ),
      ),
    );
  }
}
