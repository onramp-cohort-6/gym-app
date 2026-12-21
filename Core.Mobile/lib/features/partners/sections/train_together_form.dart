import 'package:flutter/services.dart';
import 'package:gymhive/features/partners/partners_format.dart';
import 'package:gymhive/features/partners/partners_models.dart';
import 'package:gymhive/kit/kit.dart';
import 'package:gymhive/l10n/generated/app_localizations.dart';
import 'package:intl/intl.dart';
import 'package:material_symbols_icons/symbols.dart';
import 'package:material_ui/material_ui.dart';

/// The choice of time, the message and the send button. [onSend] gets a null
/// time for "our own times".
class TrainTogetherForm extends StatefulWidget {
  const TrainTogetherForm({
    required this.isSending,
    required this.failure,
    required this.onSend,
    required this.onCancel,
    super.key,
  });

  final bool isSending;
  final SendFailure? failure;
  final void Function(DateTime? suggestedTime, String? message) onSend;
  final VoidCallback onCancel;

  @override
  State<TrainTogetherForm> createState() => _TrainTogetherFormState();
}

class _TrainTogetherFormState extends State<TrainTogetherForm> {
  final _message = TextEditingController();
  var _suggests = false;
  DateTime? _date;
  TimeOfDay? _time;

  /// Set when the member tries to send a suggestion that is not complete or
  /// already past.
  String? _timeError;

  @override
  void dispose() {
    _message.dispose();
    super.dispose();
  }

  DateTime get _tomorrow {
    final now = DateTime.now();
    return DateTime(now.year, now.month, now.day + 1);
  }

  Future<void> _pickDate() async {
    final now = DateTime.now();
    final picked = await showDatePicker(
      context: context,
      initialDate: _date ?? _tomorrow,
      firstDate: DateTime(now.year, now.month, now.day),
      lastDate: DateTime(now.year, now.month, now.day + 60),
    );
    if (picked != null && mounted) {
      setState(() {
        _date = picked;
        _timeError = null;
      });
    }
  }

  Future<void> _pickTime() async {
    final picked = await showTimePicker(
      context: context,
      initialTime: _time ?? const TimeOfDay(hour: 18, minute: 0),
    );
    if (picked != null && mounted) {
      setState(() {
        _time = picked;
        _timeError = null;
      });
    }
  }

  void _send() {
    final l10n = AppLocalizations.of(context);
    DateTime? suggested;
    if (_suggests) {
      final date = _date;
      final time = _time;
      if (date == null || time == null) {
        setState(() => _timeError = l10n.partnersTimeMissing);
        return;
      }
      suggested = DateTime(
        date.year,
        date.month,
        date.day,
        time.hour,
        time.minute,
      );
      if (!suggested.isAfter(DateTime.now())) {
        setState(() => _timeError = l10n.partnersTimePast);
        return;
      }
    }
    final message = _message.text.trim();
    widget.onSend(suggested, message.isEmpty ? null : message);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = AppLocalizations.of(context);
    final language = Localizations.localeOf(context).languageCode;
    final textTheme = Theme.of(context).textTheme;
    final date = _date;
    final time = _time;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      spacing: AppSpacing.lg,
      children: [
        AppBanner(message: l10n.partnersRequestInfo),
        RadioGroup<bool>(
          groupValue: _suggests,
          onChanged: (value) => setState(() {
            _suggests = value ?? false;
            _timeError = null;
          }),
          child: Column(
            children: [
              RadioListTile<bool>(
                value: false,
                contentPadding: EdgeInsetsDirectional.zero,
                title: Text(l10n.partnersOwnTimes),
                subtitle: Text(l10n.partnersOwnTimesHint),
              ),
              RadioListTile<bool>(
                value: true,
                contentPadding: EdgeInsetsDirectional.zero,
                title: Text(l10n.partnersSuggestTime),
                subtitle: Text(l10n.partnersSuggestTimeHint),
              ),
            ],
          ),
        ),
        if (_suggests) ...[
          AppButton(
            label: date == null
                ? l10n.partnersChooseDate
                : westernDigits(DateFormat.MMMEd(language)).format(date),
            icon: Symbols.calendar_today,
            variant: AppButtonVariant.secondary,
            onPressed: _pickDate,
          ),
          AppButton(
            label: time == null
                ? l10n.partnersChooseTime
                : westernDigits(DateFormat.jm(language))
                      .format(DateTime(2026, 1, 5, time.hour, time.minute)),
            icon: Symbols.schedule,
            variant: AppButtonVariant.secondary,
            onPressed: _pickTime,
          ),
          if (_timeError case final error?)
            Semantics(
              liveRegion: true,
              child: Text(
                error,
                style: textTheme.bodySmall!.copyWith(
                  color: AppColors.errorForeground,
                ),
              ),
            ),
        ],
        AppTextField(
          label: l10n.partnersMessageLabel,
          controller: _message,
          maxLines: 3,
          inputFormatters: [LengthLimitingTextInputFormatter(500)],
        ),
        if (widget.failure case final failure?)
          AppBanner(
            status: AppStatus.error,
            message: switch (failure) {
              SendFailure.alreadyPending => l10n.partnersErrorPending,
              SendFailure.mustWait => l10n.partnersErrorWait,
              SendFailure.alreadyPartners => l10n.partnersErrorPartners,
              SendFailure.notLooking => l10n.partnersErrorNotLooking,
              SendFailure.memberGone => l10n.partnersErrorGone,
              SendFailure.offline => l10n.partnersErrorOffline,
              SendFailure.other => l10n.partnersErrorOther,
            },
          ),
        AppButton(
          label: l10n.partnersSend,
          isLoading: widget.isSending,
          onPressed: _send,
        ),
        AppButton(
          label: l10n.partnersCancel,
          variant: AppButtonVariant.secondary,
          onPressed: widget.onCancel,
        ),
      ],
    );
  }
}
